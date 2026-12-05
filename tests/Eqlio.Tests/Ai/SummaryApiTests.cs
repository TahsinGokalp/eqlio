using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Ai;

/// <summary>Scan summaries through the API, with a fake provider: what is sent, the number check and the report option.</summary>
[Collection(PostgresCollection.Name)]
public sealed class SummaryApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Markup = "<img src=\"/private/ACCOUNT-MARKUP.png\" class=\"secret-logo\">";

    private readonly FakeAiProvider fake = new();
    private EqlioApp app = null!;
    private TestClient admin = null!;
    private string projectName = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["Ai:RetryDelay"] = "00:00:00.010" })
        {
            TestServices = services =>
                services.AddHttpClient(Eqlio.Core.Ai.AiService.HttpClientName).ConfigurePrimaryHttpMessageHandler(fake.Handler),
        };
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    /// <summary>An answer that uses only numbers the facts hold: 2 pages checked, 1 new, 1 fixed, criterion 1.4.3.</summary>
    private const string Good = """
        Most important issues
        Text contrast (1.4.3) is too low on 2 pages, and an image has no text alternative.
        Who is affected most
        People with low vision and people who use a screen reader.
        Three fixes that gain the most
        Fix the contrast first.
        Change since the last scan
        1 issue is new and 1 was fixed.
        """;

    [Fact]
    public async Task Without_a_model_nothing_is_sent()
    {
        var scanId = await StoreScansAsync();
        var state = await StateAsync(scanId, "en");
        Assert.False(state["enabled"]!.GetValue<bool>());
        Assert.Null(state["summary"]);

        var refused = await admin.PostAsync($"/api/scans/{scanId}/summary", new { lang = "en" });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("notConfigured", (await refused.Content.ReadFromJsonAsync<JsonObject>())!["code"]!.GetValue<string>());
        Assert.Empty(fake.Requests);

        await UseModelAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/scans/{scanId}/summary", new { lang = "es" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/scans/{Guid.NewGuid()}/summary", new { lang = "en" })).StatusCode);
        Assert.Empty(fake.Requests);
    }

    [Fact]
    public async Task The_request_holds_counts_and_names_but_no_page_content()
    {
        await UseModelAsync();
        var scanId = await StoreScansAsync();
        fake.Answer = _ => Good;

        var response = await admin.PostAsync($"/api/scans/{scanId}/summary", new { lang = "en" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sent = Assert.Single(fake.Requests).Body!.ToJsonString();
        Assert.Contains("pagesChecked", sent);
        Assert.Contains("1.4.3", sent);
        Assert.DoesNotContain("ACCOUNT-MARKUP", sent);
        Assert.DoesNotContain("secret-logo", sent);
        Assert.DoesNotContain("<img", sent);
        Assert.DoesNotContain("\\u003Cimg", sent, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("#banner", sent);
        Assert.DoesNotContain("Private account", sent);
        Assert.DoesNotContain("example.com", sent);
        Assert.DoesNotContain(projectName, sent);
    }

    [Fact]
    public async Task An_answer_with_a_number_not_in_the_data_is_not_shown_and_asked_for_again()
    {
        await UseModelAsync();
        var scanId = await StoreScansAsync();
        var answers = new Queue<string>(["The scan found 57 problems on 2 pages.", Good]);
        fake.Answer = _ => answers.Dequeue();

        var response = await admin.PostAsync($"/api/scans/{scanId}/summary", new { lang = "en" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = (await response.Content.ReadFromJsonAsync<JsonObject>())!;
        Assert.Equal(Good.Trim(), summary["text"]!.GetValue<string>());
        Assert.Equal(2, summary["attempts"]!.GetValue<int>());

        // The second request carries the rejected answer and names the number.
        var retry = fake.Requests.Last().Body!["messages"]!.AsArray();
        Assert.Equal("assistant", retry[^2]!["role"]!.GetValue<string>());
        Assert.Contains("57", retry[^1]!["content"]!.GetValue<string>());

        var stored = await StateAsync(scanId, "en");
        Assert.Equal(Good.Trim(), stored["summary"]!["text"]!.GetValue<string>());
        Assert.Equal(["en"], stored["languages"]!.AsArray().Select(l => l!.GetValue<string>()));
    }

    [Fact]
    public async Task When_every_answer_fails_the_checks_nothing_is_stored()
    {
        await UseModelAsync();
        var scanId = await StoreScansAsync();
        fake.Answer = _ => "The site is now 75% compliant.";

        var response = await admin.PostAsync($"/api/scans/{scanId}/summary", new { lang = "de" });
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("unverified", (await response.Content.ReadFromJsonAsync<JsonObject>())!["code"]!.GetValue<string>());
        Assert.Equal(3, fake.Requests.Count);
        Assert.Null((await StateAsync(scanId, "de"))["summary"]);

        // A provider that fails is told apart.
        fake.Failures.Enqueue(HttpStatusCode.BadRequest);
        var failed = await admin.PostAsync($"/api/scans/{scanId}/summary", new { lang = "de" });
        Assert.Equal("failed", (await failed.Content.ReadFromJsonAsync<JsonObject>())!["code"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_report_can_start_with_the_summary_in_its_language()
    {
        await UseModelAsync();
        var scanId = await StoreScansAsync();

        var early = await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "tr", includeSummary = true });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("noSummary", (await early.Content.ReadFromJsonAsync<JsonObject>())!["code"]!.GetValue<string>());

        fake.Answer = _ => "En önemli sorunlar\nKontrast 2 sayfada düşük (1.4.3).";
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/scans/{scanId}/summary", new { lang = "tr" })).StatusCode);

        var queued = await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "tr", includeSummary = true });
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        var report = (await queued.Content.ReadFromJsonAsync<JsonObject>())!;
        Assert.True(report["includeSummary"]!.GetValue<bool>());

        // A report without it is a different report.
        var plain = (await (await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "tr" })).Content.ReadFromJsonAsync<JsonObject>())!;
        Assert.NotEqual(report["id"]!.GetValue<Guid>(), plain["id"]!.GetValue<Guid>());
        Assert.False(plain["includeSummary"]!.GetValue<bool>());

        // Deleting the scan deletes its summaries.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/scans/{scanId}")).StatusCode);
        await using var scope = app.Services.CreateAsyncScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<EqlioDbContext>().ScanSummaries.AnyAsync(s => s.ScanId == scanId));
    }

    private async Task<JsonObject> StateAsync(Guid scanId, string lang)
    {
        var response = await admin.Http.GetAsync($"/api/scans/{scanId}/summary?lang={lang}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonObject>())!;
    }

    private async Task UseModelAsync()
    {
        var created = await admin.PostAsync("/api/ai/providers", new { name = $"Local {Guid.NewGuid():N}", kind = "openAiCompatible", baseUrl = "http://local.test/v1" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<string>();
        var body = new JsonObject { ["summary"] = new JsonObject { ["providerId"] = id, ["model"] = "small-model" } };
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync("/api/ai/tasks", body)).StatusCode);
    }

    /// <summary>
    /// Two completed scans of two pages. The first finds a missing alternative and an unnamed button; the second
    /// still finds the alternative, no longer the button, and a new contrast failure on both pages.
    /// </summary>
    private async Task<Guid> StoreScansAsync()
    {
        projectName = $"Acme Private {Guid.NewGuid():N}";
        var created = await admin.PostAsync("/api/projects", new { name = projectName, baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<Guid>();

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var issues = new Dictionary<string, Issue>();
        var clock = DateTimeOffset.UtcNow.AddHours(-2);

        async Task<Guid> ScanAsync(params (string Path, string Element, string Rule, string Impact, string Tag)[] findings)
        {
            clock = clock.AddMinutes(10);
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
            var pages = new[] { "/", "/account" }.ToDictionary(path => path, path => new ScanPage
            {
                ScanId = scan.Id,
                Url = "https://example.com" + path,
                Title = "Private account",
                Status = ScanPageStatus.Completed,
                Viewports = ["desktop"],
            });
            db.ScanPages.AddRange(pages.Values);
            await db.SaveChangesAsync();

            foreach (var (path, element, rule, impact, tag) in findings)
            {
                if (!issues.TryGetValue(element, out var issue))
                {
                    var fingerprint = IssueFingerprint.Compute(rule, element, null);
                    issue = new Issue
                    {
                        ProjectId = projectId,
                        Fingerprint = fingerprint.Fingerprint,
                        Signature = fingerprint.Signature,
                        RuleId = rule,
                        FirstSeenAt = clock,
                        LastSeenAt = clock,
                        LastScanId = scan.Id,
                    };
                    db.Issues.Add(issue);
                    await db.SaveChangesAsync();
                    issues[element] = issue;
                }

                db.ScanIssues.Add(new ScanIssue
                {
                    ScanId = scan.Id,
                    PageId = pages[path].Id,
                    IssueId = issue.Id,
                    RuleId = rule,
                    Impact = impact,
                    Help = "Help for " + rule,
                    Tags = ["wcag2a", tag],
                    Viewports = ["desktop"],
                    Selector = element,
                    Html = Markup,
                });
            }

            await db.SaveChangesAsync();
            await ScanComparison.StoreAsync(db, scan.Id);
            return scan.Id;
        }

        await ScanAsync(
            ("/", "#secret-logo", "image-alt", "critical", "wcag111"),
            ("/account", "#menu", "button-name", "critical", "wcag412"));
        return await ScanAsync(
            ("/", "#secret-logo", "image-alt", "critical", "wcag111"),
            ("/", "#banner", "color-contrast", "serious", "wcag143"),
            ("/account", "#banner", "color-contrast", "serious", "wcag143"));
    }
}
