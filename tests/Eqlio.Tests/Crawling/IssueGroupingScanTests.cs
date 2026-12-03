using Eqlio.Core.Data;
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
