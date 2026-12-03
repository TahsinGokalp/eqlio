using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Pages checked at desktop and mobile size, with a real browser against <see cref="TestSite"/>.</summary>
[Collection(CrawlCollection.Name)]
public sealed class ViewportScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task An_element_shown_only_on_phones_is_found_in_the_mobile_viewport_only()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(
            db,
            Site.Url("/responsive"),
            settings => settings.Viewports = [ProjectRules.Mobile, ProjectRules.Desktop],
            ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        var page = Assert.Single(result.Pages);
        Assert.Equal(["desktop", "mobile"], page.Viewports);
        Assert.Null(page.Error);
        Assert.Null(page.Problem);
        Assert.Null(page.ViewportProblems);

        var violations = result.Issues.Where(issue => issue.Kind == ScanIssueKind.Violation).ToList();

        // The unnamed button is hidden at desktop size.
        var button = Assert.Single(violations, issue => issue.RuleId == "button-name");
        Assert.Equal(["mobile"], button.Viewports);

        // The empty link is hidden at mobile size.
        var link = Assert.Single(violations, issue => issue.RuleId == "link-name");
        Assert.Equal(["desktop"], link.Viewports);

        // The image fails in both viewports and is stored once.
        var image = Assert.Single(violations, issue => issue.RuleId == "image-alt");
        Assert.Equal(["desktop", "mobile"], image.Viewports);

        // Each viewport loaded the page once, the mobile one with a mobile User-Agent.
        Assert.Equal(2, Site.Requests.Count(path => path == "/responsive"));
        Assert.Contains(Site.UserAgents, agent => agent.Contains("Mobile Safari/") && agent.Contains("Eqlio/"));
        Assert.Contains(Site.UserAgents, agent => !agent.Contains("Mobile") && agent.Contains("Eqlio/"));
    }

    [Fact]
    public async Task A_page_that_fails_in_one_viewport_records_why()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(
            db,
            Site.Url("/desktop-only"),
            settings => settings.Viewports = [ProjectRules.Desktop, ProjectRules.Mobile],
            ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        var page = Assert.Single(result.Pages);
        Assert.Equal(ScanPageStatus.Completed, page.Status);
        Assert.Equal(["desktop"], page.Viewports);
        Assert.Null(page.Problem);

        var missed = Assert.Single(page.ViewportProblems!);
        Assert.Equal("mobile", missed.Viewport);
        Assert.Equal(ScanProblemCode.HttpStatus, missed.Problem.Code);
        Assert.Equal("503", missed.Problem.Args!["status"]);
        Assert.Equal("Not checked in the mobile viewport: The page answered with HTTP status 503.", page.Error);
    }

    [Fact]
    public async Task A_desktop_only_scan_does_not_see_what_only_phones_show()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/responsive"), mode: ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(["desktop"], Assert.Single(result.Pages).Viewports);
        Assert.DoesNotContain(result.Issues, issue => issue.RuleId == "button-name");
        Assert.Contains(result.Issues, issue => issue.RuleId == "link-name");
        Assert.All(result.Issues, issue => Assert.Equal(["desktop"], issue.Viewports));
        Assert.Single(Site.Requests, path => path == "/responsive");
    }

    [Fact]
    public async Task A_mobile_only_scan_checks_the_phone_layout()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/responsive"), settings =>
        {
            settings.Viewports = [ProjectRules.Mobile];
            settings.UseSitemap = false;
            settings.MaxDepth = 1;
        });

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        Assert.Contains(result.Pages, page => page.Url == Site.Url("/m") && page.Status == ScanPageStatus.Completed);
        Assert.Contains(result.Issues, issue => issue.RuleId == "button-name");
        Assert.DoesNotContain(result.Issues, issue => issue.RuleId == "link-name");
        Assert.All(result.Issues, issue => Assert.Equal(["mobile"], issue.Viewports));
        // robots.txt is read with the desktop User-Agent; the pages themselves are loaded by the phone.
        Assert.Contains(Site.UserAgents, agent => agent.Contains("Mobile Safari/"));
    }

    private static async Task<Scan> ReloadAsync(EqlioDbContext db, Guid id)
    {
        db.ChangeTracker.Clear();
        return await db.Scans
            .AsNoTracking()
            .Include(s => s.Pages)
            .Include(s => s.Issues)
            .FirstAsync(s => s.Id == id);
    }
}
