using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace Eqlio.Core.Trackers;

/// <summary>
/// GitLab, on gitlab.com or a self-managed instance: issues of one project (its path, such as <c>group/web</c>, or its
/// numeric id), through the REST API v4 with a project, group or personal access token with the <c>api</c> scope and at
/// least the Reporter role (Planner on newer versions). The screenshot is uploaded to the project and shown in the issue.
/// </summary>
public sealed class GitLabConnector(TrackerHttp http) : IIssueTrackerConnector
{
    public const string DefaultUrl = "https://gitlab.com";

    public IssueTrackerKind Kind => IssueTrackerKind.GitLab;

    public bool SupportsAttachments => true;

    private static Uri ApiRoot(Uri baseUrl) =>
        new(baseUrl.GetLeftPart(UriPartial.Authority) + baseUrl.AbsolutePath.TrimEnd('/') + "/api/v4/");

    private static string Project(TrackerConnection connection) => Uri.EscapeDataString(connection.Target);

    private static HttpRequestMessage Request(TrackerConnection connection, HttpMethod method, string path, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, new Uri(ApiRoot(connection.BaseUrl), path)) { Content = content };
        request.Headers.Add("PRIVATE-TOKEN", connection.Token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    public async Task<string> TestAsync(TrackerConnection connection, CancellationToken cancellationToken)
    {
        using var request = Request(connection, HttpMethod.Get, $"projects/{Project(connection)}");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reaching the project").Json();
        if (json["issues_enabled"] is JsonValue enabled && enabled.TryGetValue<bool>(out var on) && !on)
        {
            throw new TrackerException("The project has issues turned off.", false);
        }

        return json["path_with_namespace"]?.GetValue<string>() ?? connection.Target;
    }

    public async Task<ExternalTicket> CreateAsync(TrackerConnection connection, TrackerTicket ticket, CancellationToken cancellationToken)
    {
        var description = ticket.Content.ToMarkdown();
        if (ticket.Screenshot is { } screenshot)
        {
            description += "\n" + await UploadAsync(connection, screenshot, cancellationToken) + "\n";
        }

        var body = new JsonObject
        {
            ["title"] = ticket.Title,
            ["description"] = description,
        };
        if (ticket.Labels.Count > 0)
        {
            body["labels"] = string.Join(',', ticket.Labels);
        }

        if (ticket.Assignee is not null)
        {
            body["assignee_ids"] = new JsonArray(await UserIdAsync(connection, ticket.Assignee, cancellationToken));
        }

        using var request = Request(connection, HttpMethod.Post, $"projects/{Project(connection)}/issues", TrackerHttp.JsonBody(body));
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "opening the issue").Json();
        var iid = json["iid"]?.GetValue<long>() ?? throw new TrackerException("GitLab's answer has no issue number.", false);
        return new ExternalTicket(iid.ToString(CultureInfo.InvariantCulture), json["web_url"]?.GetValue<string>() ?? string.Empty);
    }

    /// <summary>Uploads a file to the project; returns the Markdown that shows it.</summary>
    private async Task<string> UploadAsync(TrackerConnection connection, TrackerAttachment attachment, CancellationToken cancellationToken)
    {
        var file = new ByteArrayContent(attachment.Content);
        file.Headers.ContentType = new MediaTypeHeaderValue(attachment.ContentType);
        var form = new MultipartFormDataContent { { file, "file", attachment.FileName } };
        using var request = Request(connection, HttpMethod.Post, $"projects/{Project(connection)}/uploads", form);
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "uploading the screenshot").Json();
        return json["markdown"]?.GetValue<string>() ?? throw new TrackerException("GitLab's answer to the upload has no Markdown.", false);
    }

    /// <summary>A user's numeric id, from the id itself or the user name.</summary>
    private async Task<long> UserIdAsync(TrackerConnection connection, string user, CancellationToken cancellationToken)
    {
        if (long.TryParse(user, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            return id;
        }

        using var request = Request(connection, HttpMethod.Get, $"users?username={Uri.EscapeDataString(user.TrimStart('@'))}");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "finding the assignee").Json();
        return json is JsonArray { Count: > 0 } users && users[0]?["id"]?.GetValue<long>() is { } found
            ? found
            : throw new TrackerException($"GitLab has no user named {user}; check the assignee mapping.", false);
    }

    public async Task CommentAsync(TrackerConnection connection, string id, string text, CancellationToken cancellationToken)
    {
        using var request = Request(
            connection,
            HttpMethod.Post,
            $"projects/{Project(connection)}/issues/{Uri.EscapeDataString(id)}/notes",
            TrackerHttp.JsonBody(new JsonObject { ["body"] = text }));
        TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "writing the comment");
    }

    public async Task CloseAsync(TrackerConnection connection, string id, string comment, CancellationToken cancellationToken)
    {
        // Closed first: closing again is harmless, so a retry after a failed comment writes the comment once.
        using (var request = Request(
            connection,
            HttpMethod.Put,
            $"projects/{Project(connection)}/issues/{Uri.EscapeDataString(id)}",
            TrackerHttp.JsonBody(new JsonObject { ["state_event"] = "close" })))
        {
            TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "closing the issue");
        }

        await CommentAsync(connection, id, comment, cancellationToken);
    }

    public async Task<bool> IsClosedAsync(TrackerConnection connection, string id, CancellationToken cancellationToken)
    {
        using var request = Request(connection, HttpMethod.Get, $"projects/{Project(connection)}/issues/{Uri.EscapeDataString(id)}");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reading the issue").Json();
        return json["state"]?.GetValue<string>() == "closed";
    }
}
