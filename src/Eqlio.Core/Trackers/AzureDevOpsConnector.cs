using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace Eqlio.Core.Trackers;

/// <summary>
/// Azure DevOps Services or Server: work items of one project (<c>organization/project</c>; on a Server the collection
/// takes the organization's place), through the REST API 7.1 with a personal access token with the Work Items (Read &amp;
/// write) scope. The description is HTML (the Repro Steps field for a Bug). Closing sets the first state of the work item
/// type in the Completed category, with the comment in the same change. The screenshot is uploaded first and linked.
/// </summary>
public sealed class AzureDevOpsConnector(TrackerHttp http) : IIssueTrackerConnector
{
    public const string DefaultUrl = "https://dev.azure.com";
    public const string DefaultWorkItemType = "Bug";
    private const string ApiVersion = "api-version=7.1";

    public IssueTrackerKind Kind => IssueTrackerKind.AzureDevOps;

    public bool SupportsAttachments => true;

    private static (string Organization, string Project) Split(TrackerConnection connection)
    {
        var parts = connection.Target.Split('/', 2);
        return parts.Length == 2 && parts[0].Length > 0 && parts[1].Length > 0
            ? (Uri.EscapeDataString(parts[0]), Uri.EscapeDataString(parts[1]))
            : throw new TrackerException("Enter the target as organization/project.", false);
    }

    private static string Root(Uri baseUrl) => baseUrl.GetLeftPart(UriPartial.Authority) + baseUrl.AbsolutePath.TrimEnd('/');

    private static string ProjectRoot(TrackerConnection connection)
    {
        var (organization, project) = Split(connection);
        return $"{Root(connection.BaseUrl)}/{organization}/{project}/_apis";
    }

    private static string Type(TrackerConnection connection) => connection.IssueType ?? DefaultWorkItemType;

