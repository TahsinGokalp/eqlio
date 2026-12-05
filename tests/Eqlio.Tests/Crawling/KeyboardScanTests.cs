using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>The keyboard checks against pages with known barriers, and one without, in a real browser.</summary>
[Collection(CrawlCollection.Name)]
public sealed class KeyboardScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task A_page_done_well_gets_no_keyboard_findings_and_keeps_its_tab_order()
    {
        var (walk, findings, screenshot) = await WalkAsync("/keyboard/good");

        Assert.Empty(findings);
        Assert.Equal(KeyboardWalkEnd.Completed, walk.End);
        Assert.Equal(
            ["Skip to main content", "Home", "News", "Events", "Shop", "Contact", "Read more", "Name", "Send", "More", "Imprint"],
            walk.Stops.Select(s => s.Name).ToList());
        Assert.Equal(Enumerable.Range(1, 11), walk.Stops.Select(s => s.Number));
        Assert.Equal(walk.Stops.Count, walk.Tabbable);
        Assert.All(walk.Stops, s => Assert.Equal(KeyboardFocusVisibility.Visible, s.FocusVisible));
        Assert.All(walk.Stops, s => Assert.Equal(KeyboardObscured.No, s.Obscured));
        Assert.Equal(new KeyboardSkipLink(1, "Skip to main content", "main", true, true), walk.SkipLink);
        Assert.Equal("input:text", walk.Stops[7].Role);

        // The stops are placed on a screenshot of the page, top to bottom.
        Assert.NotNull(screenshot);
        Assert.True(walk.PageWidth > 0 && walk.PageHeight > 0);
        Assert.True(walk.Stops[6].Y > walk.Stops[1].Y);
        Assert.True(walk.DurationMs > 0);
        output.WriteLine($"Keyboard walk of {walk.Stops.Count} stops: {walk.DurationMs} ms");
    }

    [Fact]
    public async Task Focus_without_an_indicator_fails()
    {
        var (walk, findings, _) = await WalkAsync("/keyboard/no-focus");

        var failing = findings.Where(f => f.RuleId == KeyboardRules.FocusVisible).ToList();
        Assert.All(failing, f => Assert.Equal(ScanIssueKind.Violation, f.Kind));
        // Every stop but the skip link, which moves on screen when focused.
        Assert.Equal(["Home", "News", "Events", "Shop", "Contact", "Read more", "Send"],
            walk.Stops.Where(s => s.FocusVisible == KeyboardFocusVisibility.None).Select(s => s.Name).ToList());
        Assert.Equal(7, failing.Count);
        Assert.Equal(0, walk.Stops[1].ChangedPixels);
    }

    [Fact]
    public async Task Focus_kept_in_a_window_without_a_way_out_fails_as_a_trap()
    {
        var (walk, findings, _) = await WalkAsync("/keyboard/trap");

        Assert.Equal(KeyboardWalkEnd.Trapped, walk.End);
        Assert.Equal(["E-mail", "Name"], walk.Trap.Select(n => walk.Stops[n - 1].Name).ToList());
        var trap = Assert.Single(findings, f => f.RuleId == KeyboardRules.Trap);
        Assert.Equal(ScanIssueKind.Violation, trap.Kind);
        Assert.Equal("#box", trap.Selector);
        Assert.Equal("critical", trap.Impact);

        // The link after the window was never reached.
        Assert.DoesNotContain(walk.Stops, s => s.Name == "After the window");
    }

    [Fact]
    public async Task Focus_kept_in_a_window_with_a_button_is_left_for_review()
    {
        var (walk, findings, _) = await WalkAsync("/keyboard/trap-button");

        Assert.Equal(KeyboardWalkEnd.Trapped, walk.End);
        Assert.Equal(ScanIssueKind.NeedsReview, Assert.Single(findings, f => f.RuleId == KeyboardRules.Trap).Kind);
    }

    [Fact]
    public async Task A_page_without_a_skip_link_is_left_for_review_and_a_broken_one_fails()
    {
        var (walk, findings, _) = await WalkAsync("/keyboard/no-skip");
        Assert.Null(walk.SkipLink);
        var missing = Assert.Single(findings);
        Assert.Equal((KeyboardRules.SkipLink, ScanIssueKind.NeedsReview, "html"), (missing.RuleId, missing.Kind, missing.Selector));

        (walk, findings, _) = await WalkAsync("/keyboard/broken-skip");
        Assert.Equal(new KeyboardSkipLink(1, "Skip to main content", "content", false, false), walk.SkipLink);
        var broken = Assert.Single(findings);
        Assert.Equal((KeyboardRules.SkipLink, ScanIssueKind.Violation), (broken.RuleId, broken.Kind));
        Assert.Contains("Skip to main content", broken.Html);
    }

    [Fact]
    public async Task Focus_hidden_under_a_fixed_header_fails()
    {
        var (walk, findings, _) = await WalkAsync("/keyboard/sticky");

        Assert.Equal(
            [("Home", KeyboardObscured.No), ("Hidden one", KeyboardObscured.Entirely), ("Hidden two", KeyboardObscured.Entirely), ("Seen", KeyboardObscured.No)],
            walk.Stops.Select(s => (s.Name, s.Obscured)).ToList());
        Assert.True(walk.Stops[0].Fixed);
        var hidden = findings.Where(f => f.RuleId == KeyboardRules.FocusObscured).ToList();
        Assert.Equal(2, hidden.Count);
        Assert.All(hidden, f => Assert.Equal(ScanIssueKind.Violation, f.Kind));
        // Covered elements are not judged for their focus indicator.
        Assert.DoesNotContain(findings, f => f.RuleId == KeyboardRules.FocusVisible);
    }

    [Fact]
    public async Task A_tab_order_against_the_page_and_a_clickable_box_out_of_reach_are_left_for_review()
    {
        var (walk, findings, _) = await WalkAsync("/keyboard/order");

        Assert.Equal("First of all", walk.Stops[0].Name);
        Assert.Equal(3, walk.Stops[0].TabIndex);
        Assert.All(findings, f => Assert.Equal(ScanIssueKind.NeedsReview, f.Kind));
        Assert.Contains(findings, f => f.RuleId == KeyboardRules.FocusOrder && f.Html!.Contains("First of all"));
        Assert.Contains(findings, f => f.RuleId == KeyboardRules.FocusOrder && f.Html!.Contains("Back up"));
        var box = Assert.Single(findings, f => f.RuleId == KeyboardRules.Unreachable);
        Assert.Contains("Open", box.Html);
    }

    [Fact]
    public async Task Keyboard_checks_switched_off_do_not_run()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/keyboard/no-focus"), mode: ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        db.ChangeTracker.Clear();
        Assert.Empty(await db.ScanPageKeyboards.ToListAsync());
        Assert.DoesNotContain(await db.ScanIssues.Where(i => i.ScanId == scan.Id).Select(i => i.RuleId).ToListAsync(), KeyboardRules.IsKeyboardRule);
    }

    [Fact]
    public async Task Focus_not_obscured_is_checked_only_for_WCAG_2_2()
    {
        var (_, findings, _) = await WalkAsync("/keyboard/sticky", settings => settings.WcagVersion = "2.1");
        Assert.DoesNotContain(findings, f => f.RuleId == KeyboardRules.FocusObscured);
    }

    /// <summary>Scans one page with keyboard checks on; returns its walk, its keyboard findings and whether it has a screenshot.</summary>
    private async Task<(KeyboardWalk Walk, List<ScanIssue> Findings, string? Screenshot)> WalkAsync(
        string path, Action<ScanSettings>? configure = null)
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(
            db,
            Site.Url(path),
            settings =>
            {
                settings.KeyboardChecks = true;
                configure?.Invoke(settings);
            },
            ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        db.ChangeTracker.Clear();
        var page = await db.ScanPages.AsNoTracking().SingleAsync(p => p.ScanId == scan.Id);
        Assert.Equal(ScanPageStatus.Completed, page.Status);
        var keyboard = await db.ScanPageKeyboards.AsNoTracking().SingleAsync(k => k.PageId == page.Id);
        var findings = await db.ScanIssues.AsNoTracking()
            .Where(i => i.PageId == page.Id && i.RuleId.StartsWith(KeyboardRules.Prefix))
            .OrderBy(i => i.Id)
            .ToListAsync();
        foreach (var finding in findings)
        {
            output.WriteLine($"{finding.RuleId} {finding.Kind} {finding.Selector}");
        }

        output.WriteLine($"{path}: {keyboard.Data.Stops.Count} stops, {keyboard.Data.End}, {keyboard.Data.DurationMs} ms");
        return (keyboard.Data, findings, keyboard.ScreenshotPath);
    }
}
