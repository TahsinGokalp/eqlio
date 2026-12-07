using Deque.AxeCore.Commons;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>The rule catalog of the bundled engine, and scans that use it.</summary>
[Collection(CrawlCollection.Name)]
public sealed class RuleCatalogScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    /// <summary>
    /// Fails after an engine upgrade until every rule maps to known success criteria and the automation status of
    /// every criterion in <c>WcagCatalog</c> matches the rules.
    /// </summary>
    [Fact]
    public async Task The_bundled_engine_maps_every_rule_and_matches_the_automation_status()
    {
        var build = await fixture.Scanner.GetRuleCatalogAsync();

        Assert.Empty(build.Problems);
        Assert.Empty(RuleCatalogBuilder.CheckAutomation(build.Catalog.Rules));

        var version = typeof(BundledAxeScriptProvider).Assembly.GetName().Version!;
        Assert.StartsWith($"{version.Major}.{version.Minor}.", build.Catalog.EngineVersion, StringComparison.Ordinal);
        Assert.True(build.Catalog.Rules.Count > 50);
        Assert.All(build.Catalog.Rules.Where(r => r.Runnable && !r.BestPractice), rule => Assert.NotEmpty(rule.Criteria));

        var rules = build.Catalog.Rules.ToDictionary(r => r.RuleId);
        Assert.Equal(["2.5.8"], rules["target-size"].Criteria);
        Assert.Equal("critical", rules["image-alt"].Impact);

        var wcag21 = RuleSelection.Select(build.Catalog.Rules, "2.1", "AA");
        var wcag22 = RuleSelection.Select(build.Catalog.Rules, "2.2", "AA");
        Assert.DoesNotContain("target-size", wcag21);
        Assert.Contains("target-size", wcag22);
        Assert.Contains("color-contrast", wcag21);
        Assert.DoesNotContain("color-contrast", RuleSelection.Select(build.Catalog.Rules, "2.2", "A"));
        Assert.DoesNotContain("color-contrast-enhanced", wcag22);

        // Level AAA adds the rules for AAA criteria, Eqlio's own 2.5.5 check among them; AA runs none of them.
        var aaa = RuleSelection.Select(build.Catalog.Rules, "2.2", "AAA");
        string[] aaaOnly = ["color-contrast-enhanced", "identical-links-same-purpose", "meta-refresh-no-exceptions", "layout-target-size-enhanced"];
        Assert.All(aaaOnly, id => Assert.Contains(id, aaa));
        Assert.All(aaaOnly, id => Assert.DoesNotContain(id, wcag22));
        Assert.Superset(wcag22.ToHashSet(), aaa.ToHashSet());
    }

    /// <summary>
    /// Fails after an engine upgrade until the engine's own EN 301 549 clause tags agree with the clause mapping in
    /// <c>En301549</c>.
    /// </summary>
    [Fact]
    public async Task The_bundled_engines_EN_301_549_tags_agree_with_the_clause_mapping()
    {
        var build = await fixture.Scanner.GetRuleCatalogAsync();

        Assert.Empty(Eqlio.Core.Audits.Europe.En301549.CheckEngineTags(build.Catalog.Rules));
        var rules = build.Catalog.Rules.ToDictionary(r => r.RuleId);
        Assert.Contains("EN-9.1.4.3", rules["color-contrast"].Tags);
        Assert.Contains("EN-9.1.1.1", rules["image-alt"].Tags);
        Assert.True(build.Catalog.Rules.Count(r => r.Tags.Contains("EN-301-549")) > 30);
    }

    /// <summary>
    /// Fails after an engine upgrade until every rule a WCAG A, AA or AAA project can run has an English help page in
    /// <c>web/src/help/rules/en</c> (the web tests check the same against the web copy of the engine).
    /// </summary>
    [Fact]
    public async Task Every_wcag_rule_of_the_bundled_engine_has_an_english_help_page()
    {
        var build = await fixture.Scanner.GetRuleCatalogAsync();
        var help = Path.Combine(RepositoryRoot(), "web", "src", "help", "rules", "en");

        var missing = new[] { "2.0", "2.1", "2.2" }
            .SelectMany(version => RuleSelection.Select(build.Catalog.Rules, version, "AAA"))
            .Distinct()
            .Where(id => !build.Catalog.Rules.Single(r => r.RuleId == id).BestPractice)
            .Where(id => !File.Exists(Path.Combine(help, $"{id}.md")))
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Empty(missing);
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Eqlio.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found.");
    }

    [Fact]
    public async Task Issues_link_to_the_stored_catalog_and_undecided_results_need_review()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/rules"), mode: ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var stored = await db.Scans.AsNoTracking().SingleAsync(s => s.Id == scan.Id);
        Assert.Equal(ScanStatus.Completed, stored.Status);
        Assert.NotNull(await db.RuleCatalogs.AsNoTracking().SingleOrDefaultAsync(c => c.EngineVersion == stored.EngineVersion));

        var issues = await db.ScanIssues.AsNoTracking().Include(i => i.EngineRule).Where(i => i.ScanId == scan.Id).ToListAsync();
        Assert.All(issues, issue => Assert.Equal(issue.RuleId, issue.EngineRule?.RuleId));
        Assert.All(issues, issue => Assert.Empty(issue.Tags));

        var imageAlt = Assert.Single(issues, i => i.RuleId == "image-alt");
        Assert.Equal(ScanIssueKind.Violation, imageAlt.Kind);
        Assert.Equal(["1.1.1"], imageAlt.EngineRule!.Criteria);

        var targets = issues.Where(i => i.RuleId == "target-size" && i.Kind == ScanIssueKind.Violation).ToList();
        Assert.NotEmpty(targets);
        Assert.All(targets, target => Assert.Equal(["2.5.8"], target.EngineRule!.Criteria));

        Assert.Contains(issues, i => i.RuleId == "color-contrast" && i.Kind == ScanIssueKind.NeedsReview);
    }

    [Fact]
    public async Task Wcag_2_1_scans_do_not_run_the_2_2_rules()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/rules"), settings => settings.WcagVersion = "2.1", ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var issues = await db.ScanIssues.AsNoTracking().Where(i => i.ScanId == scan.Id).ToListAsync();
        Assert.Contains(issues, i => i.RuleId == "image-alt");
        Assert.DoesNotContain(issues, i => i.RuleId == "target-size");
    }

    [Fact]
    public async Task Level_aaa_scans_run_the_aaa_rules_whose_findings_leave_the_score()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var aa = await CrawlFixture.QueueScanAsync(db, Site.Url("/aaa"), settings => settings.LayoutChecks = true, ScanMode.Page);
        var aaa = await CrawlFixture.QueueScanAsync(db, Site.Url("/aaa"), settings =>
        {
            settings.LayoutChecks = true;
            settings.WcagLevel = "AAA";
        }, ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(aa.Id, CancellationToken.None);
        await fixture.Runner(db, output).RunAsync(aaa.Id, CancellationToken.None);

        var aaIssues = await db.ScanIssues.AsNoTracking().Where(i => i.ScanId == aa.Id).ToListAsync();
        Assert.DoesNotContain(aaIssues, i => i.RuleId is "color-contrast-enhanced" or "layout-target-size-enhanced");
        Assert.DoesNotContain(aaIssues, i => i.Kind == ScanIssueKind.Violation && i.RuleId is "color-contrast" or "target-size" or "layout-target-size");

        var aaaIssues = await db.ScanIssues.AsNoTracking().Where(i => i.ScanId == aaa.Id).ToListAsync();
        Assert.Contains(aaaIssues, i => i.RuleId == "color-contrast-enhanced" && i.Kind == ScanIssueKind.Violation);
        var target = Assert.Single(aaaIssues, i => i.RuleId == "layout-target-size-enhanced");
        Assert.Equal(ScanIssueKind.Violation, target.Kind);
        Assert.Contains("button", target.Selector);

        var scores = await Eqlio.Core.Scoring.ScoreQuery.ForScansAsync(db, [aa.Id, aaa.Id], CancellationToken.None);
        Assert.Equal(scores[aa.Id].Value, scores[aaa.Id].Value);
        Assert.Equal(scores[aa.Id].Issues, scores[aaa.Id].Issues);
        Assert.Equal(0, scores[aa.Id].AaaIssues);
        Assert.Equal(2, scores[aaa.Id].AaaIssues);
    }

    [Fact]
    public async Task Level_a_scans_do_not_run_level_aa_rules()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/rules"), settings => settings.WcagLevel = "A", ScanMode.Page);

        await fixture.Runner(db, output).RunAsync(scan.Id, CancellationToken.None);

        var issues = await db.ScanIssues.AsNoTracking().Where(i => i.ScanId == scan.Id).ToListAsync();
        Assert.Contains(issues, i => i.RuleId == "image-alt");
        Assert.DoesNotContain(issues, i => i.RuleId is "target-size" or "color-contrast");
    }
}
