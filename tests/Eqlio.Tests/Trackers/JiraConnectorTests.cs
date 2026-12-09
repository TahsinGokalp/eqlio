using System.Text;
using System.Text.Json.Nodes;
using Eqlio.Core.Trackers;

namespace Eqlio.Tests.Trackers;

/// <summary>The Jira connector against fake Jira Cloud (REST API 3) and Data Center (REST API 2) servers.</summary>
public sealed class JiraConnectorTests : IAsyncLifetime
{
    private const string Token = "ATATT3xFfGF0-jira-TOKEN";

    private readonly FakeTracker jira = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await jira.DisposeAsync();

    private TrackerConnection Cloud() =>
        new(IssueTrackerKind.JiraCloud, new Uri(jira.Url), "WEB", "ada@example.org", Token, null);

    private TrackerConnection DataCenter() =>
        new(IssueTrackerKind.JiraDataCenter, new Uri(jira.Url + "/jira"), "WEB", null, Token, "Task");

    [Fact]
    public async Task Jira_Cloud_opens_an_issue_with_an_adf_description_and_attaches_the_screenshot()
    {
        jira.Handle = request => request switch
        {
            { Method: "POST", Path: "/rest/api/3/issue" } => FakeTracker.Response.Json(new JsonObject { ["id"] = "10001", ["key"] = "WEB-12" }, 201),
            { Method: "POST", Path: "/rest/api/3/issue/WEB-12/attachments" } => FakeTracker.Response.Json(new JsonArray(new JsonObject { ["id"] = "1" })),
            _ => null,
        };
        var connector = new JiraConnector(TrackerSamples.Http(), cloud: true);

        var ticket = await connector.CreateAsync(
            Cloud(), TrackerSamples.Ticket(["a11y", "needs triage"], "5b10ac8d82e05b22cc7d4ef5", TrackerSamples.Screenshot()), CancellationToken.None);

        Assert.Equal(new ExternalTicket("WEB-12", jira.Url + "/browse/WEB-12"), ticket);
        var basic = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"ada@example.org:{Token}"));
        Assert.All(jira.Requests, r => Assert.Equal(basic, r.Header("authorization")));

        var fields = jira.Matching("POST", "/rest/api/3/issue")[0].Json["fields"]!;
        Assert.Equal("WEB", fields["project"]!["key"]!.GetValue<string>());
        Assert.Equal("Bug", fields["issuetype"]!["name"]!.GetValue<string>());
        Assert.Equal(["a11y", "needs-triage"], fields["labels"]!.AsArray().Select(l => l!.GetValue<string>()));
        Assert.Equal("5b10ac8d82e05b22cc7d4ef5", fields["assignee"]!["accountId"]!.GetValue<string>());
        var description = fields["description"]!;
        Assert.Equal("doc", description["type"]!.GetValue<string>());
        Assert.Equal(1, description["version"]!.GetValue<int>());
        var adf = description.ToJsonString();
        Assert.Contains("\"type\":\"codeBlock\"", adf);
        Assert.Contains("\"href\":\"https://eqlio.example.org/issues/7\"", adf);

        var attachment = Assert.Single(jira.Matching("POST", "/rest/api/3/issue/WEB-12/attachments"));
        Assert.Equal("no-check", attachment.Header("x-atlassian-token"));
        Assert.StartsWith("multipart/form-data", attachment.Header("content-type"));
    }

    [Fact]
    public async Task A_failed_attachment_keeps_the_opened_issue_and_reports_a_warning()
    {
        jira.Handle = request => request switch
        {
            { Method: "POST", Path: "/rest/api/3/issue" } => FakeTracker.Response.Json(new JsonObject { ["key"] = "WEB-13" }, 201),
            { Method: "POST", Path: "/rest/api/3/issue/WEB-13/attachments" } => new FakeTracker.Response(403, "{\"errorMessages\":[\"Attachments are disabled.\"]}"),
            _ => null,
        };
        var connector = new JiraConnector(TrackerSamples.Http(), cloud: true);

        var ticket = await connector.CreateAsync(Cloud(), TrackerSamples.Ticket([], null, TrackerSamples.Screenshot()), CancellationToken.None);

        Assert.Equal("WEB-13", ticket.Id);
        Assert.Equal("Failed attaching the screenshot: the token may not do this (403). Attachments are disabled.", ticket.Warning);
    }

    [Fact]
    public async Task Jira_Data_Center_uses_a_bearer_token_wiki_markup_and_the_user_name()
    {
        jira.Handle = request => request switch
        {
            { Method: "POST", Path: "/jira/rest/api/2/issue" } => FakeTracker.Response.Json(new JsonObject { ["key"] = "WEB-3" }, 201),
            { Method: "GET", Path: "/jira/rest/api/2/project/WEB" } => FakeTracker.Response.Json(new JsonObject
            {
                ["name"] = "Website",
                ["issueTypes"] = new JsonArray(new JsonObject { ["name"] = "Bug" }, new JsonObject { ["name"] = "Task" }),
            }),
            _ => null,
        };
        var connector = new JiraConnector(TrackerSamples.Http(), cloud: false);

        Assert.Equal("Website (WEB)", await connector.TestAsync(DataCenter(), CancellationToken.None));
        var ticket = await connector.CreateAsync(DataCenter(), TrackerSamples.Ticket([], "jdoe"), CancellationToken.None);

        Assert.Equal(jira.Url + "/jira/browse/WEB-3", ticket.Url);
        Assert.All(jira.Requests, r => Assert.Equal($"Bearer {Token}", r.Header("authorization")));
        var fields = jira.Matching("POST", "/jira/rest/api/2/issue")[0].Json["fields"]!;
        Assert.Equal("Task", fields["issuetype"]!["name"]!.GetValue<string>());
        Assert.Equal("jdoe", fields["assignee"]!["name"]!.GetValue<string>());
        var description = fields["description"]!.GetValue<string>();
        Assert.Contains("*Rule:* Images must have alternative text ({{image\\-alt}})", description);
        Assert.Contains("{noformat}\n<img src=\"logo.png\">\n{noformat}", description);
        Assert.Contains("[Open the issue in Eqlio|https://eqlio.example.org/issues/7]", description);

        var wrongType = await Assert.ThrowsAsync<TrackerException>(
            () => connector.TestAsync(DataCenter() with { IssueType = "Defect" }, CancellationToken.None));
        Assert.Equal("The project has no issue type named Defect; it has: Bug, Task.", wrongType.Message);
    }

    [Fact]
    public async Task Closing_takes_the_transition_to_done_then_comments_and_skips_it_when_already_done()
    {
        var category = "indeterminate";
        jira.Handle = request => request switch
        {
            { Method: "GET", Path: "/rest/api/3/issue/WEB-12?fields=status" } =>
                FakeTracker.Response.Json(new JsonObject { ["fields"] = new JsonObject { ["status"] = new JsonObject { ["statusCategory"] = new JsonObject { ["key"] = category } } } }),
            { Method: "GET", Path: "/rest/api/3/issue/WEB-12/transitions" } => FakeTracker.Response.Json(new JsonObject
            {
                ["transitions"] = new JsonArray(
                    new JsonObject { ["id"] = "21", ["to"] = new JsonObject { ["statusCategory"] = new JsonObject { ["key"] = "indeterminate" } } },
                    new JsonObject { ["id"] = "31", ["to"] = new JsonObject { ["statusCategory"] = new JsonObject { ["key"] = "done" } } }),
            }),
            { Method: "POST", Path: "/rest/api/3/issue/WEB-12/transitions" } => Done(),
            { Method: "POST", Path: "/rest/api/3/issue/WEB-12/comment" } => FakeTracker.Response.Json(new JsonObject { ["id"] = "1" }, 201),
            _ => null,
        };
        var connector = new JiraConnector(TrackerSamples.Http(), cloud: true);

        await connector.CloseAsync(Cloud(), "WEB-12", "Fixed in Eqlio.\nhttps://eqlio.example.org/issues/7", CancellationToken.None);
        Assert.True(await connector.IsClosedAsync(Cloud(), "WEB-12", CancellationToken.None));
        await connector.CloseAsync(Cloud(), "WEB-12", "Fixed in Eqlio.", CancellationToken.None);

        var transition = Assert.Single(jira.Matching("POST", "/rest/api/3/issue/WEB-12/transitions"));
        Assert.Equal("31", transition.Json["transition"]!["id"]!.GetValue<string>());
        var comments = jira.Matching("POST", "/rest/api/3/issue/WEB-12/comment");
        Assert.Equal(2, comments.Count);
        var first = comments[0].Json["body"]!.ToJsonString();
        Assert.Contains("\"text\":\"Fixed in Eqlio.\"", first);
        Assert.Contains("\"href\":\"https://eqlio.example.org/issues/7\"", first);

        FakeTracker.Response Done()
        {
            category = "done";
            return new FakeTracker.Response(204);
        }
    }

    [Fact]
    public async Task Closing_without_a_transition_to_done_fails_without_retrying()
    {
        jira.Handle = request => request switch
        {
            { Method: "GET", Path: "/rest/api/3/issue/WEB-12?fields=status" } =>
                FakeTracker.Response.Json(new JsonObject { ["fields"] = new JsonObject { ["status"] = new JsonObject { ["statusCategory"] = new JsonObject { ["key"] = "new" } } } }),
            { Method: "GET", Path: "/rest/api/3/issue/WEB-12/transitions" } => FakeTracker.Response.Json(new JsonObject { ["transitions"] = new JsonArray() }),
            _ => null,
        };
        var connector = new JiraConnector(TrackerSamples.Http(), cloud: true);

        var failure = await Assert.ThrowsAsync<TrackerException>(() => connector.CloseAsync(Cloud(), "WEB-12", "Fixed.", CancellationToken.None));

        Assert.False(failure.Retry);
        Assert.Contains("no transition", failure.Message);
    }

    [Fact]
    public async Task A_rate_limit_answer_is_retried_after_the_time_jira_asks_for()
    {
        jira.Handle = _ => new FakeTracker.Response(429, "", new Dictionary<string, string> { ["Retry-After"] = "120" });
        var connector = new JiraConnector(TrackerSamples.Http(), cloud: true);

        var failure = await Assert.ThrowsAsync<TrackerException>(() => connector.CreateAsync(Cloud(), TrackerSamples.Ticket([], null), CancellationToken.None));

        Assert.True(failure.Retry);
        Assert.Equal(TimeSpan.FromSeconds(120), failure.RetryAfter);
    }
}
