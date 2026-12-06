using System.Diagnostics;
using Eqlio.Core.Projects;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Eqlio.Scanner.Modes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>The extra modes against pages with known problems in them, in a real browser.</summary>
[Collection(CrawlCollection.Name)]
public sealed class ModeScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task Contrast_that_breaks_only_in_the_dark_scheme_is_found_in_the_dark_mode()
    {
        var (page, findings) = await ScanAsync("/modes/dark", [ProjectRules.DarkMode]);

        Assert.Null(page.SkippedModes);
        var contrast = findings.Where(f => f.RuleId == "color-contrast").ToList();
        var note = Assert.Single(contrast, f => f.Html!.Contains("class=\"note\""));
        Assert.Equal([ProjectRules.DarkMode], note.Modes);
        Assert.Equal(ScanIssueKind.Violation, note.Kind);
        Assert.NotNull(note.ScreenshotPath);

        // Failing in both schemes, the hint is one finding with both modes.
        var hint = Assert.Single(contrast, f => f.Html!.Contains("class=\"hint\""));
        Assert.Equal([ProjectRules.DefaultMode, ProjectRules.DarkMode], hint.Modes);
    }

    [Fact]
    public async Task Without_the_dark_mode_the_dark_contrast_problem_is_not_found()
    {
        var (_, findings) = await ScanAsync("/modes/dark", []);
        Assert.DoesNotContain(findings, f => f.Html!.Contains("class=\"note\""));
        Assert.All(findings, f => Assert.Equal([ProjectRules.DefaultMode], f.Modes));
    }

    [Fact]
    public async Task A_page_without_a_dark_scheme_skips_the_dark_mode()
    {
        var (page, findings) = await ScanAsync("/modes/plain", [ProjectRules.DarkMode]);

        Assert.Equal([ProjectRules.DarkMode], page.SkippedModes);
        Assert.DoesNotContain(findings, f => f.Modes.Contains(ProjectRules.DarkMode));
    }

    [Fact]
    public async Task Skipping_the_dark_mode_takes_almost_no_time()
    {
        await using var slot = await fixture.Scanner.OpenSlotAsync();
        var page = await slot.OpenLivePageAsync(ScanViewport.Desktop);
        try
        {
            await page.GotoAsync(Site.Url("/modes/plain"));
            var plan = new ModePlan([ProjectRules.DarkMode], ["color-contrast"], new HashSet<string>());
            var clock = Stopwatch.StartNew();
            var result = await new ModeChecker(page, ScanViewport.Desktop, fixture.Scanner.Options, plan, NullLogger.Instance)
                .CheckAsync([], CancellationToken.None);
            clock.Stop();
            output.WriteLine($"Dark mode skipped in {result.DurationsMs[ProjectRules.DarkMode]} ms, {clock.ElapsedMilliseconds} ms in all");

            Assert.Equal([ProjectRules.DarkMode], result.Skipped);
            Assert.Empty(result.Issues);
            // Comparing the colours only: no rule engine run, no screenshots.
            Assert.True(result.DurationsMs[ProjectRules.DarkMode] < 1000, $"{result.DurationsMs[ProjectRules.DarkMode]} ms");
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    [Fact]
    public async Task Motion_that_ignores_the_reduced_motion_preference_is_left_for_review()
    {
        var (page, findings) = await ScanAsync("/modes/motion", [ProjectRules.ReducedMotionMode]);

        Assert.Null(page.SkippedModes);
        var motion = findings.Where(f => f.RuleId == ModeRules.ReducedMotion).ToList();
        Assert.Contains(motion, f => f.Html!.Contains("class=\"spinner\""));
        Assert.Contains(motion, f => f.Html!.Contains("class=\"ticker\""));
        Assert.DoesNotContain(motion, f => f.Html!.Contains("class=\"pulse\""));
        Assert.All(motion, f =>
        {
            Assert.Equal(ScanIssueKind.NeedsReview, f.Kind);
            Assert.Equal([ProjectRules.ReducedMotionMode], f.Modes);
            Assert.NotNull(f.EngineRule);
            Assert.Equal(["2.2.2", "2.3.3"], f.EngineRule.Criteria);
        });
    }

    [Fact]
    public async Task What_forced_colours_take_away_is_left_for_review_with_a_screenshot()
    {
        var (_, findings) = await ScanAsync("/modes/forced", [ProjectRules.ForcedColorsMode], keyboard: true);

        var lost = findings.Where(f => f.RuleId == ModeRules.ForcedColorsVisibility).ToList();
        Assert.Contains(lost, f => f.Html!.Contains("class=\"filled\""));
        Assert.Contains(lost, f => f.Html!.Contains("class=\"icon\""));
        Assert.DoesNotContain(lost, f => f.Html!.Contains("class=\"framed\""));

        var focus = Assert.Single(findings, f => f.RuleId == KeyboardRules.FocusVisible);
        Assert.Contains("class=\"shadow\"", focus.Html);
        Assert.Equal([ProjectRules.ForcedColorsMode], focus.Modes);

        Assert.All([.. lost, focus], f =>
        {
            Assert.Equal(ScanIssueKind.NeedsReview, f.Kind);
            Assert.Equal([ProjectRules.ForcedColorsMode], f.Modes);
            Assert.NotNull(f.ScreenshotPath);
        });
    }

    [Fact]
    public async Task Without_extra_modes_their_rules_do_not_run()
    {
        var (_, findings) = await ScanAsync("/modes/motion", []);
        Assert.DoesNotContain(findings, f => ModeRules.IsModeRule(f.RuleId));
    }

    /// <summary>Scans one page in the given modes; returns the page and its findings with their rules.</summary>
    private async Task<(ScanPage Page, List<ScanIssue> Findings)> ScanAsync(string path, List<string> modes, bool keyboard = false)
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(
            db,
            Site.Url(path),
            settings =>
            {
                settings.Modes = modes;
                settings.KeyboardChecks = keyboard;
            },
            ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        db.ChangeTracker.Clear();
        var page = await db.ScanPages.AsNoTracking().SingleAsync(p => p.ScanId == scan.Id);
        Assert.Equal(ScanPageStatus.Completed, page.Status);
        var findings = await db.ScanIssues.AsNoTracking()
            .Include(i => i.EngineRule)
            .Where(i => i.PageId == page.Id)
            .OrderBy(i => i.Id)
            .ToListAsync();
        foreach (var finding in findings)
        {
            output.WriteLine($"{finding.RuleId} {finding.Kind} [{string.Join(",", finding.Modes)}] {finding.Selector} {finding.ScreenshotPath}");
        }

        return (page, findings);
    }
}
