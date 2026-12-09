using System.Text;
using System.Text.Json.Nodes;
using Eqlio.Core.Trackers;

namespace Eqlio.Tests.Trackers;

/// <summary>The Azure DevOps connector against a fake Azure DevOps Server.</summary>
public sealed class AzureDevOpsConnectorTests : IAsyncLifetime
{
    private const string Token = "azdo-pat-0123456789abcdefTOKEN";
    private const string Project = "/tfs/Default%20Collection/Web%20Site/_apis";

    private readonly FakeTracker azure = new();
    private AzureDevOpsConnector connector = null!;
    private TrackerConnection connection = null!;
    private string state = "New";

    public Task InitializeAsync()
    {
        connector = new AzureDevOpsConnector(TrackerSamples.Http());
        connection = new TrackerConnection(IssueTrackerKind.AzureDevOps, new Uri(azure.Url + "/tfs"), "Default Collection/Web Site", null, Token, null);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await azure.DisposeAsync();

    private FakeTracker.Response? Common(FakeTracker.Request request) => request switch
    {
        { Method: "GET", Path: $"{Project}/wit/workitems/77?fields=System.State,System.WorkItemType&api-version=7.1" } =>
            FakeTracker.Response.Json(new JsonObject { ["fields"] = new JsonObject { ["System.State"] = state, ["System.WorkItemType"] = "Bug" } }),
        { Method: "GET", Path: $"{Project}/wit/workitemtypes/Bug/states?api-version=7.1" } => FakeTracker.Response.Json(new JsonObject
        {
            ["value"] = new JsonArray(
                new JsonObject { ["name"] = "New", ["category"] = "Proposed" },
                new JsonObject { ["name"] = "Active", ["category"] = "InProgress" },
                new JsonObject { ["name"] = "Resolved", ["category"] = "Resolved" },
                new JsonObject { ["name"] = "Closed", ["category"] = "Completed" }),
        }),
        _ => null,
    };

    [Fact]
    public async Task Opens_a_bug_with_repro_steps_tags_assignee_and_the_uploaded_screenshot()
    {
        azure.Handle = request => request switch
        {
            { Method: "POST", Path: $"{Project}/wit/attachments?fileName=issue-7.webp&api-version=7.1" } =>
                FakeTracker.Response.Json(new JsonObject { ["id"] = "a1", ["url"] = "https://azure.example.org/attachments/a1" }, 201),
            { Method: "POST", Path: $"{Project}/wit/workitems/$Bug?api-version=7.1" } => FakeTracker.Response.Json(new JsonObject
            {
                ["id"] = 77,
                ["_links"] = new JsonObject { ["html"] = new JsonObject { ["href"] = "https://azure.example.org/_workitems/edit/77" } },
            }),
            _ => null,
        };

        var ticket = await connector.CreateAsync(
            connection, TrackerSamples.Ticket(["a11y", "a11y:critical"], "ada@example.org", TrackerSamples.Screenshot()), CancellationToken.None);

        Assert.Equal(new ExternalTicket("77", "https://azure.example.org/_workitems/edit/77"), ticket);
        var basic = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + Token));
        Assert.All(azure.Requests, r => Assert.Equal(basic, r.Header("authorization")));
        var upload = azure.Requests.First();
        Assert.Equal("application/octet-stream", upload.Header("content-type"));
        Assert.Equal(TrackerSamples.Screenshot().Content, upload.RawBody);

