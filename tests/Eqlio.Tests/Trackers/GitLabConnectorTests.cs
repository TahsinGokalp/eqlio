using System.Text;
using System.Text.Json.Nodes;
using Eqlio.Core.Trackers;

namespace Eqlio.Tests.Trackers;

/// <summary>The GitLab connector against a fake self-managed GitLab API.</summary>
public sealed class GitLabConnectorTests : IAsyncLifetime
{
    private const string Token = "glpat-0123456789abcdefTOKEN";

    private readonly FakeTracker gitlab = new();
    private GitLabConnector connector = null!;
    private TrackerConnection connection = null!;

    public Task InitializeAsync()
    {
        connector = new GitLabConnector(TrackerSamples.Http());
        connection = new TrackerConnection(IssueTrackerKind.GitLab, new Uri(gitlab.Url + "/gitlab"), "web/site", null, Token, null);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await gitlab.DisposeAsync();

    [Fact]
    public async Task Opens_an_issue_with_an_uploaded_screenshot_labels_and_the_assignee_found_by_name()
    {
        gitlab.Handle = request => request switch
        {
            { Method: "POST", Path: "/gitlab/api/v4/projects/web%2Fsite/uploads" } =>
                FakeTracker.Response.Json(new JsonObject { ["markdown"] = "![issue-7](/uploads/abc/issue-7.webp)" }, 201),
            { Method: "GET", Path: "/gitlab/api/v4/users?username=ada" } =>
                FakeTracker.Response.Json(new JsonArray(new JsonObject { ["id"] = 17, ["username"] = "ada" })),
            { Method: "POST", Path: "/gitlab/api/v4/projects/web%2Fsite/issues" } =>
                FakeTracker.Response.Json(new JsonObject { ["iid"] = 5, ["web_url"] = "https://gitlab.example.org/web/site/-/issues/5" }, 201),
            _ => null,
        };

        var ticket = await connector.CreateAsync(
            connection, TrackerSamples.Ticket(["a11y", "a11y:critical"], "@ada", TrackerSamples.Screenshot()), CancellationToken.None);

        Assert.Equal(new ExternalTicket("5", "https://gitlab.example.org/web/site/-/issues/5"), ticket);
        Assert.All(gitlab.Requests, r => Assert.Equal(Token, r.Header("private-token")));
        var upload = Assert.Single(gitlab.Matching("POST", "/gitlab/api/v4/projects/web%2Fsite/uploads"));
        Assert.StartsWith("multipart/form-data", upload.Header("content-type"));
        Assert.Contains("filename=issue-7.webp", Encoding.Latin1.GetString(upload.RawBody));

        var issue = Assert.Single(gitlab.Matching("POST", "/gitlab/api/v4/projects/web%2Fsite/issues"));
        Assert.Equal("a11y,a11y:critical", issue.Json["labels"]!.GetValue<string>());
        Assert.Equal([17L], issue.Json["assignee_ids"]!.AsArray().Select(i => i!.GetValue<long>()));
        var description = issue.Json["description"]!.GetValue<string>();
        Assert.Contains("The element's screenshot is attached.", description);
        Assert.EndsWith("![issue-7](/uploads/abc/issue-7.webp)\n", description);
    }

    [Fact]
    public async Task A_numeric_assignee_is_used_as_it_is_and_an_unknown_name_is_refused()
    {
        gitlab.Handle = request => request switch
        {
            { Method: "GET", Path: "/gitlab/api/v4/users?username=nobody" } => FakeTracker.Response.Json(new JsonArray()),
            { Method: "POST" } => FakeTracker.Response.Json(new JsonObject { ["iid"] = 6, ["web_url"] = "u" }, 201),
            _ => null,
        };

        await connector.CreateAsync(connection, TrackerSamples.Ticket([], "23"), CancellationToken.None);
        Assert.Equal([23L], Assert.Single(gitlab.Requests).Json["assignee_ids"]!.AsArray().Select(i => i!.GetValue<long>()));

        var failure = await Assert.ThrowsAsync<TrackerException>(() => connector.CreateAsync(connection, TrackerSamples.Ticket([], "nobody"), CancellationToken.None));
        Assert.False(failure.Retry);
        Assert.Contains("no user named nobody", failure.Message);
    }

    [Fact]
    public async Task Closes_then_comments_tests_and_reads_the_state()
    {
        var state = "opened";
        gitlab.Handle = request => request switch
        {
            { Method: "PUT", Path: "/gitlab/api/v4/projects/web%2Fsite/issues/5" } => Close(),
            { Method: "POST", Path: "/gitlab/api/v4/projects/web%2Fsite/issues/5/notes" } => FakeTracker.Response.Json(new JsonObject { ["id"] = 1 }, 201),
            { Method: "GET", Path: "/gitlab/api/v4/projects/web%2Fsite/issues/5" } => FakeTracker.Response.Json(new JsonObject { ["state"] = state }),
            { Method: "GET", Path: "/gitlab/api/v4/projects/web%2Fsite" } =>
                FakeTracker.Response.Json(new JsonObject { ["path_with_namespace"] = "web/site", ["issues_enabled"] = true }),
            _ => null,
        };

        Assert.Equal("web/site", await connector.TestAsync(connection, CancellationToken.None));
        Assert.False(await connector.IsClosedAsync(connection, "5", CancellationToken.None));
        await connector.CloseAsync(connection, "5", "Fixed in Eqlio.", CancellationToken.None);
        Assert.True(await connector.IsClosedAsync(connection, "5", CancellationToken.None));

        Assert.Equal("close", Assert.Single(gitlab.Matching("PUT", "/")).Json["state_event"]!.GetValue<string>());
        Assert.Equal("Fixed in Eqlio.", Assert.Single(gitlab.Matching("POST", "/")).Json["body"]!.GetValue<string>());

        FakeTracker.Response Close()
        {
            state = "closed";
            return FakeTracker.Response.Json(new JsonObject { ["state"] = state });
        }
    }

    [Fact]
    public async Task A_server_error_is_retried_and_a_missing_project_is_not()
    {
        gitlab.Handle = request => request.Path.EndsWith("/issues", StringComparison.Ordinal)
            ? new FakeTracker.Response(502, "")
            : new FakeTracker.Response(404, "{\"message\":\"404 Project Not Found\"}");

        var busy = await Assert.ThrowsAsync<TrackerException>(() => connector.CreateAsync(connection, TrackerSamples.Ticket([], null), CancellationToken.None));
        Assert.True(busy.Retry);

        var missing = await Assert.ThrowsAsync<TrackerException>(() => connector.TestAsync(connection, CancellationToken.None));
        Assert.False(missing.Retry);
        Assert.Contains("404 Project Not Found", missing.Message);
    }
}
