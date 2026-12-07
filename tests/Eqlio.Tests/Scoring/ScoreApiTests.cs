using System.Net.Http.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Scoring;

/// <summary>The accessibility score and issue counts by severity of scans and projects.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ScoreApiTests(PostgresFixture postgres) : IAsyncLifetime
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
    public async Task A_scan_without_failures_scores_100()
    {
        var projectId = await CreateProjectAsync();
        var scanId = await StoreScanAsync(projectId, checkedPages: 2, []);

        var score = (await ScanAsync(scanId)).Summary.Score!;
        Assert.Equal(100, score.Value);
        Assert.Equal(2, score.Version);
        Assert.Equal(new Counts(0, 0, 0, 0), score.Issues);
    }

    [Fact]
    public async Task Only_wcag_failures_on_checked_pages_that_count_lower_the_score()
    {
        var projectId = await CreateProjectAsync();
        var scanId = await StoreScanAsync(projectId, checkedPages: 2,
        [
            // One critical issue on both checked pages: the only one the score counts.
            new("image-alt", "logo", "critical", Pages: [0, 1]),
            new("region", "main", "moderate", Pages: [0, 1], BestPractice: true),
            new("color-contrast", "hero", "serious", Pages: [0], Kind: ScanIssueKind.NeedsReview),
            new("label", "search", "critical", Pages: [1], Status: IssueStatus.Ignored),
            new("link-name", "more", "serious", Pages: [0], Status: IssueStatus.FalsePositive),
            new("button-name", "menu", "critical", Pages: [2]),
        ]);

        var scan = (await ScanAsync(scanId)).Summary;
        Assert.Equal(37, scan.Score!.Value);
        Assert.Equal(new Counts(1, 0, 0, 0), scan.Score.Issues);

        // The same answer every time, and in the lists too.
        Assert.Equal(scan.Score, (await ScanAsync(scanId)).Summary.Score);
        Assert.Equal(scan.Score, (await admin.Http.GetFromJsonAsync<List<Summary>>("/api/scans"))!.Single().Score);
        Assert.Equal(scan.Score, (await admin.Http.GetFromJsonAsync<List<Summary>>($"/api/projects/{projectId}/scans"))!.Single().Score);
        Assert.Equal(scan.Score, (await admin.Http.GetFromJsonAsync<List<ProjectRow>>("/api/projects"))!.Single().LastScan!.Score);

        var project = (await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{projectId}"))!;
        Assert.Equal((scanId, 37, 2), (project.Score!.ScanId, project.Score.Value, project.Score.Version));
    }

    [Fact]
    public async Task Failures_of_rules_that_check_only_level_aaa_criteria_are_counted_apart_and_leave_the_score()
    {
        var projectId = await CreateProjectAsync();
        var scanId = await StoreScanAsync(projectId, checkedPages: 1,
        [
            new("image-alt", "logo", "critical", Pages: [0]),
            new("color-contrast-enhanced", "hero", "serious", Pages: [0], Criteria: ["1.4.6"]),
            new("meta-refresh-no-exceptions", "head", "minor", Pages: [0], Criteria: ["2.2.4", "3.2.5"]),
            // A rule for a level A criterion and a level AAA one counts like any other.
            new("reduced-motion", "banner", "moderate", Pages: [0], Criteria: ["2.2.2", "2.3.3"]),
        ]);

        var score = (await ScanAsync(scanId)).Summary.Score!;
        var withoutAaa = Eqlio.Core.Scoring.AccessibilityScore.Compute(1,
            [new Eqlio.Core.Scoring.ScoredIssue("critical", 1), new Eqlio.Core.Scoring.ScoredIssue("moderate", 1)]);
        Assert.Equal((withoutAaa, new Counts(1, 0, 1, 0), 2), (score.Value, score.Issues, score.AaaIssues));

        var project = (await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{projectId}"))!;
        Assert.Equal((withoutAaa, 2), (project.Score!.Value, project.Score.AaaIssues));
    }

    [Fact]
    public async Task A_result_called_a_problem_counts_and_an_ignored_issue_no_longer_does()
    {
        var projectId = await CreateProjectAsync();
        var scanId = await StoreScanAsync(projectId, checkedPages: 1,
        [
            new("color-contrast", "hero", "serious", Pages: [0], Kind: ScanIssueKind.NeedsReview),
            new("image-alt", "logo", "critical", Pages: [0]),
        ]);
        var (reviewId, altId) = await IssueIdsAsync(scanId);
        Assert.Equal(37, (await ScanAsync(scanId)).Summary.Score!.Value);

        await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{reviewId}", new { review = "problem" });
        var score = (await ScanAsync(scanId)).Summary.Score!;
        Assert.Equal((27, new Counts(1, 1, 0, 0)), (score.Value, score.Issues));

        await admin.SendAsync(HttpMethod.Patch, $"/api/issues/{altId}", new { status = "ignored" });
        score = (await ScanAsync(scanId)).Summary.Score!;
        Assert.Equal((50, new Counts(0, 1, 0, 0)), (score.Value, score.Issues));
    }

    [Fact]
    public async Task A_project_takes_the_score_of_its_latest_finished_scan_with_checked_pages()
    {
        var projectId = await CreateProjectAsync();
        Assert.Null((await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{projectId}"))!.Score);

        var older = await StoreScanAsync(projectId, checkedPages: 1, [new("image-alt", "logo", "critical", Pages: [0])]);
        var latest = await StoreScanAsync(projectId, checkedPages: 1, []);
        await StoreScanAsync(projectId, checkedPages: 0, [], ScanStatus.Failed);
        await StoreScanAsync(projectId, checkedPages: 1, [], ScanStatus.Running);

        var project = (await admin.Http.GetFromJsonAsync<Project>($"/api/projects/{projectId}"))!;
        Assert.Equal((latest, 100), (project.Score!.ScanId, project.Score.Value));
        Assert.NotEqual(older, project.Score.ScanId);

        // The project list shows the same score, not that of the running scan it lists as the latest.
        var row = (await admin.Http.GetFromJsonAsync<List<ProjectRow>>("/api/projects"))!.Single(row => row.Id == projectId);
        Assert.Equal(project.Score, row.Score);
        Assert.NotEqual(latest, row.LastScan!.Id);
    }

    private async Task<Guid> CreateProjectAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        return (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
    }

    private async Task<(long Review, long Alt)> IssueIdsAsync(Guid scanId)
    {
        var findings = (await admin.Http.GetFromJsonAsync<FindingList>($"/api/scans/{scanId}/findings"))!.Items;
        return (findings.Single(i => i.RuleId == "color-contrast").IssueId, findings.Single(i => i.RuleId == "image-alt").IssueId);
    }

    private async Task<Detail> ScanAsync(Guid scanId) => (await admin.Http.GetFromJsonAsync<Detail>($"/api/scans/{scanId}"))!;

    /// <summary>A scan with <paramref name="checkedPages"/> checked pages, then one failed page, and these issues.</summary>
    private async Task<Guid> StoreScanAsync(Guid projectId, int checkedPages, Finding[] findings, ScanStatus status = ScanStatus.Completed)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = projectId,
            Url = "https://example.com/",
            Mode = ScanMode.Site,
            Status = status,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Scans.Add(scan);
        var pages = Enumerable.Range(0, checkedPages + 1).Select(i => new ScanPage
        {
            ScanId = scan.Id,
            Url = $"https://example.com/p/{i}",
            Sequence = i,
            Status = i < checkedPages ? ScanPageStatus.Completed : ScanPageStatus.Failed,
            Viewports = i < checkedPages ? ["desktop"] : [],
        }).ToList();
        db.ScanPages.AddRange(pages);
        db.Add(new RuleCatalog { EngineVersion = $"test-{scan.Id}", CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();

        foreach (var finding in findings)
        {
            var rule = new EngineRule
            {
                EngineVersion = $"test-{scan.Id}",
                RuleId = finding.Rule,
                Impact = finding.Impact,
                Help = finding.Rule,
                BestPractice = finding.BestPractice,
                Criteria = finding.BestPractice ? [] : finding.Criteria ?? ["1.1.1"],
            };
            var fingerprint = IssueFingerprint.Compute(finding.Rule, finding.Element, null);
            var issue = new Issue
            {
                ProjectId = projectId,
                Fingerprint = fingerprint.Fingerprint,
                Signature = fingerprint.Signature,
                Kind = finding.Kind,
                RuleId = finding.Rule,
                Status = finding.Status,
                FirstSeenAt = DateTimeOffset.UtcNow,
                LastSeenAt = DateTimeOffset.UtcNow,
                LastScanId = scan.Id,
            };
            db.AddRange(rule, issue);
            await db.SaveChangesAsync();
            foreach (var page in finding.Pages)
            {
                db.ScanIssues.Add(new ScanIssue
                {
                    ScanId = scan.Id,
                    PageId = pages[page].Id,
                    IssueId = issue.Id,
                    EngineRuleId = rule.Id,
                    Kind = finding.Kind,
                    RuleId = finding.Rule,
                    Impact = finding.Impact,
                    Help = finding.Rule,
                    Viewports = ["desktop"],
                    Selector = finding.Element,
                });
            }
        }

        await db.SaveChangesAsync();
        return scan.Id;
    }

    private sealed record Finding(
        string Rule,
        string Element,
        string Impact,
        int[] Pages,
        ScanIssueKind Kind = ScanIssueKind.Violation,
        IssueStatus Status = IssueStatus.Open,
        bool BestPractice = false,
        string[]? Criteria = null);

    private sealed record IdOnly(Guid Id);

    private sealed record Counts(int Critical, int Serious, int Moderate, int Minor);

    private sealed record Score(int? Value, int Version, Counts Issues, int AaaIssues);

    private sealed record ProjectScore(Guid ScanId, int? Value, int Version, Counts Issues, int AaaIssues);

    private sealed record Summary(Guid Id, Score? Score);

    private sealed record IssueRow(long IssueId, string RuleId);

    private sealed record Detail(Summary Summary);

    private sealed record FindingList(List<IssueRow> Items);

    private sealed record Project(Guid Id, ProjectScore? Score);

    private sealed record ProjectRow(Guid Id, Summary? LastScan, ProjectScore? Score);
}