        var create = azure.Matching("POST", $"{Project}/wit/workitems/")[0];
        Assert.StartsWith("application/json-patch+json", create.Header("content-type"));
        var operations = create.Json.AsArray().ToDictionary(o => o!["path"]!.GetValue<string>(), o => o!["value"]!);
        Assert.Equal("Images must have alternative text (image-alt) on /about", operations["/fields/System.Title"].GetValue<string>());
        Assert.Equal("a11y; a11y:critical", operations["/fields/System.Tags"].GetValue<string>());
        Assert.Equal("ada@example.org", operations["/fields/System.AssignedTo"].GetValue<string>());
        var html = operations["/fields/Microsoft.VSTS.TCM.ReproSteps"].GetValue<string>();
        Assert.Contains("<pre><code>&lt;img src=&quot;logo.png&quot;&gt;</code></pre>", html);
        Assert.Contains("<a href=\"https://eqlio.example.org/issues/7\">Open the issue in Eqlio</a>", html);
        Assert.Equal("https://azure.example.org/attachments/a1", operations["/relations/-"]["url"]!.GetValue<string>());
    }

    [Fact]
    public async Task Another_work_item_type_takes_the_description_field()
    {
        azure.Handle = request => request.Method == "POST"
            ? FakeTracker.Response.Json(new JsonObject { ["id"] = 78 })
            : null;

        var ticket = await connector.CreateAsync(connection with { IssueType = "User Story" }, TrackerSamples.Ticket([], null), CancellationToken.None);

        var create = Assert.Single(azure.Requests);
        Assert.Equal($"{Project}/wit/workitems/$User%20Story?api-version=7.1", create.Path);
        Assert.Contains(create.Json.AsArray(), o => o!["path"]!.GetValue<string>() == "/fields/System.Description");
        Assert.EndsWith("/Default%20Collection/Web%20Site/_workitems/edit/78", ticket.Url);
    }

    [Fact]
    public async Task Closing_sets_the_completed_state_with_the_comment_in_one_change()
    {
        azure.Handle = request => Common(request) ?? (request switch
        {
            { Method: "PATCH", Path: $"{Project}/wit/workitems/77?api-version=7.1" } => Patched(request),
            _ => null,
        });

        Assert.False(await connector.IsClosedAsync(connection, "77", CancellationToken.None));
        await connector.CloseAsync(connection, "77", "Fixed in Eqlio.\nhttps://eqlio.example.org/issues/7", CancellationToken.None);
        Assert.True(await connector.IsClosedAsync(connection, "77", CancellationToken.None));

        var patch = Assert.Single(azure.Matching("PATCH", "/"));
        var operations = patch.Json.AsArray().ToDictionary(o => o!["path"]!.GetValue<string>(), o => o!["value"]!.GetValue<string>());
        Assert.Equal("Closed", operations["/fields/System.State"]);
        Assert.Equal(
            "<p>Fixed in Eqlio.</p><p><a href=\"https://eqlio.example.org/issues/7\">https://eqlio.example.org/issues/7</a></p>",
            operations["/fields/System.History"]);

        // Already closed: only the comment.
        await connector.CloseAsync(connection, "77", "Fixed again.", CancellationToken.None);
        var second = azure.Matching("PATCH", "/")[1];
        Assert.Equal(["/fields/System.History"], second.Json.AsArray().Select(o => o!["path"]!.GetValue<string>()));

        FakeTracker.Response Patched(FakeTracker.Request patched)
        {
            if (patched.Json.AsArray().Any(o => o!["path"]!.GetValue<string>() == "/fields/System.State"))
            {
                state = "Closed";
            }

            return FakeTracker.Response.Json(new JsonObject { ["id"] = 77 });
        }
    }

    [Fact]
    public async Task Testing_checks_the_project_and_the_work_item_type()
    {
        azure.Handle = request => request switch
        {
            { Method: "GET", Path: "/tfs/Default%20Collection/_apis/projects/Web%20Site?api-version=7.1" } =>
                FakeTracker.Response.Json(new JsonObject { ["name"] = "Web Site" }),
            { Method: "GET", Path: $"{Project}/wit/workitemtypes/Bug?api-version=7.1" } => FakeTracker.Response.Json(new JsonObject { ["name"] = "Bug" }),
            _ => null,
        };

        Assert.Equal("Web Site", await connector.TestAsync(connection, CancellationToken.None));
        var failure = await Assert.ThrowsAsync<TrackerException>(() => connector.TestAsync(connection with { IssueType = "Defect" }, CancellationToken.None));
        Assert.Equal("The project has no work item type named Defect.", failure.Message);

        var target = await Assert.ThrowsAsync<TrackerException>(() => connector.TestAsync(connection with { Target = "only-one-part" }, CancellationToken.None));
        Assert.Equal("Enter the target as organization/project.", target.Message);
    }
}