    private static HttpRequestMessage Request(TrackerConnection connection, HttpMethod method, string url, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, new Uri(url)) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + connection.Token)));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    private static StringContent Patch(JsonArray operations) => TrackerHttp.JsonBody(operations, "application/json-patch+json");

    private static JsonObject Add(string path, JsonNode value) => new() { ["op"] = "add", ["path"] = path, ["value"] = value };

    public async Task<string> TestAsync(TrackerConnection connection, CancellationToken cancellationToken)
    {
        var (organization, project) = Split(connection);
        string name;
        using (var request = Request(connection, HttpMethod.Get, $"{Root(connection.BaseUrl)}/{organization}/_apis/projects/{project}?{ApiVersion}"))
        {
            var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reaching the project").Json();
            name = json["name"]?.GetValue<string>() ?? connection.Target;
        }

        using var type = Request(
            connection, HttpMethod.Get, $"{ProjectRoot(connection)}/wit/workitemtypes/{Uri.EscapeDataString(Type(connection))}?{ApiVersion}");
        var answer = await http.SendAsync(type, cancellationToken);
        if (answer.Status == 404)
        {
            throw new TrackerException($"The project has no work item type named {Type(connection)}.", false, 404);
        }

        TrackerHttp.Ensure(answer, "reading the work item type");
        return name;
    }

    public async Task<ExternalTicket> CreateAsync(TrackerConnection connection, TrackerTicket ticket, CancellationToken cancellationToken)
    {
        var type = Type(connection);
        var descriptionField = string.Equals(type, "Bug", StringComparison.OrdinalIgnoreCase) ? "Microsoft.VSTS.TCM.ReproSteps" : "System.Description";
        var operations = new JsonArray
        {
            Add("/fields/System.Title", ticket.Title),
            Add($"/fields/{descriptionField}", ticket.Content.ToHtml()),
        };
        if (ticket.Labels.Count > 0)
        {
            operations.Add(Add("/fields/System.Tags", string.Join("; ", ticket.Labels)));
        }

        if (ticket.Assignee is not null)
        {
            operations.Add(Add("/fields/System.AssignedTo", ticket.Assignee));
        }

        if (ticket.Screenshot is { } screenshot)
        {
            var url = await UploadAsync(connection, screenshot, cancellationToken);
            operations.Add(Add("/relations/-", new JsonObject
            {
                ["rel"] = "AttachedFile",
                ["url"] = url,
                ["attributes"] = new JsonObject { ["comment"] = "Screenshot of the element" },
            }));
        }

        using var request = Request(
            connection, HttpMethod.Post, $"{ProjectRoot(connection)}/wit/workitems/${Uri.EscapeDataString(type)}?{ApiVersion}", Patch(operations));
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "opening the work item").Json();
        var id = json["id"]?.GetValue<long>() ?? throw new TrackerException("Azure DevOps' answer has no work item id.", false);
        var link = json["_links"]?["html"]?["href"]?.GetValue<string>()
            ?? $"{Root(connection.BaseUrl)}/{Split(connection).Organization}/{Split(connection).Project}/_workitems/edit/{id}";
        return new ExternalTicket(id.ToString(CultureInfo.InvariantCulture), link);
    }

    private async Task<string> UploadAsync(TrackerConnection connection, TrackerAttachment attachment, CancellationToken cancellationToken)
    {
        var content = new ByteArrayContent(attachment.Content);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var request = Request(
            connection,
            HttpMethod.Post,
            $"{ProjectRoot(connection)}/wit/attachments?fileName={Uri.EscapeDataString(attachment.FileName)}&{ApiVersion}",
            content);
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "uploading the screenshot").Json();
        return json["url"]?.GetValue<string>() ?? throw new TrackerException("Azure DevOps' answer to the upload has no address.", false);
    }

    private static string WorkItem(TrackerConnection connection, string id) =>
        $"{ProjectRoot(connection)}/wit/workitems/{Uri.EscapeDataString(id)}";

    public async Task CommentAsync(TrackerConnection connection, string id, string text, CancellationToken cancellationToken)
    {
        using var request = Request(
            connection,
            HttpMethod.Patch,
            $"{WorkItem(connection, id)}?{ApiVersion}",
            Patch([Add("/fields/System.History", TicketContent.PlainHtml(text))]));
        TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "writing the comment");
    }

    public async Task CloseAsync(TrackerConnection connection, string id, string comment, CancellationToken cancellationToken)
    {
        var (closed, type) = await StateAsync(connection, id, cancellationToken);
        if (closed)
        {
            await CommentAsync(connection, id, comment, cancellationToken);
            return;
        }

        var states = await StatesAsync(connection, type, cancellationToken);
        var done = states.FirstOrDefault(s => s.Category == "Completed").Name
            ?? throw new TrackerException($"The work item type {type} has no state in the Completed category.", false);
        using var request = Request(
            connection,
            HttpMethod.Patch,
            $"{WorkItem(connection, id)}?{ApiVersion}",
            Patch([Add("/fields/System.State", done), Add("/fields/System.History", TicketContent.PlainHtml(comment))]));
        TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "closing the work item");
    }

    public async Task<bool> IsClosedAsync(TrackerConnection connection, string id, CancellationToken cancellationToken) =>
        (await StateAsync(connection, id, cancellationToken)).Closed;

    /// <summary>Whether the work item is in a Completed or Removed state, and its type.</summary>
    private async Task<(bool Closed, string Type)> StateAsync(TrackerConnection connection, string id, CancellationToken cancellationToken)
    {
        using var request = Request(
            connection, HttpMethod.Get, $"{WorkItem(connection, id)}?fields=System.State,System.WorkItemType&{ApiVersion}");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reading the work item").Json();
        var state = json["fields"]?["System.State"]?.GetValue<string>();
        var type = json["fields"]?["System.WorkItemType"]?.GetValue<string>() ?? Type(connection);
        var category = (await StatesAsync(connection, type, cancellationToken)).FirstOrDefault(s => s.Name == state).Category;
        return (category is "Completed" or "Removed", type);
    }

    private async Task<IReadOnlyList<(string Name, string Category)>> StatesAsync(
        TrackerConnection connection, string type, CancellationToken cancellationToken)
    {
        using var request = Request(
            connection, HttpMethod.Get, $"{ProjectRoot(connection)}/wit/workitemtypes/{Uri.EscapeDataString(type)}/states?{ApiVersion}");
        var json = TrackerHttp.Ensure(await http.SendAsync(request, cancellationToken), "reading the work item type's states").Json();
        return (json["value"] as JsonArray ?? [])
            .Select(s => (s?["name"]?.GetValue<string>() ?? string.Empty, s?["category"]?.GetValue<string>() ?? string.Empty))
            .ToList();
    }
}
