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

/// <summary>Audits against EN 301 549 through the API, and the clause numbers and clause filter of issues.</summary>
[Collection(PostgresCollection.Name)]
public sealed class En301549ApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task An_audit_takes_the_cited_version_by_default_and_follows_its_WCAG_version()
    {
        var project = await ProjectAsync();
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "EN", standard = "en301549" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var audit = (await created.Content.ReadFromJsonAsync<AuditDetail>())!;
        Assert.Equal("en301549", audit.Standard);
        Assert.Equal("3.2.1", audit.ChecklistVersion);
        Assert.Equal("2.1", audit.WcagVersion);
        Assert.Equal("AA", audit.WcagLevel);

        var newer = (await (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "EN 4", standard = "en301549", checklistVersion = "4.1.1" })).Content.ReadFromJsonAsync<AuditDetail>())!;
        Assert.Equal("4.1.1", newer.ChecklistVersion);
        Assert.Equal("2.2", newer.WcagVersion);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "Bad", standard = "en301549", checklistVersion = "2.1.2" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "Bad", standard = "en301549", wcagVersion = "2.2" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "Bad", standard = "wcag", checklistVersion = "3.2.1" })).StatusCode);

        // The version is fixed once the audit is started.
        var changed = await admin.PutAsync($"/api/projects/{project}/audits/{audit.Id}",
            new { name = "EN", standard = "en301549", checklistVersion = "4.1.1" });
        Assert.Equal(HttpStatusCode.BadRequest, changed.StatusCode);
        var renamed = await admin.PutAsync($"/api/projects/{project}/audits/{audit.Id}", new { name = "EN renamed" });
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal("3.2.1", (await renamed.Content.ReadFromJsonAsync<AuditDetail>())!.ChecklistVersion);
    }

    [Fact]
    public async Task The_checklist_and_table_list_the_clauses_in_order_with_the_manual_clauses()
    {
        var project = await ProjectAsync();
        var audit = await AuditAsync(project, "4.1.1");

        var checklist = (await admin.Http.GetFromJsonAsync<Checklist>($"/api/projects/{project}/audits/{audit}/checklist?lang=tr"))!;
        Assert.Equal("en301549", checklist.Standard);
        Assert.Equal("4.1.1", checklist.StandardVersion);
        Assert.Equal(WcagCatalog.For("2.2", "AA").Count() + 23, checklist.Total);
        Assert.Equal("9.1.1.1", checklist.Criteria.First(c => c.Level.Length > 0).Clause);
        Assert.Equal("5.2", checklist.Criteria[0].Number);
        var contrast = checklist.Criteria.Single(c => c.Number == "1.4.3");
        Assert.Equal("9.1.4.3", contrast.Clause);
        Assert.Equal("Kontrast (En Az)", contrast.Name);
        var manual = checklist.Criteria.Single(c => c.Number == "12.3");
        Assert.Equal("12.3", manual.Clause);
        Assert.Equal(string.Empty, manual.Level);
        Assert.Equal("Erişilebilirlik ve uyumluluk özellikleri", manual.Name);
        Assert.DoesNotContain(checklist.Criteria, c => c.Number == "4.1.1");
        var order = checklist.Criteria.Select(c => c.Clause!).ToList();
        Assert.True(order.IndexOf("9.4.1.3") < order.IndexOf("9.6"));
        Assert.True(order.IndexOf("9.7") < order.IndexOf("10"));
        Assert.True(order.IndexOf("10") < order.IndexOf("12.1"));

        // A clause checked by hand takes results like a criterion.
        var set = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/12.3/result", new { outcome = "fail", note = "No accessibility page linked" });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        var detail = (await admin.Http.GetFromJsonAsync<CriterionDetail>($"/api/projects/{project}/audits/{audit}/criteria/12.3"))!;
        Assert.Equal("fail", detail.Outcome);
        Assert.Equal("12.3", detail.Clause);
        Assert.Null(detail.UnderstandingUrl);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit}/criteria/12.1.1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit}/criteria/1.4.6")).StatusCode);

        var table = (await admin.Http.GetFromJsonAsync<Table>($"/api/projects/{project}/audits/{audit}/table"))!;
        Assert.Equal("en301549", table.Standard);
        Assert.Equal("4.1.1", table.StandardVersion);
        Assert.Equal(checklist.Total, table.Criteria.Count);
        var row = table.Criteria.Single(c => c.Number == "12.3");
        Assert.Equal("failed", row.Status);
        Assert.Equal("noScan", row.Automated);
        Assert.Equal(1, table.Summary.Failed);

        var csv = await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit}/table/export?format=csv");
        var lines = Encoding.UTF8.GetString((await csv.Content.ReadAsByteArrayAsync())[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.EndsWith(",en301549_clause,bitv_step,rgaa_criterion,rgaa_wcag", lines[0], StringComparison.Ordinal);
        Assert.EndsWith(",9.1.4.3,,,", lines.Single(l => l.StartsWith("1.4.3,", StringComparison.Ordinal)), StringComparison.Ordinal);

        // The issue recorded from the clause shows with its clause and is found by the clause filter.
        var recorded = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/criteria/12.3/issues", new { title = "No accessibility information" });
        Assert.Equal(HttpStatusCode.Created, recorded.StatusCode);
        var list = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?clause=12.3"))!;
        var issue = Assert.Single(list.Items);
        Assert.Equal("12.3", Assert.Single(issue.Criteria).En301549);
        Assert.Contains(list.Criteria, c => c.Number == "12.3");

        // A report is asked for in each language.
        foreach (var lang in Eqlio.Core.Localization.InterfaceLanguages.All)
        {
            var queued = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { lang });
            Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        }
    }

    [Fact]
    public async Task Issues_show_their_clause_and_filter_by_it()
    {
        var project = await ProjectAsync();
        await ScanWithFailuresAsync(project, ("image-alt", "wcag111"), ("color-contrast", "wcag143"), ("color-contrast-enhanced", "wcag146"));

        var all = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues"))!;
        Assert.Equal(3, all.Total);
        Assert.Equal("9.1.4.3", all.Items.Single(i => i.RuleId == "color-contrast").Criteria.Single().En301549);
        Assert.Null(all.Items.Single(i => i.RuleId == "color-contrast-enhanced").Criteria.Single().En301549);
        Assert.Equal("9.1.1.1", all.Criteria.Single(c => c.Number == "1.1.1").En301549);

        var contrast = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?clause=9.1.4.3"))!;
        Assert.Equal("color-contrast", Assert.Single(contrast.Items).RuleId);
        var two = (await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?clause=9.1.4.3,9.1.1.1"))!;
        Assert.Equal(2, two.Total);
        // Filters combine: a clause and a criterion it does not stand for match nothing.
        Assert.Empty((await admin.Http.GetFromJsonAsync<IssueList>($"/api/projects/{project}/issues?clause=9.1.4.3&criterion=1.1.1"))!.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/projects/{project}/issues?clause=9.1.4.6")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/projects/{project}/issues?clause=1.4.3")).StatusCode);
    }

    private async Task<Guid> ProjectAsync() =>
        (await (await admin.PostAsync("/api/projects",
            new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" })).Content.ReadFromJsonAsync<IdOnly>())!.Id;

    private async Task<Guid> AuditAsync(Guid project, string version) =>
        (await (await admin.PostAsync($"/api/projects/{project}/audits",
            new { name = "EN", standard = "en301549", checklistVersion = version })).Content.ReadFromJsonAsync<IdOnly>())!.Id;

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

    private sealed record Item(string Number, string Name, string Level, string? Clause, string Outcome);

    private sealed record Checklist(int Total, string Standard, string? StandardVersion, List<Item> Criteria);

    private sealed record CriterionDetail(string Number, string Outcome, string? Clause, string? UnderstandingUrl);

    private sealed record Summary(int Total, int Failed);

    private sealed record Row(string Number, string? Clause, string Automated, string Status);

    private sealed record Table(string Standard, string? StandardVersion, Summary Summary, List<Row> Criteria);

    private sealed record Criterion(string Number, string Level, string? En301549);

    private sealed record ListItem(long Id, string RuleId, List<Criterion> Criteria);

    private sealed record IssueList(List<ListItem> Items, int Total, List<Criterion> Criteria);
}
