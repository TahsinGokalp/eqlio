using System.Net;
using System.Net.Http.Json;
using System.Text;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Audits;

/// <summary>Audits under BITV 2.0 through the API: the test steps, their results, issues and the table.</summary>
[Collection(PostgresCollection.Name)]
public sealed class BitvApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task An_audit_under_BITV_takes_an_EN_301_549_version_and_lists_its_test_steps()
    {
        var project = await ProjectAsync();
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "BITV", standard = "bitv" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var audit = (await created.Content.ReadFromJsonAsync<AuditDetail>())!;
        Assert.Equal("bitv", audit.Standard);
        Assert.Equal("3.2.1", audit.ChecklistVersion);
        Assert.Equal("2.1", audit.WcagVersion);
        Assert.Equal("AA", audit.WcagLevel);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "Bad", standard = "bitv", checklistVersion = "2.1.2" })).StatusCode);
        var newer = (await (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "BITV 4", standard = "bitv", checklistVersion = "4.1.1" })).Content.ReadFromJsonAsync<AuditDetail>())!;
        Assert.Equal("2.2", newer.WcagVersion);

        var checklist = (await admin.Http.GetFromJsonAsync<Checklist>($"/api/projects/{project}/audits/{audit.Id}/checklist?lang=de"))!;
        Assert.Equal("bitv", checklist.Standard);
        Assert.Equal("3.2.1", checklist.StandardVersion);
        Assert.All(checklist.Criteria, c => Assert.NotNull(c.Step));
        var steps = checklist.Criteria.Select(c => c.Step!).ToList();
        Assert.Equal("5.2", steps[0]);
        Assert.Equal("9.1.1.1a", steps.First(s => s.StartsWith("9.", StringComparison.Ordinal)));
        Assert.Equal(["BITV-4.1", "BITV-4.2", "BITV-7.1", "BITV-7.2"], steps.TakeLast(4));
        Assert.DoesNotContain(checklist.Criteria, c => c.Number == "1.1.1");
        var part = checklist.Criteria.Single(c => c.Number == "9.1.1.1a");
        Assert.Equal("9.1.1.1", part.Clause);
        Assert.Equal("A", part.Level);
        Assert.Equal("Grafische Bedienelemente haben eine Textalternative", part.Name);
        var contrast = checklist.Criteria.Single(c => c.Number == "1.4.3");
        Assert.Equal("9.1.4.3", contrast.Step);
        Assert.Equal("Kontrast (Minimum)", contrast.Name);
        var sign = checklist.Criteria.Single(c => c.Number == "BITV-4.1");
        Assert.Null(sign.Clause);
        Assert.Equal(string.Empty, sign.Level);

        // The scan's failures of a criterion show on each of its parts.
        await ScanWithFailuresAsync(project, ("image-alt", "wcag111"));
        checklist = (await admin.Http.GetFromJsonAsync<Checklist>($"/api/projects/{project}/audits/{audit.Id}/checklist"))!;
        Assert.All(checklist.Criteria.Where(c => c.Clause == "9.1.1.1"), c => Assert.Equal(1, c.Automated.Violations));
    }

    [Fact]
    public async Task Test_steps_and_the_checks_of_BITV_take_results_issues_and_show_in_the_table()
    {
        var project = await ProjectAsync();
        var audit = (await (await admin.PostAsync($"/api/projects/{project}/audits", new { name = "BITV", standard = "bitv" }))
            .Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var url = $"/api/projects/{project}/audits/{audit}";

        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"{url}/criteria/9.1.1.1c/result", new { outcome = "fail", note = "Decorative icons announced" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"{url}/criteria/BITV-4.2/result", new { outcome = "fail", note = "No Easy Language" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"{url}/criteria/BITV-7.1/result", new { outcome = "pass" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"{url}/criteria/1.1.1")).StatusCode);

        var detail = (await admin.Http.GetFromJsonAsync<CriterionDetail>($"{url}/criteria/9.1.1.1c?lang=en"))!;
        Assert.Equal("fail", detail.Outcome);
        Assert.Equal("9.1.1.1c", detail.Step);
        Assert.Equal("9.1.1.1", detail.Clause);
        Assert.Equal("Decorative images are hidden from assistive technology", detail.Name);
        Assert.Equal(WcagCatalog.Find("1.1.1")!.UnderstandingUrl, detail.UnderstandingUrl);

        // An issue recorded from a part carries the whole criterion; one from a check of BITV 2.0 carries the check.
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync($"{url}/criteria/9.1.1.1c/issues", new { title = "Icon has alt text" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync($"{url}/criteria/BITV-4.2/issues", new { title = "No Easy Language explanation" })).StatusCode);
        detail = (await admin.Http.GetFromJsonAsync<CriterionDetail>($"{url}/criteria/9.1.1.1c"))!;
        Assert.Equal("1.1.1", Assert.Single(detail.Issues).Criterion);
        var issues = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?lang=de"))!;
        Assert.Equal(2, issues.Total);
        Assert.Contains(issues.Criteria, c => c.Number == "1.1.1" && c.En301549 == "9.1.1.1");
        Assert.Contains(issues.Criteria, c => c is { Number: "BITV-4.2", Name: "Erläuterungen in Leichter Sprache auf der Startseite", Level: "" });

        var table = (await admin.Http.GetFromJsonAsync<Table>($"{url}/table"))!;
        Assert.Equal("bitv", table.Standard);
        Assert.Equal(2, table.Summary.Failed);
        Assert.Equal("passed", table.Criteria.Single(r => r.Number == "BITV-7.1").Status);
        Assert.Equal("9.1.1.1c", table.Criteria.Single(r => r.Number == "9.1.1.1c").Step);

        var csv = await admin.Http.GetAsync($"{url}/table/export?format=csv");
        var lines = Encoding.UTF8.GetString((await csv.Content.ReadAsByteArrayAsync())[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.EndsWith(",en301549_clause,bitv_step,rgaa_criterion,rgaa_wcag", lines[0], StringComparison.Ordinal);
        Assert.EndsWith(",9.1.4.3,9.1.4.3,,", lines.Single(l => l.StartsWith("1.4.3,", StringComparison.Ordinal)), StringComparison.Ordinal);
        Assert.EndsWith(",,BITV-4.1,,", lines.Single(l => l.StartsWith("BITV-4.1,", StringComparison.Ordinal)), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync($"{url}/reports", new { lang = "de" })).StatusCode);
    }

    private async Task<Guid> ProjectAsync() =>
        (await (await admin.PostAsync("/api/projects",
            new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" })).Content.ReadFromJsonAsync<IdOnly>())!.Id;

    private async Task ScanWithFailuresAsync(Guid project, params (string Rule, string Tag)[] failures)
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
        await db.SaveChangesAsync();
        foreach (var (rule, tag) in failures)
        {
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
                Tags = [tag],
                Viewports = ["desktop"],
                Selector = "img",
            });
        }

        await db.SaveChangesAsync();
    }

    private sealed record IdOnly(Guid Id);

    private sealed record AuditDetail(Guid Id, string Standard, string? ChecklistVersion, string WcagVersion, string WcagLevel);

    private sealed record Count(int Violations, int NeedsReview);

    private sealed record Item(string Number, string Name, string Level, string? Clause, string? Step, string Outcome, Count Automated);

    private sealed record Checklist(int Total, string Standard, string? StandardVersion, List<Item> Criteria);

    private sealed record ManualIssue(long Id, string Criterion);

    private sealed record CriterionDetail(string Number, string Name, string Outcome, string? Clause, string? Step, string? UnderstandingUrl, List<ManualIssue> Issues);

    private sealed record Summary(int Total, int Failed);

    private sealed record Row(string Number, string? Clause, string? Step, string Automated, string Status);

    private sealed record Table(string Standard, string? StandardVersion, Summary Summary, List<Row> Criteria);

    private sealed record Criterion(string Number, string Name, string Level, string? En301549);

    private sealed record ListItem(long Id, string RuleId, List<Criterion> Criteria);

    private sealed record IssueList(List<ListItem> Items, int Total, List<Criterion> Criteria);
}
