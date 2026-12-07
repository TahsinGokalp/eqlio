using System.Text.Json.Nodes;
using Eqlio.Core.Trackers;

namespace Eqlio.Tests.Trackers;

/// <summary>The GitHub connector against a fake GitHub Enterprise Server API.</summary>
public sealed class GitHubConnectorTests : IAsyncLifetime
{
    private const string Token = "github_pat_0123456789abcdefTOKEN";

    private readonly FakeTracker github = new();
    private GitHubConnector connector = null!;
    private TrackerConnection connection = null!;

    public Task InitializeAsync()
    {
        connector = new GitHubConnector(TrackerSamples.Http());
        connection = new TrackerConnection(IssueTrackerKind.GitHub, new Uri(github.Url), "acme/web site", null, Token, null);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await github.DisposeAsync();

    [Fact]
    public void The_api_root_is_api_github_com_for_github_com_and_api_v3_on_a_server()
    {
        Assert.Equal("https://api.github.com/", GitHubConnector.ApiRoot(new Uri("https://github.com")).AbsoluteUri);
        Assert.Equal("https://git.example.org/api/v3/", GitHubConnector.ApiRoot(new Uri("https://git.example.org/")).AbsoluteUri);
    }

    [Fact]
    public async Task Opens_an_issue_with_labels_and_assignee_and_markdown_body()
    {
        github.Handle = request => request switch
        {
            { Method: "POST", Path: "/api/v3/repos/acme/web%20site/issues" } =>
                FakeTracker.Response.Json(new JsonObject { ["number"] = 42, ["html_url"] = "https://git.example.org/acme/web/issues/42" }, 201),
            _ => null,
        };

        var ticket = await connector.CreateAsync(connection, TrackerSamples.Ticket(["a11y", "a11y:critical"], "octocat"), CancellationToken.None);

        Assert.Equal(new ExternalTicket("42", "https://git.example.org/acme/web/issues/42"), ticket);
        var sent = Assert.Single(github.Requests);
        Assert.Equal($"Bearer {Token}", sent.Header("authorization"));
        Assert.Equal("2022-11-28", sent.Header("x-github-api-version"));
        Assert.Equal("Images must have alternative text (image-alt) on /about", sent.Json["title"]!.GetValue<string>());
        Assert.Equal(["a11y", "a11y:critical"], sent.Json["labels"]!.AsArray().Select(l => l!.GetValue<string>()));
        Assert.Equal(["octocat"], sent.Json["assignees"]!.AsArray().Select(l => l!.GetValue<string>()));
        var body = sent.Json["body"]!.GetValue<string>();
        Assert.Contains("**Rule:** Images must have alternative text (`image-alt`)", body);
        Assert.Contains("1.1.1 Non-text Content (Level A)", body);
        Assert.Contains("- <https://example.com/about>", body);
        Assert.Contains("```html\n<img src=\"logo.png\">\n```", body);
        Assert.Contains("[Open the issue in Eqlio](https://eqlio.example.org/issues/7)", body);
    }

    [Fact]
    public async Task Closes_then_comments_and_reads_the_state()
    {
        var closed = false;
        github.Handle = request => request switch
        {
            { Method: "PATCH", Path: "/api/v3/repos/acme/web%20site/issues/42" } => Close(),
            { Method: "POST", Path: "/api/v3/repos/acme/web%20site/issues/42/comments" } => FakeTracker.Response.Json(new JsonObject { ["id"] = 1 }, 201),
            { Method: "GET", Path: "/api/v3/repos/acme/web%20site/issues/42" } => FakeTracker.Response.Json(new JsonObject { ["state"] = closed ? "closed" : "open" }),
            _ => null,
        };

        Assert.False(await connector.IsClosedAsync(connection, "42", CancellationToken.None));
        await connector.CloseAsync(connection, "42", "Fixed in Eqlio.", CancellationToken.None);
        Assert.True(await connector.IsClosedAsync(connection, "42", CancellationToken.None));

        var patch = Assert.Single(github.Matching("PATCH", "/"));
        Assert.Equal("closed", patch.Json["state"]!.GetValue<string>());
        Assert.Equal("completed", patch.Json["state_reason"]!.GetValue<string>());
        Assert.Equal("Fixed in Eqlio.", Assert.Single(github.Matching("POST", "/")).Json["body"]!.GetValue<string>());

        FakeTracker.Response Close()
        {
            closed = true;
            return FakeTracker.Response.Json(new JsonObject { ["state"] = "closed" });
        }
    }

    [Fact]
    public async Task Tests_the_repository_and_reports_a_refused_token_without_retrying()
    {
        github.Handle = request => request.Header("authorization") == $"Bearer {Token}"
            ? FakeTracker.Response.Json(new JsonObject { ["full_name"] = "acme/web site", ["has_issues"] = true })
            : new FakeTracker.Response(401, "{\"message\":\"Bad credentials\"}");

        Assert.Equal("acme/web site", await connector.TestAsync(connection, CancellationToken.None));

        var failure = await Assert.ThrowsAsync<TrackerException>(() => connector.TestAsync(connection with { Token = "wrong" }, CancellationToken.None));
        Assert.False(failure.Retry);
        Assert.Equal(401, failure.Status);
        Assert.Equal("Failed reaching the repository: the token was not accepted (401). Bad credentials", failure.Message);
    }

    [Fact]
    public async Task A_rate_limit_is_retried_after_the_reset_time()
    {
        var reset = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds();
        github.Handle = _ => new FakeTracker.Response(
            403,
            "{\"message\":\"API rate limit exceeded\"}",
            new Dictionary<string, string> { ["x-ratelimit-remaining"] = "0", ["x-ratelimit-reset"] = reset.ToString() });

        var failure = await Assert.ThrowsAsync<TrackerException>(
            () => connector.CreateAsync(connection, TrackerSamples.Ticket([], null), CancellationToken.None));

        Assert.True(failure.Retry);
        Assert.InRange(failure.RetryAfter!.Value, TimeSpan.FromMinutes(9), TimeSpan.FromMinutes(11));
        Assert.Contains("rate limit", failure.Message);
    }

    [Fact]
    public async Task An_internal_address_not_on_the_allow_list_is_refused_before_any_request()
    {
        var strict = new GitHubConnector(TrackerSamples.Http(allowLoopback: false));

        var failure = await Assert.ThrowsAsync<TrackerException>(() => strict.TestAsync(connection, CancellationToken.None));

        Assert.False(failure.Retry);
        Assert.Contains("Use an https address", failure.Message);
        Assert.Empty(github.Requests);
        var https = connection with { BaseUrl = new Uri("https://127.0.0.1:1/") };
        failure = await Assert.ThrowsAsync<TrackerException>(() => strict.TestAsync(https, CancellationToken.None));
        Assert.Contains("is on the internal network", failure.Message);
    }

    [Fact]
    public async Task A_redirect_is_not_followed_so_the_token_stays_with_the_tracker()
    {
        await using var elsewhere = new FakeTracker();
        github.Handle = _ => new FakeTracker.Response(302, "", new Dictionary<string, string> { ["Location"] = elsewhere.Url + "/steal" });

        var failure = await Assert.ThrowsAsync<TrackerException>(() => connector.TestAsync(connection, CancellationToken.None));

        Assert.Contains("redirect", failure.Message);
        Assert.Empty(elsewhere.Requests);
    }
}
