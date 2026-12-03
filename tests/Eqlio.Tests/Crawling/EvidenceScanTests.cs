using System.Diagnostics;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Eqlio.Scanner.Network;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Screenshots of failing elements and whole pages, with a real browser against <see cref="TestSite"/>.</summary>
[Collection(CrawlCollection.Name)]
public sealed class EvidenceScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task Failing_elements_get_a_framed_webp_screenshot_up_to_the_limit_per_rule()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/evidence"), mode: ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var issues = await db.ScanIssues.AsNoTracking().Where(issue => issue.ScanId == scan.Id).ToListAsync();
        foreach (var issue in issues)
        {
            output.WriteLine($"{issue.RuleId} {issue.Selector} {issue.ScreenshotPath} {issue.ScreenshotSkip}");
        }

        // Five of the seven images, the rest over the limit.
        var images = issues.Where(issue => issue.RuleId == "image-alt").ToList();
        Assert.Equal(7, images.Count);
        Assert.Equal(5, images.Count(issue => issue.ScreenshotPath is not null));
        Assert.Equal(2, images.Count(issue => issue.ScreenshotSkip == ScreenshotSkip.Limit));

        // The element far down the page and the one fixed to the viewport are captured too.
        var buttons = issues.Where(issue => issue.RuleId == "button-name").ToList();
        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, button => Assert.NotNull(button.ScreenshotPath));

        // An element nobody can see has no screenshot, and says why.
        var invisible = Assert.Single(issues, issue => issue.RuleId == "aria-hidden-focus");
        Assert.Null(invisible.ScreenshotPath);
        Assert.Equal(ScreenshotSkip.Hidden, invisible.ScreenshotSkip);

        foreach (var issue in issues.Where(issue => issue.ScreenshotPath is not null))
        {
            var file = fixture.Evidence.Resolve(issue.ScreenshotPath);
            Assert.NotNull(file);
            var bytes = await File.ReadAllBytesAsync(file);
            Assert.True(IsWebP(bytes), $"{issue.ScreenshotPath} is not WebP");
            Assert.InRange(bytes.Length, 100, 512 * 1024);

            // Cropped around the element, no larger than the desktop viewport.
            var (width, height) = WebPSize(bytes);
            Assert.InRange(width, 20, 1280);
            Assert.InRange(height, 20, 800);
        }

        // Without the setting there is no full-page screenshot.
        Assert.Null((await db.ScanPages.AsNoTracking().SingleAsync(page => page.ScanId == scan.Id)).ScreenshotPath);
    }

    [Fact]
    public async Task A_full_page_screenshot_is_taken_when_the_project_asks_and_mobile_ones_are_in_css_pixels()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(
            db,
            Site.Url("/evidence"),
            settings =>
            {
                settings.FullPageScreenshots = true;
                settings.Viewports = [ProjectRules.Mobile];
            },
            ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var page = await db.ScanPages.AsNoTracking().SingleAsync(page => page.ScanId == scan.Id);
        Assert.NotNull(page.ScreenshotPath);
        var bytes = await File.ReadAllBytesAsync(fixture.Evidence.Resolve(page.ScreenshotPath)!);
        Assert.True(IsWebP(bytes));

        // 390 CSS pixels wide although the phone has a pixel ratio of 2; the tall page is included.
        var (width, height) = WebPSize(bytes);
        output.WriteLine($"Full page: {width} × {height}, {bytes.Length} bytes");
        Assert.Equal(390, width);
        Assert.InRange(height, 3000, 8000);

        var issue = await db.ScanIssues.AsNoTracking().FirstAsync(issue => issue.ScanId == scan.Id && issue.ScreenshotPath != null);
        var (elementWidth, _) = WebPSize(await File.ReadAllBytesAsync(fixture.Evidence.Resolve(issue.ScreenshotPath)!));
        Assert.InRange(elementWidth, 20, 390);
    }

    [Fact]
    public async Task Screenshots_are_removed_when_a_page_is_checked_again_and_when_the_scan_is_gone()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/evidence"), mode: ScanMode.Page);
        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var directory = Path.Combine(fixture.Evidence.Root, "scans", scan.Id.ToString("N"));
        Assert.True(Directory.Exists(directory));
        Assert.True(fixture.Evidence.ScanSize(scan.Id) > 0);

        // Checking the page again replaces its files rather than adding to them.
        var files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Order().ToList();
        await db.Scans.Where(s => s.Id == scan.Id).ExecuteUpdateAsync(set => set.SetProperty(s => s.Status, ScanStatus.Pending));
        await db.ScanPages.Where(p => p.ScanId == scan.Id).ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, ScanPageStatus.Queued));
        await db.ScanIssues.Where(i => i.ScanId == scan.Id).ExecuteDeleteAsync();
        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);
        Assert.Equal(files, Directory.GetFiles(directory, "*", SearchOption.AllDirectories).Order().ToList());

        // The worker's sweep keeps the files of existing scans (other tests share the directory but not the
        // database, so only this scan is checked) and removes those of deleted ones.
        await Worker.ScanRecoveryService.RemoveOrphanedEvidenceAsync(db, fixture.Evidence, NullLogger.Instance, CancellationToken.None);
        Assert.True(Directory.Exists(directory));

        await db.Scans.Where(s => s.Id == scan.Id).ExecuteDeleteAsync();
        await Worker.ScanRecoveryService.RemoveOrphanedEvidenceAsync(db, fixture.Evidence, NullLogger.Instance, CancellationToken.None);
        Assert.False(Directory.Exists(directory));
    }

    /// <summary>
    /// Measures a page with 100 failing elements of one rule, at the default limit and with every element
    /// captured, and reports the time and disk use in the test output.
    /// </summary>
    [Fact]
    public async Task A_page_with_100_issues_is_measured()
    {
        await using var unlimited = new PageScanner(
            new ScanTargetPolicy(["127.0.0.1"]),
            new ScannerOptions { ScreenshotsPerRule = 100 },
            NullLogger<PageScanner>.Instance);
        await using var none = new PageScanner(
            new ScanTargetPolicy(["127.0.0.1"]),
            new ScannerOptions { ScreenshotsPerRule = 0 },
            NullLogger<PageScanner>.Instance);

        foreach (var (label, scanner) in new[] { ("no screenshots", none), ("limit 5 (default)", fixture.Scanner), ("all 100", unlimited) })
        {
            await using var db = await fixture.NewDatabaseAsync();
            var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/evidence/100"), settings => settings.FullPageScreenshots = true, ScanMode.Page);

            // Once to start the browser, then measured.
            var runner = new ScanRunner(db, scanner, fixture.Evidence, NullLogger<ScanRunner>.Instance);
            await runner.RunAsync(scan.Id, CancellationToken.None);
            var again = await CrawlFixture.QueueScanAsync(db, Site.Url("/evidence/100"), settings => settings.FullPageScreenshots = true, ScanMode.Page);
            var clock = Stopwatch.StartNew();
            await runner.RunAsync(again.Id, CancellationToken.None);
            clock.Stop();

            var issues = await db.ScanIssues.AsNoTracking().Where(issue => issue.ScanId == again.Id).ToListAsync();
            Assert.Equal(100, issues.Count(issue => issue.RuleId == "image-alt"));
            var shots = issues.Count(issue => issue.ScreenshotPath is not null);
            var page = await db.ScanPages.AsNoTracking().SingleAsync(p => p.ScanId == again.Id);
            var fullPage = page.ScreenshotPath is { } path ? new FileInfo(fixture.Evidence.Resolve(path)!).Length : 0;
            var size = fixture.Evidence.ScanSize(again.Id);
            output.WriteLine(
                $"{label}: {clock.Elapsed.TotalSeconds:0.0} s, {shots} element screenshots, " +
                $"{size / 1024.0:0.0} KiB on disk (full page {fullPage / 1024.0:0.0} KiB)");
        }
    }

    private static bool IsWebP(byte[] bytes) =>
        bytes.Length > 16 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8);

    /// <summary>Width and height from a lossy (VP8) or lossless (VP8L) WebP header.</summary>
    private static (int Width, int Height) WebPSize(byte[] bytes)
    {
        var chunk = System.Text.Encoding.ASCII.GetString(bytes, 12, 4);
        return chunk switch
        {
            "VP8 " => (BitConverter.ToUInt16(bytes, 26) & 0x3FFF, BitConverter.ToUInt16(bytes, 28) & 0x3FFF),
            "VP8L" => (1 + (((bytes[22] & 0x3F) << 8) | bytes[21]), 1 + (((bytes[24] & 0x0F) << 10) | (bytes[23] << 2) | ((bytes[22] & 0xC0) >> 6))),
            "VP8X" => (1 + (bytes[24] | (bytes[25] << 8) | (bytes[26] << 16)), 1 + (bytes[27] | (bytes[28] << 8) | (bytes[29] << 16))),
            _ => throw new InvalidDataException("Unknown WebP chunk " + chunk),
        };
    }
}
