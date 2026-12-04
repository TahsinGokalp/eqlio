using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Each completed scan compared with the one before, with a real browser against <see cref="TestSite"/>.</summary>
[Collection(CrawlCollection.Name)]
public sealed class ScanComparisonScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task A_second_scan_shows_the_new_and_the_fixed_issue_and_not_those_on_a_page_it_could_not_load()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var first = await CrawlFixture.QueueScanAsync(db, Site.Url("/changes"), settings => settings.UseSitemap = false);
        await fixture.Runner(db, output).RunAsync(first.Id, CancellationToken.None);
        Assert.Equal(ScanStatus.Completed, (await db.Scans.AsNoTracking().SingleAsync(s => s.Id == first.Id)).Status);

        // The first scan has nothing to compare with, and says so.
        var stored = await db.Scans.AsNoTracking().SingleAsync(s => s.Id == first.Id);
        Assert.NotNull(stored.ComparedAt);
        Assert.Null(stored.ComparedScanId);
        Assert.False(await db.ScanChanges.AnyAsync(c => c.ScanId == first.Id));

        var photo = await IssueAsync(db, first.ProjectId, "image-alt");
        var button = await IssueAsync(db, first.ProjectId, "button-name");
        var field = await IssueAsync(db, first.ProjectId, "label");

        // The photo gets its text alternative, an empty link is added, and the page with the field is down.
        Site.ChangesSecondVersion = true;
        Site.ChangesFormDown = true;
        var second = await RescanAsync(db, first);
        Assert.Equal(ScanPageStatus.Failed, (await db.ScanPages.AsNoTracking().SingleAsync(p => p.ScanId == second.Id && p.Url.EndsWith("/changes/form"))).Status);
        var link = await IssueAsync(db, first.ProjectId, "link-name");

        stored = await db.Scans.AsNoTracking().SingleAsync(s => s.Id == second.Id);
        Assert.Equal(first.Id, stored.ComparedScanId);
        Assert.Equal(1, stored.ComparedPageCount);
        var changes = await ChangesAsync(db, second.Id);
        Assert.Equal(ScanChangeKind.New, changes[link]);
        Assert.Equal(ScanChangeKind.Fixed, changes[photo]);
        Assert.Equal(ScanChangeKind.Recurring, changes[button]);
        Assert.Equal(1, changes.Values.Count(kind => kind == ScanChangeKind.New));
        Assert.Equal(1, changes.Values.Count(kind => kind == ScanChangeKind.Fixed));

        // The field's page could not be loaded, so its issue is neither fixed nor in any other group, and stays open.
        Assert.False(changes.ContainsKey(field));
        Assert.Equal(IssueStatus.Open, (await db.Issues.AsNoTracking().SingleAsync(i => i.Id == field)).Status);

        // Back to the first version: the photo's issue is back, the link's is fixed. The field's page was not checked
        // by the scan before, so its issue is not new.
        Site.ChangesSecondVersion = false;
        Site.ChangesFormDown = false;
        var third = await RescanAsync(db, first);
        changes = await ChangesAsync(db, third.Id);
        Assert.Equal(ScanChangeKind.Reopened, changes[photo]);
        Assert.Equal(ScanChangeKind.Fixed, changes[link]);
        Assert.Equal(ScanChangeKind.Recurring, changes[button]);
        Assert.False(changes.ContainsKey(field));
        Assert.DoesNotContain(ScanChangeKind.New, changes.Values);

        // Any two scans can be compared: the first and the third saw the same pages and the same issues.
        var direct = await ScanComparison.CompareAsync(db, third.Id, first.Id);
        Assert.NotNull(direct);
        Assert.Equal((first.Id, third.Id, 2), (direct.EarlierScanId, direct.LaterScanId, direct.CommonPageCount));
        Assert.All(direct.Changes.Values, kind => Assert.Equal(ScanChangeKind.Recurring, kind));
        Assert.Equal(changes.Count(c => c.Key != link) + 1, direct.Changes.Count);
    }

    private static Task<long> IssueAsync(EqlioDbContext db, Guid projectId, string ruleId) =>
        db.Issues.AsNoTracking().Where(i => i.ProjectId == projectId && i.RuleId == ruleId).Select(i => i.Id).SingleAsync();

    private static Task<Dictionary<long, ScanChangeKind>> ChangesAsync(EqlioDbContext db, Guid scanId) =>
        db.ScanChanges.AsNoTracking().Where(c => c.ScanId == scanId).ToDictionaryAsync(c => c.IssueId, c => c.Kind);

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
}
