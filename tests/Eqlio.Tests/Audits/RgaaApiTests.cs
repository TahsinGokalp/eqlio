using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Eqlio.Core.Audits.France;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Audits;

/// <summary>
/// Audits under the RGAA through the API: its criteria and their results, its rates in the table, issues with their RGAA
/// criteria and filter, the French-only report and the French statement.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class RgaaApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task An_audit_under_the_RGAA_lists_its_criteria_and_rates_its_results()
    {
        var project = await ProjectAsync();
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "RGAA", standard = "rgaa" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var audit = (await created.Content.ReadFromJsonAsync<AuditDetail>())!;
        Assert.Equal(("rgaa", "4.1.2", "2.1", "AA"), (audit.Standard, audit.ChecklistVersion, audit.WcagVersion, audit.WcagLevel));
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "Bad", standard = "rgaa", wcagVersion = "2.2" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "Bad", standard = "rgaa", checklistVersion = "4.1" })).StatusCode);

        var url = $"/api/projects/{project}/audits/{audit.Id}";
        await ScanWithFailureAsync(project, "image-alt", ["wcag2a", "wcag111", "RGAAv4", "RGAA-1.1.1"]);
        var checklist = (await admin.Http.GetFromJsonAsync<Checklist>($"{url}/checklist?lang=en"))!;
        Assert.Equal(("rgaa", "4.1.2", 106), (checklist.Standard, checklist.StandardVersion, checklist.Total));
        var first = checklist.Criteria[0];
        Assert.Equal(("RGAA-1.1", "1.1", ""), (first.Number, first.Step, first.Level));
        Assert.StartsWith("Chaque image porteuse", first.Name, StringComparison.Ordinal);
        // The scan's finding counts for the criterion whose test its rule names, not for every criterion of 1.1.1.
        Assert.Equal(1, first.Automated.Violations);
        Assert.Equal(0, checklist.Criteria.Single(c => c.Number == "RGAA-1.2").Automated.Violations);

        // Every criterion gets a result: 1.1 fails, 3.2 passes, the rest do not apply.
        foreach (var criterion in Rgaa.Criteria)
        {
            var outcome = criterion.Number switch { "1.1" => "fail", "3.2" => "pass", _ => "notApplicable" };
            Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"{url}/criteria/{criterion.Key}/result", new { outcome })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"{url}/criteria/1.1.1")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync($"{url}/criteria/RGAA-1.1/issues", new { title = "Logo sans alternative" })).StatusCode);
        var detail = (await admin.Http.GetFromJsonAsync<CriterionDetail>($"{url}/criteria/RGAA-1.1"))!;
        Assert.Equal("RGAA-1.1", Assert.Single(detail.Issues).Criterion);

        var table = (await admin.Http.GetFromJsonAsync<Table>($"{url}/table"))!;
        Assert.Equal("rgaa", table.Standard);
        Assert.NotNull(table.Rgaa);
        Assert.True(table.Rgaa.Complete);
        Assert.Equal(50m, table.Rgaa.Percentage);
        Assert.Equal(50m, table.Rgaa.Average);
        var row = table.Criteria.Single(r => r.Number == "RGAA-1.1");
        Assert.Equal(["1.1.1"], row.Wcag);
        Assert.Equal("1.1", row.Step);

        var csv = await admin.Http.GetAsync($"{url}/table/export?format=csv");
        var lines = Encoding.UTF8.GetString((await csv.Content.ReadAsByteArrayAsync())[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.EndsWith(",bitv_step,rgaa_criterion,rgaa_wcag", lines[0], StringComparison.Ordinal);
        Assert.EndsWith(",,,9.1,1.3.1 2.4.1 2.4.6 4.1.2", lines.Single(l => l.StartsWith("RGAA-9.1,", StringComparison.Ordinal)), StringComparison.Ordinal);

        // The report of an RGAA audit is in French only.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{url}/reports", new { lang = "de" })).StatusCode);
        var report = await admin.PostAsync($"{url}/reports", new { });
        Assert.Equal(HttpStatusCode.Accepted, report.StatusCode);
        Assert.Equal("fr", (await report.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("language").GetString());
        var list = (await admin.Http.GetFromJsonAsync<JsonElement>($"{url}/reports"))!;
        Assert.Equal("fr", list.GetProperty("defaultLanguage").GetString());
    }

    [Fact]
    public async Task Issues_show_their_RGAA_criteria_and_can_be_filtered_by_them()
    {
        var project = await ProjectAsync();
        await ScanWithFailureAsync(project, "image-alt", ["wcag2a", "wcag111", "RGAAv4", "RGAA-1.1.1"]);
        await ScanWithFailureAsync(project, "color-contrast", ["wcag2aa", "wcag143", "RGAAv4", "RGAA-3.2.1"]);
        await ScanWithFailureAsync(project, "region", ["best-practice"]);
        var audit = (await (await admin.PostAsync($"/api/projects/{project}/audits", new { name = "RGAA", standard = "rgaa" }))
            .Content.ReadFromJsonAsync<AuditDetail>())!;
        Assert.Equal(HttpStatusCode.OK,
            (await admin.PutAsync($"/api/projects/{project}/audits/{audit.Id}/criteria/RGAA-12.1/result", new { outcome = "fail" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created,
            (await admin.PostAsync($"/api/projects/{project}/audits/{audit.Id}/criteria/RGAA-12.1/issues", new { title = "Un seul système de navigation" })).StatusCode);

        var all = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues"))!;
        Assert.Equal(4, all.Total);
        Assert.Equal(["1.1"], all.Items.Single(i => i.RuleId == "image-alt").Rgaa);
        Assert.Equal(["3.2"], all.Items.Single(i => i.RuleId == "color-contrast").Rgaa);
        Assert.Empty(all.Items.Single(i => i.RuleId == "region").Rgaa!);
        var manual = all.Items.Single(i => i.Source == "manual");
        Assert.Equal(["12.1"], manual.Rgaa);
        Assert.Equal("RGAA-12.1", Assert.Single(manual.Criteria).Number);

        var images = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?rgaa=1.1"))!;
        Assert.Equal("image-alt", Assert.Single(images.Items).RuleId);
        var two = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?rgaa=3.2,12.1"))!;
        Assert.Equal(2, two.Total);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/projects/{project}/issues?rgaa=14.1")).StatusCode);

        var one = (await admin.Http.GetFromJsonAsync<JsonElement>($"/api/issues/{images.Items[0].Id}"))!;
        Assert.Equal("1.1", one.GetProperty("rgaa")[0].GetString());
    }

    [Fact]
    public async Task The_French_statement_is_drafted_only_from_an_RGAA_audit_with_its_rates()
    {
        var project = await ProjectAsync();
        var wcag = (await (await admin.PostAsync($"/api/projects/{project}/audits", new { name = "WCAG" })).Content.ReadFromJsonAsync<AuditDetail>())!;
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/projects/{project}/audits/{wcag.Id}/lock", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsync($"/api/projects/{project}/audits/{wcag.Id}/statements", new { template = "france" })).StatusCode);

        var audit = (await (await admin.PostAsync($"/api/projects/{project}/audits", new { name = "RGAA", standard = "rgaa" }))
            .Content.ReadFromJsonAsync<AuditDetail>())!;
        var url = $"/api/projects/{project}/audits/{audit.Id}";
        foreach (var criterion in Rgaa.Criteria)
        {
            var outcome = criterion.Topic == 1 ? "fail" : criterion.Topic <= 3 ? "pass" : "notApplicable";
            Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"{url}/criteria/{criterion.Key}/result", new { outcome, note = criterion.Number == "1.1" ? "Logo." : null })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{url}/lock", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{url}/statements", new { template = "eu" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"{url}/statements", new { template = "france", language = "en" })).StatusCode);

        var created = await admin.PostAsync($"{url}/statements", new { template = "france" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var statement = (await created.Content.ReadFromJsonAsync<JsonElement>())!;
        Assert.Equal("fr", statement.GetProperty("language").GetString());
        // 9 criteria of images fail, the 5 of frames and colours pass: 5 of 14 is under 50 %.
        Assert.Equal("notCompliant", statement.GetProperty("suggested").GetString());
        var content = statement.GetProperty("content");
        Assert.Equal("notCompliant", content.GetProperty("status").GetString());
        Assert.Equal("l'article 47 de la loi n° 2005-102 du 11 février 2005", content.GetProperty("legislation").GetString());
        Assert.Equal("le référentiel général d'amélioration de l'accessibilité (RGAA), version 4.1.2", content.GetProperty("standard").GetString());
        var items = content.GetProperty("nonCompliances");
        Assert.Equal(9, items.GetArrayLength());
        Assert.Equal("RGAA-1.1", items[0].GetProperty("criterion").GetString());
        Assert.StartsWith("Critère 1.1 : Chaque image porteuse", items[0].GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.EndsWith(" Logo.", items[0].GetProperty("text").GetString(), StringComparison.Ordinal);
        Assert.Contains("Eqlio", content.GetProperty("tools").GetString(), StringComparison.Ordinal);
        var rates = statement.GetProperty("audit").GetProperty("rgaa");
        Assert.Equal(5m * 100 / 14, rates.GetProperty("percentage").GetDecimal());
        var missing = statement.GetProperty("missing").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Contains("multiYearPlanUrl", missing);
        Assert.Contains("technologies", missing);
        Assert.Contains("testEnvironment", missing);
        Assert.Contains("organisation", missing);
        Assert.DoesNotContain("enforcementBody", missing);

        var id = statement.GetProperty("id").GetGuid();
        var update = await admin.PutAsync($"{url}/statements/{id}", new
        {
            content = new
            {
                siteName = "Exemple",
                organisation = "Mairie d'Exemple",
                scope = "https://example.com/",
                legislation = "l'article 47 de la loi n° 2005-102 du 11 février 2005",
                standard = "le référentiel général d'amélioration de l'accessibilité (RGAA), version 4.1.2",
                status = "notCompliant",
                nonCompliances = new[] { new { criterion = "RGAA-1.1", text = "Le logo n'a pas d'alternative." } },
                preparedOn = "2026-12-09",
                feedbackUrl = "https://example.com/contact",
                multiYearPlanUrl = "not an address",
                technologies = "HTML5, CSS",
                testEnvironment = "NVDA et Firefox",
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        Assert.True((await update.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("multiYearPlanUrl", out _));

        // Full compliance needs an explicit confirmation while criteria fail.
        var full = await admin.PutAsync($"{url}/statements/{id}", new
        {
            content = new
            {
                siteName = "Exemple",
                organisation = "Mairie d'Exemple",
                scope = "https://example.com/",
                legislation = "l'article 47 de la loi n° 2005-102 du 11 février 2005",
                standard = "le référentiel général d'amélioration de l'accessibilité (RGAA), version 4.1.2",
                status = "full",
                preparedOn = "2026-12-09",
                feedbackUrl = "https://example.com/contact",
                multiYearPlanUrl = "https://example.com/schema",
                technologies = "HTML5, CSS",
                testEnvironment = "NVDA et Firefox",
            },
        });
        Assert.Equal(HttpStatusCode.Conflict, full.StatusCode);
    }

    private async Task<Guid> ProjectAsync() =>
        (await (await admin.PostAsync("/api/projects",
            new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" })).Content.ReadFromJsonAsync<IdOnly>())!.Id;

    private async Task ScanWithFailureAsync(Guid project, string rule, string[] tags)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project,
            Url = "https://example.com/",
            Mode = ScanMode.Site,
            Status = ScanStatus.Completed,
            CreatedAt = now,
            StartedAt = now,
            FinishedAt = now,
        };
        db.Scans.Add(scan);
        var page = new ScanPage { ScanId = scan.Id, Url = "https://example.com/", Title = "Home", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        var issue = new Issue
        {
            ProjectId = project,
            Fingerprint = Guid.NewGuid().ToString("N"),
            Signature = $"{rule} img",
            RuleId = rule,
            FirstSeenAt = now,
            LastSeenAt = now,
            LastScanId = scan.Id,
        };
        db.Issues.Add(issue);
        await db.SaveChangesAsync();
        db.ScanIssues.Add(new ScanIssue
        {
            ScanId = scan.Id,
            PageId = page.Id,
            IssueId = issue.Id,
            RuleId = rule,
            Impact = "serious",
            Help = rule,
            Tags = tags,
            Viewports = ["desktop"],
            Selector = "img",
        });
        await db.SaveChangesAsync();
    }

    private sealed record IdOnly(Guid Id);

    private sealed record AuditDetail(Guid Id, string Standard, string? ChecklistVersion, string WcagVersion, string WcagLevel);

    private sealed record Count(int Violations, int NeedsReview);

    private sealed record Item(string Number, string Name, string Level, string? Step, string Outcome, Count Automated);

    private sealed record Checklist(int Total, string Standard, string? StandardVersion, List<Item> Criteria);

    private sealed record ManualIssue(long Id, string Criterion);

    private sealed record CriterionDetail(string Number, List<ManualIssue> Issues);

    private sealed record Row(string Number, string? Step, List<string>? Wcag, string Status);

    private sealed record Rates(bool Complete, decimal? Percentage, decimal? Average);

    private sealed record Table(string Standard, List<Row> Criteria, Rates? Rgaa);

    private sealed record Criterion(string Number, string Name);

    private sealed record ListItem(long Id, string RuleId, string Source, List<Criterion> Criteria, List<string>? Rgaa);

    private sealed record IssueList(List<ListItem> Items, int Total);
}
