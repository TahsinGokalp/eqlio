using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Trackers;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Trackers;

/// <summary>Issue tracker connections and opening issues through the API, with a fake GitHub Enterprise Server.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueTrackerApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Token = "github_pat_11ABCDEFG0123456789_secret-token-value";

    private readonly FakeTracker github = new();
    private int nextNumber = 100;
    private readonly HashSet<string> closed = [];

    public Task InitializeAsync()
    {
        github.Handle = request => request switch
        {
            { Method: "GET", Path: "/api/v3/repos/acme/web" } => FakeTracker.Response.Json(new JsonObject { ["full_name"] = "acme/web", ["has_issues"] = true }),
            { Method: "POST", Path: "/api/v3/repos/acme/web/issues" } => Opened(),
            { Method: "PATCH" } => Close(request.Path.Split('/')[^1]),
            { Method: "POST" } when request.Path.EndsWith("/comments", StringComparison.Ordinal) => FakeTracker.Response.Json(new JsonObject { ["id"] = 1 }, 201),
            { Method: "GET" } when request.Path.StartsWith("/api/v3/repos/acme/web/issues/", StringComparison.Ordinal) =>
                FakeTracker.Response.Json(new JsonObject { ["state"] = closed.Contains(request.Path.Split('/')[^1]) ? "closed" : "open" }),
            _ => null,
        };
        return Task.CompletedTask;

        FakeTracker.Response Opened()
        {
            var number = Interlocked.Increment(ref nextNumber);
            return FakeTracker.Response.Json(new JsonObject { ["number"] = number, ["html_url"] = $"https://git.example.org/acme/web/issues/{number}" }, 201);
        }

        FakeTracker.Response Close(string number)
        {
            lock (closed)
            {
                closed.Add(number);
            }

            return FakeTracker.Response.Json(new JsonObject { ["state"] = "closed" });
        }
    }

    public async Task DisposeAsync() => await github.DisposeAsync();

    private EqlioApp App() => new(postgres.NewDatabase(), new Dictionary<string, string?>
    {
        ["Alerts:RunJobs"] = "true",
        ["Scanner:AllowedPrivateTargets"] = "127.0.0.1",
        ["PublicUrl"] = "https://eqlio.example.org",
    });

    private async Task<Guid> ProjectAsync(TestClient admin)
    {
        var created = await admin.PostAsync("/api/projects", new { name = "Site " + Guid.NewGuid().ToString("N")[..6], baseUrl = "https://example.com/" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
    }

    private Task<HttpResponseMessage> ConnectAsync(TestClient admin, Guid project, object? overrides = null)
    {
        var body = new Dictionary<string, object?>
        {
            ["kind"] = "gitHub",
            ["baseUrl"] = github.Url,
            ["target"] = "acme/web",
            ["token"] = Token,
            ["labels"] = new[] { "accessibility" },
            ["severityLabels"] = true,
            ["onFixed"] = "close",
        };
        foreach (var (key, value) in overrides is null ? [] : JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(overrides))!.AsObject())
        {
            body[key] = value;
        }

        return admin.PutAsync($"/api/projects/{project}/issue-tracker", body);
    }

    [Fact]
    public async Task The_token_is_encrypted_never_answered_or_logged_and_needed_again_for_a_new_address()
    {
        await using var app = App();
        var admin = await app.AdminClientAsync();
        var project = await ProjectAsync(admin);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.Http.GetAsync($"/api/projects/{project}/issue-tracker")).StatusCode);
        var saved = await ConnectAsync(admin, project);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var dto = await saved.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal("gitHub", dto!["kind"]!.GetValue<string>());
        Assert.False(dto["tokenUnreadable"]!.GetValue<bool>());
        Assert.False(dto["supportsAttachments"]!.GetValue<bool>());

        var test = await admin.PostAsync($"/api/projects/{project}/issue-tracker/test", new { kind = "gitHub", baseUrl = github.Url, target = "acme/web" });
        Assert.Equal(new JsonObject { ["succeeded"] = true, ["name"] = "acme/web", ["error"] = null }.ToJsonString(), (await test.Content.ReadFromJsonAsync<JsonObject>())!.ToJsonString());
        Assert.Equal($"Bearer {Token}", github.Requests.Last().Header("authorization"));

        // Same address, token left out: kept. Another address: the token must be entered again.
        Assert.Equal(HttpStatusCode.OK, (await ConnectAsync(admin, project, new { token = (string?)null, labels = new[] { "a11y" } })).StatusCode);
        var moved = await ConnectAsync(admin, project, new { token = (string?)null, baseUrl = "https://github.com" });
        Assert.Equal(HttpStatusCode.BadRequest, moved.StatusCode);
        Assert.Contains("Enter the access token again", await moved.Content.ReadAsStringAsync());

        // An internal address that is not allowed is refused when saved.
        var inside = await ConnectAsync(admin, project, new { baseUrl = "https://10.1.2.3" });
        Assert.Equal(HttpStatusCode.BadRequest, inside.StatusCode);
        Assert.Contains("is on the internal network", await inside.Content.ReadAsStringAsync());

        var answers = await admin.Http.GetStringAsync($"/api/projects/{project}/issue-tracker") + await admin.Http.GetStringAsync("/api/audit-log");
        Assert.DoesNotContain(Token, answers);
        Assert.Contains("IssueTrackerChanged", answers, StringComparison.OrdinalIgnoreCase);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var stored = await db.IssueTrackers.SingleAsync();
        Assert.DoesNotContain(Token, stored.TokenCipher);
        Assert.Equal(Token, scope.ServiceProvider.GetRequiredService<SecretProtector>().TryUnprotect(stored.TokenCipher, SecretProtector.IssueTrackerToken));
        Assert.Null(scope.ServiceProvider.GetRequiredService<SecretProtector>().TryUnprotect(stored.TokenCipher, SecretProtector.WebhookSecret));
        Assert.DoesNotContain(app.Logs, line => line.Contains(Token, StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_issue_is_opened_once_even_when_asked_many_times_at_once()
    {
        await using var app = App();
        var admin = await app.AdminClientAsync();
        var project = await ProjectAsync(admin);
        Assert.Equal(HttpStatusCode.OK, (await ConnectAsync(admin, project)).StatusCode);
        var site = new Seeder(app, project);
        var scan = await site.ScanAsync("/", "/about");
        var logo = await site.FindAsync(scan, "/about", "#logo", "image-alt", "critical");
        var menu = await site.FindAsync(scan, "/", "#menu", "button-name", "serious");

        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => admin.PostAsync($"/api/issues/{logo}/tracker", new { })));
        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.Accepted);
        Assert.Equal(5, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));

        var link = await WaitForLinkAsync(admin, logo, l => l["status"]!.GetValue<string>() == "open");
        Assert.Equal("101", link["externalId"]!.GetValue<string>());
        Assert.Equal("https://git.example.org/acme/web/issues/101", link["url"]!.GetValue<string>());

        // Bulk: the opened one is skipped, the other is opened.
        var bulk = await admin.PostAsync($"/api/projects/{project}/issue-tracker/issues", new { ids = new[] { logo, menu } });
        Assert.Equal(HttpStatusCode.Accepted, bulk.StatusCode);
        Assert.Equal(new JsonObject { ["queued"] = 1, ["skipped"] = 1 }.ToJsonString(), (await bulk.Content.ReadFromJsonAsync<JsonObject>())!.ToJsonString());
        await WaitForLinkAsync(admin, menu, l => l["status"]!.GetValue<string>() == "open");
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/issues/{menu}/tracker", new { })).StatusCode);

        var created = github.Matching("POST", "/api/v3/repos/acme/web/issues");
        Assert.Equal(2, created.Count);
        var first = created.Single(r => r.Json["title"]!.GetValue<string>().Contains("image-alt", StringComparison.Ordinal)).Json;
        Assert.Equal("Help for image-alt (image-alt) on /about", first["title"]!.GetValue<string>());
        Assert.Equal(["accessibility", "a11y:critical"], first["labels"]!.AsArray().Select(l => l!.GetValue<string>()));
        Assert.Contains($"[Open the issue in Eqlio](https://eqlio.example.org/issues/{logo})", first["body"]!.GetValue<string>());
        Assert.Contains("1.1.1 Non-text Content (Level A)", first["body"]!.GetValue<string>());
        Assert.DoesNotContain("screenshot", first["body"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_fixed_issue_is_closed_by_a_scan_and_only_commented_on_when_so_set()
    {
        await using var app = App();
        var admin = await app.AdminClientAsync();
        var project = await ProjectAsync(admin);
        Assert.Equal(HttpStatusCode.OK, (await ConnectAsync(admin, project)).StatusCode);
        var site = new Seeder(app, project);
        var first = await site.ScanAsync("/", "/about");
        var logo = await site.FindAsync(first, "/about", "#logo", "image-alt", "critical");
        var menu = await site.FindAsync(first, "/", "#menu", "button-name", "serious");
        await admin.PostAsync($"/api/projects/{project}/issue-tracker/issues", new { ids = new[] { logo, menu } });
        await WaitForLinkAsync(admin, logo, l => l["status"]!.GetValue<string>() == "open");
        var menuNumber = (await WaitForLinkAsync(admin, menu, l => l["status"]!.GetValue<string>() == "open"))["externalId"]!.GetValue<string>();

        // A second scan finds the menu issue only: the logo issue is fixed and closed in the tracker.
        var second = await site.ScanAsync("/", "/about");
        await site.FindAsync(second, "/", "#menu", "button-name", "serious");
        await site.FinishAsync(second);
        var link = await WaitForLinkAsync(admin, logo, l => l["fixStatus"]!.GetValue<string>() == "done");
        Assert.True(link["externalClosed"]!.GetValue<bool>());
        var logoNumber = link["externalId"]!.GetValue<string>();
        Assert.Equal("closed", Assert.Single(github.Matching("PATCH", $"/api/v3/repos/acme/web/issues/{logoNumber}")).Json["state"]!.GetValue<string>());
        var comment = Assert.Single(github.Matching("POST", $"/api/v3/repos/acme/web/issues/{logoNumber}/comments")).Json["body"]!.GetValue<string>();
        Assert.StartsWith("Eqlio no longer finds this issue: the scan of", comment);
        Assert.EndsWith($"\nhttps://eqlio.example.org/issues/{logo}", comment);

        // Set to comment only, a person marks the menu issue fixed: a comment, the issue stays open.
        Assert.Equal(HttpStatusCode.OK, (await ConnectAsync(admin, project, new { token = (string?)null, onFixed = "comment" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{menu}", new { status = "fixed" })).StatusCode);
        link = await WaitForLinkAsync(admin, menu, l => l["fixStatus"]!.GetValue<string>() == "done");
        Assert.Empty(github.Matching("PATCH", $"/api/v3/repos/acme/web/issues/{menuNumber}"));
        Assert.Equal(
            "This issue was marked as fixed in Eqlio.\nhttps://eqlio.example.org/issues/" + menu,
            Assert.Single(github.Matching("POST", $"/api/v3/repos/acme/web/issues/{menuNumber}/comments")).Json["body"]!.GetValue<string>());

        // Closed in the tracker by people: shown after a refresh, Eqlio's status does not change.
        lock (closed)
        {
            closed.Add(menuNumber);
        }

        var refreshed = await admin.PostAsync($"/api/issues/{menu}/tracker/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.True((await refreshed.Content.ReadFromJsonAsync<JsonObject>())!["externalClosed"]!.GetValue<bool>());
    }

    [Fact]
    public async Task New_critical_issues_are_opened_on_their_own_when_so_set_and_failures_are_retried()
    {
        await using var app = App();
        var admin = await app.AdminClientAsync();
        var project = await ProjectAsync(admin);
        Assert.Equal(HttpStatusCode.OK, (await ConnectAsync(admin, project, new { autoOpenCritical = true })).StatusCode);
        var site = new Seeder(app, project);
        var first = await site.ScanAsync("/");
        await site.FindAsync(first, "/", "#small", "link-name", "minor");
        await site.FinishAsync(first);

        var second = await site.ScanAsync("/");
        await site.FindAsync(second, "/", "#small", "link-name", "minor");
        var critical = await site.FindAsync(second, "/", "#logo", "image-alt", "critical");
        var serious = await site.FindAsync(second, "/", "#menu", "button-name", "serious");
        await site.FinishAsync(second);

        var link = await WaitForLinkAsync(admin, critical, l => l["status"]!.GetValue<string>() == "open");
        Assert.True(link["automatic"]!.GetValue<bool>());
        var status = await admin.Http.GetFromJsonAsync<JsonObject>($"/api/issues/{serious}/tracker");
        Assert.Null(status!["link"]);
        Assert.Equal("gitHub", status["tracker"]!["kind"]!.GetValue<string>());
        Assert.False(status["tracker"]!["supportsAttachments"]!.GetValue<bool>());
        Assert.Single(github.Matching("POST", "/api/v3/repos/acme/web/issues"));

        // The tracker is down: the attempt is recorded and the next one scheduled; it is opened once the tracker answers.
        var handle = github.Handle;
        github.Handle = _ => new FakeTracker.Response(503, "{\"message\":\"Service unavailable\"}");
        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync($"/api/issues/{serious}/tracker", new { })).StatusCode);
        link = await WaitForLinkAsync(admin, serious, l => l["attempts"]!.GetValue<int>() == 1);
        Assert.Equal("pending", link["status"]!.GetValue<string>());
        Assert.Contains("the tracker answered 503", link["error"]!.GetValue<string>());
        Assert.NotNull(link["nextAttemptAt"]);

        github.Handle = handle;
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var id = await db.IssueTrackerLinks.Where(l => l.IssueId == serious).Select(l => l.Id).SingleAsync();
            await scope.ServiceProvider.GetRequiredService<IssueTrackerSync>().RunAsync(id, CancellationToken.None);
        }

        link = await WaitForLinkAsync(admin, serious, l => l["status"]!.GetValue<string>() == "open");
        Assert.Null(link["error"]);
        Assert.Equal(0, link["attempts"]!.GetValue<int>());
    }

    private static async Task<JsonObject> WaitForLinkAsync(TestClient client, long issueId, Func<JsonObject, bool> done)
    {
        var until = DateTime.UtcNow.AddSeconds(60);
        while (true)
        {
            var answer = await client.Http.GetAsync($"/api/issues/{issueId}/tracker");
            if (answer.StatusCode == HttpStatusCode.OK && (await answer.Content.ReadFromJsonAsync<JsonObject>())?["link"] is JsonObject link && done(link))
            {
                return link;
            }

            Assert.True(DateTime.UtcNow < until, $"The link of issue {issueId} did not get there: {await answer.Content.ReadAsStringAsync()}");
            await Task.Delay(200);
        }
    }

    /// <summary>Stores completed scans and what they found, as the worker would, and reports them finished.</summary>
    private sealed class Seeder(EqlioApp app, Guid projectId)
    {
        private readonly Dictionary<string, long> issues = [];
        private readonly Dictionary<(Guid, string), long> pages = [];
        private DateTimeOffset clock = DateTimeOffset.UtcNow.AddDays(-5);

        public async Task<Guid> ScanAsync(params string[] paths)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            clock = clock.AddDays(1);
            var scan = new Scan
            {
                Id = Guid.CreateVersion7(),
                ProjectId = projectId,
                Url = "https://example.com/",
                Mode = ScanMode.Site,
                Status = ScanStatus.Completed,
                CreatedAt = clock,
                StartedAt = clock,
                FinishedAt = clock,
            };
            db.Scans.Add(scan);
            var added = paths.Select(path => (path, page: new ScanPage
            {
                ScanId = scan.Id,
                Url = "https://example.com" + path,
                Status = ScanPageStatus.Completed,
                Viewports = ["desktop"],
            })).ToList();
            db.ScanPages.AddRange(added.Select(a => a.page));
            await db.SaveChangesAsync();
            foreach (var (path, page) in added)
            {
                pages[(scan.Id, path)] = page.Id;
            }

            return scan.Id;
        }

        public async Task<long> FindAsync(Guid scan, string path, string element, string rule, string impact)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            if (!issues.TryGetValue(element, out var issueId))
            {
                var fingerprint = IssueFingerprint.Compute(rule, element, null);
                var issue = new Issue
                {
                    ProjectId = projectId,
                    Fingerprint = fingerprint.Fingerprint,
                    Signature = fingerprint.Signature,
                    RuleId = rule,
                    FirstSeenAt = clock,
                    LastSeenAt = clock,
                    LastScanId = scan,
                };
                db.Issues.Add(issue);
                await db.SaveChangesAsync();
                issues[element] = issueId = issue.Id;
            }
            else
            {
                await db.Issues.Where(i => i.Id == issueId).ExecuteUpdateAsync(set => set
                    .SetProperty(i => i.LastScanId, scan)
                    .SetProperty(i => i.LastSeenAt, clock));
            }

            db.ScanIssues.Add(new ScanIssue
            {
                ScanId = scan,
                PageId = pages[(scan, path)],
                IssueId = issueId,
                RuleId = rule,
                Impact = impact,
                Help = "Help for " + rule,
                HelpUrl = "https://rules.example.org/" + rule,
                Viewports = ["desktop"],
                Selector = element,
                Html = $"<div id=\"{element.TrimStart('#')}\"></div>",
                Tags = ["wcag2a", "wcag111"],
            });
            await db.SaveChangesAsync();
            return issueId;
        }

        /// <summary>Applies the scan's status rules and comparison, then reports it finished as the worker does.</summary>
        public async Task FinishAsync(Guid scan)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await IssueStatusRules.FixMissingAsync(db, scan, ["image-alt", "button-name", "link-name"], CancellationToken.None);
            await ScanComparison.StoreAsync(db, scan);
            new HangfireScanAlertQueue(scope.ServiceProvider.GetRequiredService<Hangfire.IBackgroundJobClient>()).ScanFinished(scan);
        }
    }
}
