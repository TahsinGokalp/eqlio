using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>The layout checks against pages with known problems, and pages without, in a real browser.</summary>
[Collection(CrawlCollection.Name)]
public sealed class LayoutScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    [Fact]
    public async Task A_page_done_well_gets_no_layout_findings()
    {
        var (_, findings) = await ScanAsync("/layout/good");
        Assert.DoesNotContain(findings, f => LayoutRules.IsLayoutRule(f.RuleId));
    }

    [Fact]
    public async Task A_wide_data_table_is_not_a_reflow_failure()
    {
        var (_, findings) = await ScanAsync("/layout/table");
        Assert.DoesNotContain(findings, f => f.RuleId == LayoutRules.Reflow);
    }

    [Fact]
    public async Task A_fixed_width_fails_reflow_with_a_screenshot_before_and_after()
    {
        var (_, findings) = await ScanAsync("/layout/reflow");

        var wide = Assert.Single(findings, f => f.RuleId == LayoutRules.Reflow);
        Assert.Equal(ScanIssueKind.Violation, wide.Kind);
        Assert.Contains("class=\"wide\"", wide.Html);
        AssertCriterion(wide, "1.4.10");
        AssertBeforeAndAfter(wide);
        Assert.DoesNotContain(findings, f => f.RuleId is LayoutRules.TextSpacing or LayoutRules.ResizeText);
    }

    [Fact]
    public async Task Text_cut_off_by_wider_spacing_fails()
    {
        var (_, findings) = await ScanAsync("/layout/spacing");

        var card = Assert.Single(findings, f => f.RuleId == LayoutRules.TextSpacing);
        Assert.Equal(ScanIssueKind.Violation, card.Kind);
        Assert.Contains("class=\"card\"", card.Html);
        AssertCriterion(card, "1.4.12");
        AssertBeforeAndAfter(card);
        Assert.DoesNotContain(findings, f => f.RuleId is LayoutRules.Reflow or LayoutRules.ResizeText);
    }

    [Fact]
    public async Task Text_cut_off_at_200_percent_zoom_fails()
    {
        var (_, findings) = await ScanAsync("/layout/zoom");

        var teaser = Assert.Single(findings, f => f.RuleId == LayoutRules.ResizeText);
        Assert.Equal(ScanIssueKind.Violation, teaser.Kind);
        Assert.Contains("class=\"teaser\"", teaser.Html);
        AssertCriterion(teaser, "1.4.4");
        AssertBeforeAndAfter(teaser);
        Assert.DoesNotContain(findings, f => f.RuleId == LayoutRules.TextSpacing);
    }

    [Fact]
    public async Task What_may_be_meant_so_is_left_for_review()
    {
        var (_, findings) = await ScanAsync("/layout/review");

        // A title shortened with an ellipsis at 200 %, and an image too wide for 320 pixels.
        var title = Assert.Single(findings, f => f.RuleId == LayoutRules.ResizeText);
        Assert.Equal(ScanIssueKind.NeedsReview, title.Kind);
        Assert.Contains("class=\"title\"", title.Html);
        var image = Assert.Single(findings, f => f.RuleId == LayoutRules.Reflow && f.Html!.StartsWith("<img"));
        Assert.Equal(ScanIssueKind.NeedsReview, image.Kind);
        Assert.DoesNotContain(findings, f => LayoutRules.IsLayoutRule(f.RuleId) && f.Kind == ScanIssueKind.Violation);
    }

    [Fact]
    public async Task Small_targets_fail_once_each_with_the_rule_engine_judging_its_own()
    {
        var (_, findings) = await ScanAsync("/layout/targets");

        var engine = findings.Where(f => f.RuleId == LayoutRules.EngineTargetSize).ToList();
        var own = findings.Where(f => f.RuleId == LayoutRules.TargetSize).ToList();

        // The links are the rule engine's; the clickable boxes, which it does not judge, are Eqlio's.
        Assert.NotEmpty(engine);
        Assert.All(engine, f => Assert.StartsWith("<a", f.Html));
        Assert.Equal(2, own.Count);
        Assert.All(own, f => Assert.Equal(ScanIssueKind.Violation, f.Kind));
        Assert.All(own, f => Assert.Contains("class=\"icon\"", f.Html));
        Assert.Empty(own.Select(f => f.Selector).Intersect(engine.Select(f => f.Selector)));
        Assert.All(own, f => AssertCriterion(f, "2.5.8"));
        Assert.All(own, f => Assert.NotNull(f.ScreenshotPath));
    }

    [Fact]
    public async Task Layout_checks_switched_off_or_in_WCAG_2_1_leave_out_their_rules()
    {
        var (scan, findings) = await ScanAsync("/layout/reflow", settings => settings.LayoutChecks = false);
        Assert.DoesNotContain(findings, f => LayoutRules.IsLayoutRule(f.RuleId));

        await using var db = await fixture.NewDatabaseAsync();
        Assert.Equal(0, await db.ScanIssues.CountAsync(i => i.ScanId == scan && i.RuleId.StartsWith(LayoutRules.Prefix)));

        // Target size is a WCAG 2.2 criterion.
        var (_, older) = await ScanAsync("/layout/targets", settings => settings.WcagVersion = "2.1");
        Assert.DoesNotContain(older, f => f.RuleId == LayoutRules.TargetSize);
    }

    private static void AssertCriterion(ScanIssue finding, string criterion)
    {
        Assert.NotNull(finding.EngineRule);
        Assert.Equal([criterion], finding.EngineRule.Criteria);
    }

    private static void AssertBeforeAndAfter(ScanIssue finding)
    {
        Assert.NotNull(finding.ScreenshotPath);
        Assert.NotNull(finding.BeforeScreenshotPath);
        Assert.NotEqual(finding.ScreenshotPath, finding.BeforeScreenshotPath);
    }

    /// <summary>Scans one page with layout checks on; returns the scan and the page's findings with their rules.</summary>
    private async Task<(Guid Scan, List<ScanIssue> Findings)> ScanAsync(string path, Action<ScanSettings>? configure = null)
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(
            db,
            Site.Url(path),
            settings =>
            {
                settings.LayoutChecks = true;
                configure?.Invoke(settings);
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
            output.WriteLine($"{finding.RuleId} {finding.Kind} {finding.Selector} {finding.ScreenshotPath} {finding.BeforeScreenshotPath}");
        }

        return (scan.Id, findings);
    }
}
