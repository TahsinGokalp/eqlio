using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Findings grouped into a project's issues, with a real browser against <see cref="TestSite"/>.</summary>
[Collection(CrawlCollection.Name)]
public sealed class IssueGroupingScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task An_error_in_a_shared_header_is_one_issue_with_an_occurrence_on_each_page()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await QueueAsync(db);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        Assert.Equal(ScanStatus.Completed, (await db.Scans.AsNoTracking().FirstAsync(s => s.Id == scan.Id)).Status);
        Assert.Equal(10, await db.ScanPages.CountAsync(page => page.ScanId == scan.Id && page.Status == ScanPageStatus.Completed));

        var images = await ImageIssuesAsync(db, scan.ProjectId);
        foreach (var issue in images)
        {
            output.WriteLine($"{issue.Occurrences} × {issue.Signature.Replace('\n', ' ')}");
        }

        // Logo and badge: one issue each, found once on each of the ten pages.
        var logo = Assert.Single(images, issue => issue.Signature.Contains("header"));
        Assert.Equal(10, logo.Occurrences);
        Assert.Equal(10, logo.Pages);
        var badge = Assert.Single(images, issue => issue.Signature.Contains("footer"));
        Assert.Equal(10, badge.Occurrences);

        // The same rule on different elements stays apart: each page's own photo is its own issue.
        var photos = images.Where(issue => issue.Signature.Contains("main")).ToList();
        Assert.Equal(10, photos.Count);
        Assert.All(photos, photo => Assert.Equal(1, photo.Pages));
        Assert.Equal(12, images.Count);

        // Every finding is linked to an issue.
        Assert.False(await db.ScanIssues.AnyAsync(o => o.ScanId == scan.Id && o.IssueId == null));
    }

    [Fact]
    public async Task Scanning_the_site_again_adds_occurrences_to_the_same_issues()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var first = await QueueAsync(db);
        await fixture.Runner(db, output).RunAsync(first.Id, CancellationToken.None);
        var issuesAfterFirst = await db.Issues.AsNoTracking().Where(i => i.ProjectId == first.ProjectId).OrderBy(i => i.Id).ToListAsync();

        var second = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = first.ProjectId,
            Url = first.Url,
            Mode = ScanMode.Site,
            Settings = first.Settings.Copy(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Scans.Add(second);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        await fixture.Runner(db, output).RunAsync(second.Id, CancellationToken.None);

        var issuesAfterSecond = await db.Issues.AsNoTracking().Where(i => i.ProjectId == first.ProjectId).OrderBy(i => i.Id).ToListAsync();
        Assert.Equal(issuesAfterFirst.Select(i => i.Id), issuesAfterSecond.Select(i => i.Id));
        Assert.All(issuesAfterSecond, issue => Assert.Equal(second.Id, issue.LastScanId));
        Assert.All(issuesAfterSecond, issue => Assert.True(issue.LastSeenAt > issuesAfterFirst.Single(i => i.Id == issue.Id).LastSeenAt));

        // Both scans' findings point at the same issues, one per element and page each time.
        var firstLinks = await LinksAsync(db, first.Id);
        var secondLinks = await LinksAsync(db, second.Id);
        Assert.Equal(firstLinks, secondLinks);
        var logo = Assert.Single(await ImageIssuesAsync(db, first.ProjectId), issue => issue.Signature.Contains("header"));
        Assert.Equal(20, logo.Occurrences);
    }

    [Fact]
    public async Task A_fixed_page_scanned_again_fixes_its_issue_and_a_false_positive_stays()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var first = await CrawlFixture.QueueScanAsync(db, Site.Url("/fixable"), mode: ScanMode.Page);
        await fixture.Runner(db, output).RunAsync(first.Id, CancellationToken.None);

        var photo = await db.Issues.AsNoTracking().SingleAsync(i => i.ProjectId == first.ProjectId && i.RuleId == "image-alt");
        var button = await db.Issues.AsNoTracking().SingleAsync(i => i.ProjectId == first.ProjectId && i.RuleId == "button-name");
        Assert.Equal(IssueStatus.Open, photo.Status);
        await IssueStatusRules.SetAsync(db, [button.Id], IssueStatus.FalsePositive, "Has a name in the real widget", userId: null);

        // The photo gets its text alternative.
        Site.PhotoFixed = true;
        var second = await RescanAsync(db, first);
        Assert.Equal(IssueStatus.Fixed, await StatusAsync(db, photo.Id));
        Assert.Equal(IssueStatus.FalsePositive, await StatusAsync(db, button.Id));
        var fixedChange = await db.IssueStatusChanges.AsNoTracking().SingleAsync(c => c.IssueId == photo.Id);
        Assert.Equal((IssueStatusCause.NotFound, (Guid?)second.Id), (fixedChange.Cause, fixedChange.ScanId));

        // It loses it again: the issue is open again and says so; the false positive is still one.
        Site.PhotoFixed = false;
        var third = await RescanAsync(db, first);
        var reopened = await db.Issues.AsNoTracking().SingleAsync(i => i.Id == photo.Id);
        Assert.Equal(IssueStatus.Open, reopened.Status);
        Assert.NotNull(reopened.ReopenedAt);
        Assert.Equal(third.Id, reopened.LastScanId);
        Assert.Equal(IssueStatus.FalsePositive, await StatusAsync(db, button.Id));
        Assert.Equal(1, await db.IssueStatusChanges.CountAsync(c => c.IssueId == button.Id));
    }

    [Fact]
    public async Task An_undecided_result_a_person_called_a_problem_counts_as_a_failure_in_later_scans()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var first = await CrawlFixture.QueueScanAsync(db, Site.Url("/rules"), mode: ScanMode.Page);
        await fixture.Runner(db, output).RunAsync(first.Id, CancellationToken.None);

        var contrast = await db.Issues.AsNoTracking().OrderBy(i => i.Id).FirstAsync(i =>
            i.ProjectId == first.ProjectId && i.RuleId == "color-contrast" && i.Kind == ScanIssueKind.NeedsReview);
        await IssueStatusRules.SetAsync(
            db, [contrast.Id], new IssueChange(null, null, new ReviewDecision(IssueReview.Problem)), userId: null);
        Assert.All(
            await db.ScanIssues.AsNoTracking().Where(o => o.IssueId == contrast.Id).ToListAsync(),
            o => Assert.Equal(ScanIssueKind.Violation, o.Kind));

        // The engine still cannot decide, but the finding is stored as a failure of the same issue.
        var second = await RescanAsync(db, first);
        var found = await db.ScanIssues.AsNoTracking().Where(o => o.ScanId == second.Id && o.IssueId == contrast.Id).ToListAsync();
        Assert.NotEmpty(found);
        Assert.All(found, o => Assert.Equal(ScanIssueKind.Violation, o.Kind));
        Assert.Equal(IssueReview.Problem, (await db.Issues.AsNoTracking().SingleAsync(i => i.Id == contrast.Id)).Review);
    }

    [Fact]
    public async Task An_undecided_result_the_engine_later_finds_failing_stays_the_same_issue()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var first = await CrawlFixture.QueueScanAsync(db, Site.Url("/contrast"), mode: ScanMode.Page);
        await fixture.Runner(db, output).RunAsync(first.Id, CancellationToken.None);

        var note = await NoteAsync(db, first.Id);
        Assert.Equal(ScanIssueKind.NeedsReview, note.Kind);
        var issue = await db.Issues.AsNoTracking().SingleAsync(i => i.Id == note.IssueId);
        Assert.Equal(ScanIssueKind.NeedsReview, issue.Kind);

        // The background image goes, and the engine now finds the contrast failing: same issue, now a failure.
        Site.ContrastDecidable = true;
        var second = await RescanAsync(db, first);
        var failing = await NoteAsync(db, second.Id);
        Assert.Equal(ScanIssueKind.Violation, failing.Kind);
        Assert.Equal(issue.Id, failing.IssueId);
        // The colours the engine measured are kept for the palette tool.
        Assert.Equal(("#aaaaaa", "#ffffff"), (failing.ForegroundColor, failing.BackgroundColor));
        var changed = await db.Issues.AsNoTracking().SingleAsync(i => i.Id == issue.Id);
        Assert.Equal(ScanIssueKind.Violation, changed.Kind);
        Assert.Equal(IssueStatus.Open, changed.Status);
        Assert.Equal(second.Id, changed.LastScanId);
        Assert.Equal(1, await db.Issues.CountAsync(i => i.ProjectId == first.ProjectId && i.RuleId == "color-contrast"));
    }

    private static Task<ScanIssue> NoteAsync(EqlioDbContext db, Guid scanId) =>
        db.ScanIssues.AsNoTracking().SingleAsync(o => o.ScanId == scanId && o.RuleId == "color-contrast" && o.Html!.Contains("note"));

    private async Task<Scan> RescanAsync(EqlioDbContext db, Scan first)
    {
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = first.ProjectId,
            Url = first.Url,
            Mode = first.Mode,
            Settings = first.Settings.Copy(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Scans.Add(scan);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);
        Assert.Equal(ScanStatus.Completed, (await db.Scans.AsNoTracking().FirstAsync(s => s.Id == scan.Id)).Status);
        return scan;
    }

    private static Task<IssueStatus> StatusAsync(EqlioDbContext db, long issueId) =>
        db.Issues.AsNoTracking().Where(i => i.Id == issueId).Select(i => i.Status).SingleAsync();

    private async Task<Scan> QueueAsync(EqlioDbContext db) => await CrawlFixture.QueueScanAsync(db, Site.Url("/shared/1"), settings =>
    {
        settings.UseSitemap = false;
        settings.Concurrency = 2;
    });

    private static async Task<List<(long IssueId, string Url)>> LinksAsync(EqlioDbContext db, Guid scanId) =>
        (await db.ScanIssues
            .AsNoTracking()
            .Where(o => o.ScanId == scanId)
            .Join(db.ScanPages, o => o.PageId, page => page.Id, (o, page) => new { o.IssueId, page.Url })
            .ToListAsync())
        .Select(row => (row.IssueId!.Value, row.Url))
        .Order()
        .ToList();

    private static async Task<List<ImageIssue>> ImageIssuesAsync(EqlioDbContext db, Guid projectId) =>
        await db.Issues
            .AsNoTracking()
            .Where(issue => issue.ProjectId == projectId && issue.RuleId == "image-alt")
            .Select(issue => new ImageIssue(
                issue.Signature,
                issue.Occurrences.Count,
                issue.Occurrences.Select(o => o.PageId).Distinct().Count()))
            .ToListAsync();

    private sealed record ImageIssue(string Signature, int Occurrences, int Pages);
}
