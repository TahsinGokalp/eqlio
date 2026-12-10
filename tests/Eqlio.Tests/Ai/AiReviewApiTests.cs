using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Eqlio.Core.Ai.Review;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Ai;

/// <summary>
/// AI reviews through the API. The worker's step (reading the pages in a browser) is played by the test with fixed
/// contents; the real one is covered by <c>AiReviewReadTests</c>.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class AiReviewApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 0xFF, 0xD9];

    private static readonly string[] AllKinds = ["altText", "links", "headings", "plainLanguage"];

    private readonly FakeAiProvider fake = new();
    private readonly FakeQueue.Calls calls = new();
    private readonly Dictionary<string, string> models = [];
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["Ai:RetryDelay"] = "00:00:00.010" })
        {
            TestServices = services =>
            {
                services.AddHttpClient(Eqlio.Core.Ai.AiService.HttpClientName).ConfigurePrimaryHttpMessageHandler(fake.Handler);
                services.AddSingleton(calls);
                services.AddScoped<IAiReviewQueue, FakeQueue>();
            },
        };
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task The_number_of_requests_is_known_before_anything_is_sent()
    {
        var scan = await StoreScanAsync();

        var plan = await PlanAsync(scan.ScanId, AllKinds);
        Assert.Equal(2, plan["pages"]!.GetValue<int>());
        // The home page has something for every kind; the other page has no image worth judging, so it counts no
        // request for text alternatives.
        Assert.Equal(7, plan["requests"]!.GetValue<int>());
        Assert.Equal(1, plan["byKind"]!["altText"]!.GetValue<int>());
        Assert.Equal(2, plan["byKind"]!["links"]!.GetValue<int>());
        Assert.Equal(2, plan["byKind"]!["headings"]!.GetValue<int>());
        Assert.Equal(2, plan["byKind"]!["plainLanguage"]!.GetValue<int>());
        Assert.True(plan["estimatedInputTokens"]!.GetValue<int>() > 0);

        // Limited to an audit's sample, only the sample's pages count.
        var sample = await PlanAsync(scan.ScanId, ["links"], scan.AuditId);
        Assert.Equal(1, sample["pages"]!.GetValue<int>());
        Assert.Equal(1, sample["requests"]!.GetValue<int>());

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review/plan", new { kinds = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review/plan", new { kinds = new[] { "grammar" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review/plan", new { kinds = new[] { "links" }, auditId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/scans/{Guid.NewGuid()}/ai-review/plan", new { kinds = new[] { "links" } })).StatusCode);

        // Planning sends nothing and starts nothing.
        Assert.Empty(fake.Requests);
        Assert.Empty(calls.Read);
    }

    [Fact]
    public async Task Without_a_model_or_with_a_review_switched_off_nothing_starts()
    {
        var scan = await StoreScanAsync();
        var refused = await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review", new { kinds = new[] { "links" }, lang = "en" });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("notConfigured", await CodeAsync(refused));

        // The text reviews use the review task; text alternatives need the altText task's model, which sees images.
        await UseModelAsync("review");
        Assert.Equal("notConfigured", await CodeAsync(await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review", new { kinds = new[] { "altText" } })));

        var kinds = (await OverviewAsync(scan.ScanId))["kinds"]!.AsArray();
        Assert.True(kinds.Single(k => k!["kind"]!.GetValue<string>() == "links")!["configured"]!.GetValue<bool>());
        Assert.False(kinds.Single(k => k!["kind"]!.GetValue<string>() == "altText")!["configured"]!.GetValue<bool>());

        // An administrator switches a review off for the installation.
        var off = await admin.PutAsync("/api/ai/review", new { altText = true, links = false, headings = true, plainLanguage = true });
        Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        Assert.Equal("reviewOff", await CodeAsync(await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review", new { kinds = new[] { "links" } })));
        Assert.False((await OverviewAsync(scan.ScanId))["kinds"]!.AsArray()
            .Single(k => k!["kind"]!.GetValue<string>() == "links")!["available"]!.GetValue<bool>());
        Assert.False((await (await admin.Http.GetAsync("/api/ai/review")).Content.ReadFromJsonAsync<JsonObject>())!["links"]!.GetValue<bool>());

        Assert.Empty(calls.Read);
        Assert.Empty(fake.Requests);
    }

    [Fact]
    public async Task Pages_behind_a_sign_in_are_not_sent_without_a_separate_confirmation()
    {
        await UseModelAsync("review");
        var scan = await StoreScanAsync(signIn: true);
        Assert.True((await OverviewAsync(scan.ScanId))["signInRequired"]!.GetValue<bool>());

        foreach (var body in new object[]
        {
            new { kinds = new[] { "links" }, lang = "en" },
            new { kinds = new[] { "links" }, lang = "en", confirmSignedIn = false },
        })
        {
            var refused = await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review", body);
            Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
            Assert.Equal("signInConfirmationRequired", await CodeAsync(refused));
        }

        await using (var scope = app.Services.CreateAsyncScope())
        {
            Assert.False(await scope.ServiceProvider.GetRequiredService<EqlioDbContext>().AiReviewRuns.AnyAsync());
        }

        Assert.Empty(calls.Read);
        Assert.Empty(fake.Requests);

        var confirmed = await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review", new { kinds = new[] { "links" }, lang = "en", confirmSignedIn = true });
        Assert.Equal(HttpStatusCode.Accepted, confirmed.StatusCode);
        Assert.Single(calls.Read);
    }

    [Fact]
    public async Task Findings_are_suggestions_apart_from_the_issues_until_a_person_records_one()
    {
        await UseModelAsync("review");
        await UseModelAsync("altText");
        var scan = await StoreScanAsync();
        var scoreBefore = await ScoreAsync(scan.ScanId);

        fake.Answer = request =>
        {
            var system = request.Body!["messages"]![0]!["content"]!.GetValue<string>();
            return system.Contains("links and buttons", StringComparison.Ordinal)
                ? "<finding><item>1</item><confidence>high</confidence><problem>“Read more” does not say where it goes.</problem><suggestion>Read more about opening hours</suggestion></finding>"
                  + "<finding><item>99</item><confidence>high</confidence><problem>Not an item.</problem><suggestion></suggestion></finding>"
                : system.Contains("plain", StringComparison.Ordinal) || system.Contains("easy to read", StringComparison.Ordinal)
                    ? "<finding><item>1</item><confidence>low</confidence><problem>The sentence is long.</problem><suggestion></suggestion></finding>"
                    : "<none/>";
        };

        var started = await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review", new { kinds = AllKinds, lang = "de" });
        Assert.Equal(HttpStatusCode.Accepted, started.StatusCode);
        var planned = (await started.Content.ReadFromJsonAsync<JsonObject>())!["requests"]!.GetValue<int>();
        Assert.Equal(7, planned);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review", new { kinds = AllKinds })).StatusCode);

        await ReadAndReviewAsync(scan);

        // No more requests than shown: the contact page's text was too short to send once it was read.
        Assert.True(fake.Requests.Count <= planned);
        Assert.Equal(6, fake.Requests.Count);
        var linkPrompt = fake.Requests.Select(r => r.Body!["messages"]!).First(m => m[0]!["content"]!.GetValue<string>().Contains("links and buttons", StringComparison.Ordinal));
        var linkData = linkPrompt[1]!["content"]!.GetValue<string>();
        Assert.Contains("in German", linkPrompt[0]!["content"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Contains("[1] link \"Read more\"", linkData, StringComparison.Ordinal);
        // Links without a name are the rule engine's; the model is not asked about them.
        Assert.DoesNotContain("#empty", linkData, StringComparison.Ordinal);
        Assert.Contains("Fact: items 1, 2 have the same text but go to different addresses.", linkData, StringComparison.Ordinal);
        var altPrompt = fake.Requests.Select(r => r.Body!["messages"]![1]!).Single(m => m["content"] is JsonArray);
        Assert.Equal("image_url", altPrompt["content"]![0]!["type"]!.GetValue<string>());

        var overview = await OverviewAsync(scan.ScanId);
        var run = Assert.Single(overview["runs"]!.AsArray())!;
        Assert.Equal("completed", run["status"]!.GetValue<string>());
        Assert.Equal(planned, run["requestsPlanned"]!.GetValue<int>());
        Assert.Equal(6, run["requestsSent"]!.GetValue<int>());

        var findings = overview["findings"]!.AsArray();
        // By page, then kind: the home page's link and text, then the contact page's link.
        Assert.Equal(["links:#more1:high", "plainLanguage::low", "links:#more1:high"], findings.Select(f => $"{f!["kind"]}:{f["selector"]}:{f["confidence"]}"));
        var link = findings[0]!;
        Assert.Equal("Read more", link["excerpt"]!.GetValue<string>());
        Assert.Equal("Read more about opening hours", link["suggestion"]!.GetValue<string>());
        Assert.Equal("open", link["status"]!.GetValue<string>());
        Assert.Equal("small-model", link["model"]!.GetValue<string>());

        // Suggestions are not issues and do not change the score.
        Assert.Equal(0, (await IssuesAsync(scan.ProjectId))["total"]!.GetValue<int>());
        Assert.Equal(scoreBefore, await ScoreAsync(scan.ScanId));

        var dismissed = await admin.PutAsync($"/api/ai-review/findings/{findings[1]!["id"]}/status", new { status = "dismissed" });
        Assert.Equal("dismissed", (await dismissed.Content.ReadFromJsonAsync<JsonObject>())!["status"]!.GetValue<string>());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/ai-review/findings/{findings[1]!["id"]}/status", new { status = "accepted" })).StatusCode);

        // A person records the link finding as an issue: it is then a normal manual issue that says where it came from.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/ai-review/findings/{link["id"]}/issue", new { criterion = "9.9.9" })).StatusCode);
        var recorded = await admin.PostAsync($"/api/ai-review/findings/{link["id"]}/issue", new { impact = "serious" });
        Assert.Equal(HttpStatusCode.Created, recorded.StatusCode);
        var issueId = (await recorded.Content.ReadFromJsonAsync<JsonObject>())!["issueId"]!.GetValue<long>();
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/ai-review/findings/{link["id"]}/issue", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsync($"/api/ai-review/findings/{link["id"]}/status", new { status = "dismissed" })).StatusCode);

        var issues = await IssuesAsync(scan.ProjectId);
        var item = Assert.Single(issues["items"]!.AsArray())!;
        Assert.Equal(issueId, item["id"]!.GetValue<long>());
        Assert.Equal("manual", item["source"]!.GetValue<string>());
        Assert.Equal("links", item["aiReview"]!.GetValue<string>());
        Assert.Equal("serious", item["impact"]!.GetValue<string>());
        Assert.Equal("2.4.4", item["criteria"]![0]!["number"]!.GetValue<string>());
        Assert.Equal("#more1", item["selector"]!.GetValue<string>());

        var detail = (await (await admin.Http.GetAsync($"/api/issues/{issueId}")).Content.ReadFromJsonAsync<JsonObject>())!;
        Assert.Equal("links", detail["aiReview"]!.GetValue<string>());
        Assert.Equal("accepted", (await OverviewAsync(scan.ScanId))["findings"]![0]!["status"]!.GetValue<string>());
        Assert.Equal(issueId, (await OverviewAsync(scan.ScanId))["findings"]![0]!["issueId"]!.GetValue<long>());

        // A recorded issue does not count in the scan's score either: the score comes from the rule engine's results.
        Assert.Equal(scoreBefore, await ScoreAsync(scan.ScanId));
    }

    [Fact]
    public async Task An_unusable_answer_or_a_failing_provider_fails_the_page_without_asking_again()
    {
        await UseModelAsync("review");
        var scan = await StoreScanAsync();
        fake.Answer = _ => "I would rather not.";
        await admin.PostAsync($"/api/scans/{scan.ScanId}/ai-review", new { kinds = new[] { "headings" }, lang = "en" });
        await ReadAndReviewAsync(scan);

        // One request per page with headings; an unreadable answer is not asked for again.
        Assert.Equal(2, fake.Requests.Count);
        var run = (await OverviewAsync(scan.ScanId))["runs"]![0]!;
        Assert.Equal(2, run["pagesFailed"]!.GetValue<int>());
        Assert.Empty((await OverviewAsync(scan.ScanId))["findings"]!.AsArray());
    }

    private async Task<string> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>())!["code"]!.GetValue<string>();

    private async Task<JsonObject> OverviewAsync(Guid scanId) =>
        (await (await admin.Http.GetAsync($"/api/scans/{scanId}/ai-review")).Content.ReadFromJsonAsync<JsonObject>())!;

    private async Task<JsonObject> PlanAsync(Guid scanId, string[] kinds, Guid? auditId = null)
    {
        var response = await admin.PostAsync($"/api/scans/{scanId}/ai-review/plan", new { kinds, auditId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>())!;
    }

    private async Task<JsonObject> IssuesAsync(Guid projectId) =>
        (await (await admin.Http.GetAsync($"/api/projects/{projectId}/issues")).Content.ReadFromJsonAsync<JsonObject>())!;

    private async Task<string> ScoreAsync(Guid scanId) =>
        (await (await admin.Http.GetAsync($"/api/scans/{scanId}")).Content.ReadFromJsonAsync<JsonObject>())!["score"]?.ToJsonString() ?? "null";

    /// <summary>Plays the worker for every queued run with fixed contents, then runs the API's job that asks the model.</summary>
    private async Task ReadAndReviewAsync(StoredScan scan)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var evidence = scope.ServiceProvider.GetRequiredService<EvidenceStore>();
        var runs = calls.Read.ToArray();
        calls.Read.Clear();
        foreach (var runId in runs)
        {
            var pages = await db.AiReviewPages.Where(p => p.RunId == runId).ToListAsync();
            foreach (var page in pages)
            {
                var home = page.PageId == scan.HomeId;
                var path = home ? await evidence.WriteAsync(EvidenceStore.AiReviewPathFor(scan.ScanId, runId, page.PageId, 1), Jpeg, CancellationToken.None) : null;
                page.Content = new AiReviewContent
                {
                    Title = home ? "Home" : "Contact",
                    Language = "en",
                    Images = home ? [new AiReviewImage("#photo", "Logo", path, null, null, null, "Opening hours", "We are open every day.")] : [],
                    Controls =
                    [
                        new AiReviewControl("#more1", "link", "Read more", "https://example.com/hours", "Opening hours change in winter."),
                        new AiReviewControl("#more2", "link", "read  more", "https://example.com/prices", "Prices went up."),
                        new AiReviewControl("#empty", "link", " ", "https://example.com/x", null),
                    ],
                    Headings = [new AiReviewHeading("#h1", 1, "Welcome", "Opening hours change in winter.")],
                    Text = home
                        ? ["Pursuant to the aforementioned stipulations, visitors who have not previously registered are required to present identification upon arrival at the reception desk."]
                        : ["Call us."],
                };
                page.Status = AiReviewPageStatus.Read;
            }

            var run = await db.AiReviewRuns.FirstAsync(r => r.Id == runId);
            run.Status = AiReviewRunStatus.Reviewing;
            await db.SaveChangesAsync();
            await scope.ServiceProvider.GetRequiredService<IAiReviewer>().ReviewAsync(runId, CancellationToken.None);
        }
    }

    private async Task UseModelAsync(string task)
    {
        var created = await admin.PostAsync("/api/ai/providers", new { name = $"Local {Guid.NewGuid():N}", kind = "openAiCompatible", baseUrl = "http://local.test/v1" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<string>();
        models[task] = id;
        var body = new JsonObject();
        foreach (var (name, provider) in models)
        {
            body[name] = new JsonObject { ["providerId"] = provider, ["model"] = "small-model" };
        }

        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync("/api/ai/tasks", body)).StatusCode);
    }

    private sealed record StoredScan(Guid ProjectId, Guid ScanId, long HomeId, long ContactId, Guid AuditId);

    private async Task<StoredScan> StoreScanAsync(bool signIn = false)
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        var scanId = (await queued.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        if (signIn)
        {
            var project = await db.Projects.FirstAsync(p => p.Id == projectId);
            project.Authentication = new SiteAuthentication
            {
                Cipher = "not read here",
                Origin = "https://example.com",
                HeaderNames = ["Authorization"],
                UpdatedAt = DateTimeOffset.UtcNow,
            };
        }

        var home = new ScanPage { ScanId = scanId, Url = "https://example.com/", Title = "Home", Sequence = 1, Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        var contact = new ScanPage { ScanId = scanId, Url = "https://example.com/contact", Title = "Contact", Sequence = 2, Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        var failed = new ScanPage { ScanId = scanId, Url = "https://example.com/broken", Sequence = 3, Status = ScanPageStatus.Failed, Viewports = ["desktop"] };
        db.ScanPages.AddRange(home, contact, failed);
        var audit = new Audit
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Name = "Sample audit",
            WcagVersion = "2.2",
            WcagLevel = "AA",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            SamplePages = [new AuditSamplePage { Url = "https://example.com/contact", Position = 0 }],
        };
        db.Audits.Add(audit);
        await db.SaveChangesAsync();
        db.ScanPageInventories.AddRange(
            new ScanPageInventory
            {
                PageId = home.Id,
                Data = new PageInventory
                {
                    Language = "en",
                    Images =
                    [
                        new InventoryImage("#photo", "img", "https://example.com/team.jpg", "Logo", "Logo", false, false, null),
                        new InventoryImage("#missing", "img", "https://example.com/x.jpg", null, null, false, false, null),
                    ],
                    Headings = [new InventoryHeading("#h1", 1, "Welcome")],
                },
            },
            new ScanPageInventory
            {
                PageId = contact.Id,
                Data = new PageInventory
                {
                    Language = "en-GB",
                    // An image without an alternative is the rule engine's and the alternative-text suggestions'.
                    Images = [new InventoryImage("#missing", "img", "https://example.com/x.jpg", null, null, false, false, null)],
                    Headings = [new InventoryHeading("#h1", 1, "Contact")],
                },
            });
        await db.SaveChangesAsync();
        return new StoredScan(projectId, scanId, home.Id, contact.Id, audit.Id);
    }

    /// <summary>Records the runs the API queues for the worker; the worker's step itself is played by the test.</summary>
    public sealed class FakeQueue(FakeQueue.Calls calls) : IAiReviewQueue
    {
        public sealed class Calls
        {
            public List<Guid> Read { get; } = [];
        }

        public void Read(Guid runId) => calls.Read.Add(runId);

        public void Review(Guid runId)
        {
        }
    }
}
