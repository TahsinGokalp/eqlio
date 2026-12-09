using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace Eqlio.Core.Trackers;

/// <summary>
/// Jira: issues of one project, by its key. Jira Cloud is reached through REST API 3 with the account's e-mail address and
/// an API token (basic authentication), and takes descriptions and comments in the Atlassian Document Format; Jira Data
/// Center and Server through REST API 2 with a personal access token (bearer), in wiki markup. Closing moves the issue
/// through the first transition that leads to a status in the Done category. The screenshot is attached after the issue
/// is opened.
/// </summary>
public sealed class JiraConnector(TrackerHttp http, bool cloud) : IIssueTrackerConnector
{
    public const string DefaultIssueType = "Bug";

    public IssueTrackerKind Kind => cloud ? IssueTrackerKind.JiraCloud : IssueTrackerKind.JiraDataCenter;

    public bool SupportsAttachments => true;

    private string Version => cloud ? "3" : "2";

    private static string Site(Uri baseUrl) => baseUrl.GetLeftPart(UriPartial.Authority) + baseUrl.AbsolutePath.TrimEnd('/');

    private HttpRequestMessage Request(TrackerConnection connection, HttpMethod method, string path, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, new Uri($"{Site(connection.BaseUrl)}/rest/api/{Version}/{path}")) { Content = content };
        request.Headers.Authorization = cloud
            ? new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{connection.UserName}:{connection.Token}")))
            : new AuthenticationHeaderValue("Bearer", connection.Token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    private static string Key(string id) => Uri.EscapeDataString(id);

    public async Task<string> TestAsync(TrackerConnection connection, CancellationToken cancellationToken)
    {
        using var request = Request(connection, HttpMethod.Get, $"project/{Key(connection.Target)}");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reaching the project").Json();
        var type = connection.IssueType ?? DefaultIssueType;
        if (json["issueTypes"] is JsonArray { Count: > 0 } types &&
            !types.Any(t => string.Equals(t?["name"]?.GetValue<string>(), type, StringComparison.OrdinalIgnoreCase)))
        {
            var names = string.Join(", ", types.Select(t => t?["name"]?.GetValue<string>()).Where(n => n is not null));
            throw new TrackerException($"The project has no issue type named {type}; it has: {names}.", false);
        }

        var name = json["name"]?.GetValue<string>();
        return name is null ? connection.Target : $"{name} ({connection.Target})";
    }

    public async Task<ExternalTicket> CreateAsync(TrackerConnection connection, TrackerTicket ticket, CancellationToken cancellationToken)
    {
        var fields = new JsonObject
        {
            ["project"] = new JsonObject { ["key"] = connection.Target },
            ["summary"] = ticket.Title,
            ["issuetype"] = new JsonObject { ["name"] = connection.IssueType ?? DefaultIssueType },
            ["description"] = cloud ? ticket.Content.ToAdf() : ticket.Content.ToJiraWiki(),
        };
        if (ticket.Labels.Count > 0)
        {
            // Jira labels cannot hold spaces.
            fields["labels"] = new JsonArray([.. ticket.Labels.Select(label => (JsonNode)label.Replace(' ', '-'))]);
        }

        if (ticket.Assignee is not null)
        {
            fields["assignee"] = cloud ? new JsonObject { ["accountId"] = ticket.Assignee } : new JsonObject { ["name"] = ticket.Assignee };
        }

        using var request = Request(connection, HttpMethod.Post, "issue", TrackerHttp.JsonBody(new JsonObject { ["fields"] = fields }));
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "opening the issue").Json();
        var key = json["key"]?.GetValue<string>() ?? throw new TrackerException("Jira's answer has no issue key.", false);
        var url = $"{Site(connection.BaseUrl)}/browse/{Key(key)}";

        // The issue exists now: a failed upload is reported, but does not make the issue open again.
        string? warning = null;
        if (ticket.Screenshot is { } screenshot)
        {
            try
            {
                await AttachAsync(connection, key, screenshot, cancellationToken);
            }
            catch (TrackerException exception)
            {
                warning = exception.Message;
            }
        }

        return new ExternalTicket(key, url, warning);
    }

    private async Task AttachAsync(TrackerConnection connection, string key, TrackerAttachment attachment, CancellationToken cancellationToken)
    {
        var file = new ByteArrayContent(attachment.Content);
        file.Headers.ContentType = new MediaTypeHeaderValue(attachment.ContentType);
        var form = new MultipartFormDataContent { { file, "file", attachment.FileName } };
        using var request = Request(connection, HttpMethod.Post, $"issue/{Key(key)}/attachments", form);
        request.Headers.Add("X-Atlassian-Token", "no-check");
        TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "attaching the screenshot");
    }

    public async Task CommentAsync(TrackerConnection connection, string id, string text, CancellationToken cancellationToken)
    {
        var body = new JsonObject { ["body"] = cloud ? TicketContent.PlainAdf(text) : text };
        using var request = Request(connection, HttpMethod.Post, $"issue/{Key(id)}/comment", TrackerHttp.JsonBody(body));
        TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "writing the comment");
    }

    public async Task CloseAsync(TrackerConnection connection, string id, string comment, CancellationToken cancellationToken)
    {
        // Done first, and only when it is not done yet, so a retry after a failed comment writes the comment once.
        if (!await IsClosedAsync(connection, id, cancellationToken))
        {
            string transition;
            using (var request = Request(connection, HttpMethod.Get, $"issue/{Key(id)}/transitions"))
            {
                var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reading the issue's transitions").Json();
                transition = (json["transitions"] as JsonArray ?? [])
                    .FirstOrDefault(t => t?["to"]?["statusCategory"]?["key"]?.GetValue<string>() == "done")?["id"]?.GetValue<string>()
                    ?? throw new TrackerException("The issue has no transition to a status in the Done category that this token may use.", false);
            }

            var body = new JsonObject { ["transition"] = new JsonObject { ["id"] = transition } };
            using var move = Request(connection, HttpMethod.Post, $"issue/{Key(id)}/transitions", TrackerHttp.JsonBody(body));
            TrackerHttp.Ensure(await http.SendAsync(move, cancellationToken), "closing the issue");
        }

        await CommentAsync(connection, id, comment, cancellationToken);
    }

    public async Task<bool> IsClosedAsync(TrackerConnection connection, string id, CancellationToken cancellationToken)
    {
        using var request = Request(connection, HttpMethod.Get, $"issue/{Key(id)}?fields=status");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reading the issue").Json();
        return json["fields"]?["status"]?["statusCategory"]?["key"]?.GetValue<string>() == "done";
    }
}
