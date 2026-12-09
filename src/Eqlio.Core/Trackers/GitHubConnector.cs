using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace Eqlio.Core.Trackers;

/// <summary>
/// GitHub and GitHub Enterprise Server: issues of one repository (<c>owner/repository</c>), through the REST API with a
/// fine-grained personal access token (Issues: read and write; Metadata: read). The API takes no file uploads, so the
/// screenshot cannot be attached.
/// </summary>
public sealed class GitHubConnector(TrackerHttp http) : IIssueTrackerConnector
{
    public const string DefaultUrl = "https://github.com";

    public IssueTrackerKind Kind => IssueTrackerKind.GitHub;

    public bool SupportsAttachments => false;

    /// <summary>The API's root: <c>api.github.com</c> for github.com, <c>/api/v3</c> on a GitHub Enterprise Server.</summary>
    public static Uri ApiRoot(Uri baseUrl) =>
        baseUrl.Host is "github.com" or "www.github.com" or "api.github.com"
            ? new Uri("https://api.github.com/")
            : new Uri(baseUrl.GetLeftPart(UriPartial.Authority) + baseUrl.AbsolutePath.TrimEnd('/') + "/api/v3/");

    private static string Repository(TrackerConnection connection) =>
        string.Join('/', connection.Target.Split('/').Select(Uri.EscapeDataString));

    private HttpRequestMessage Request(TrackerConnection connection, HttpMethod method, string path, JsonNode? body = null)
    {
        var request = new HttpRequestMessage(method, new Uri(ApiRoot(connection.BaseUrl), path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", connection.Token);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        if (body is not null)
        {
            request.Content = TrackerHttp.JsonBody(body);
        }

        return request;
    }

    public async Task<string> TestAsync(TrackerConnection connection, CancellationToken cancellationToken)
    {
        using var request = Request(connection, HttpMethod.Get, $"repos/{Repository(connection)}");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reaching the repository").Json();
        if (json["has_issues"]?.GetValue<bool>() == false)
        {
            throw new TrackerException("The repository has issues turned off.", false);
        }

        return json["full_name"]?.GetValue<string>() ?? connection.Target;
    }

    public async Task<ExternalTicket> CreateAsync(TrackerConnection connection, TrackerTicket ticket, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["title"] = ticket.Title,
            ["body"] = ticket.Content.ToMarkdown(),
        };
        if (ticket.Labels.Count > 0)
        {
            body["labels"] = new JsonArray([.. ticket.Labels.Select(label => (JsonNode)label)]);
        }

        if (ticket.Assignee is not null)
        {
            body["assignees"] = new JsonArray(ticket.Assignee);
        }

        using var request = Request(connection, HttpMethod.Post, $"repos/{Repository(connection)}/issues", body);
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "opening the issue").Json();
        var number = json["number"]?.GetValue<long>() ?? throw new TrackerException("GitHub's answer has no issue number.", false);
        return new ExternalTicket(number.ToString(System.Globalization.CultureInfo.InvariantCulture), json["html_url"]?.GetValue<string>() ?? string.Empty);
    }

    public async Task CommentAsync(TrackerConnection connection, string id, string text, CancellationToken cancellationToken)
    {
        using var request = Request(
            connection, HttpMethod.Post, $"repos/{Repository(connection)}/issues/{Uri.EscapeDataString(id)}/comments", new JsonObject { ["body"] = text });
        TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "writing the comment");
    }

    public async Task CloseAsync(TrackerConnection connection, string id, string comment, CancellationToken cancellationToken)
    {
        // Closed first: closing again is harmless, so a retry after a failed comment writes the comment once.
        using (var request = Request(
            connection,
            HttpMethod.Patch,
            $"repos/{Repository(connection)}/issues/{Uri.EscapeDataString(id)}",
            new JsonObject { ["state"] = "closed", ["state_reason"] = "completed" }))
        {
            TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "closing the issue");
        }

        await CommentAsync(connection, id, comment, cancellationToken);
    }

    public async Task<bool> IsClosedAsync(TrackerConnection connection, string id, CancellationToken cancellationToken)
    {
        using var request = Request(connection, HttpMethod.Get, $"repos/{Repository(connection)}/issues/{Uri.EscapeDataString(id)}");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reading the issue").Json();
        return json["state"]?.GetValue<string>() == "closed";
    }
}
