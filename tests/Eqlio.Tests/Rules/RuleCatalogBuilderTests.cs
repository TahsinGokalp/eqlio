using Eqlio.Core.Rules;

namespace Eqlio.Tests.Rules;

public class RuleCatalogBuilderTests
{
    private static EngineRuleInfo Rule(string id, string? impact, params string[] tags) =>
        new(id, impact, Enabled: true, tags, $"Help for {id}", null, null);

    [Fact]
    public void Rules_get_their_criteria_and_kind_from_the_tags()
    {
        var build = RuleCatalogBuilder.Build("9.9.9",
        [
            Rule("image-alt", "critical", "cat.text-alternatives", "wcag2a", "wcag111", "section508"),
            Rule("link-name", "serious", "wcag2a", "wcag412", "wcag244"),
            Rule("region", "moderate", "cat.keyboard", "best-practice"),
        ], DateTimeOffset.UnixEpoch);

        Assert.Empty(build.Problems);
        var rules = build.Catalog.Rules.ToDictionary(r => r.RuleId);
        Assert.Equal(["1.1.1"], rules["image-alt"].Criteria);
        Assert.Equal(["2.4.4", "4.1.2"], rules["link-name"].Criteria);
        Assert.Empty(rules["region"].Criteria);
        Assert.True(rules["region"].BestPractice);
        Assert.All(build.Catalog.Rules, r => Assert.Equal("9.9.9", r.EngineVersion));
    }

    [Fact]
    public void A_newer_engine_with_an_unknown_criterion_or_an_unmapped_rule_is_reported()
    {
        var build = RuleCatalogBuilder.Build("9.9.9",
        [
            Rule("future-rule", "serious", "wcag22aa", "wcag259"),
            Rule("level-only", "serious", "wcag2aa"),
            Rule("section-only", "minor", "section508"),
            Rule("no-impact", null, "best-practice"),
            Rule("old-rule", "minor", "wcag2a-obsolete", "wcag411", "deprecated"),
        ], DateTimeOffset.UnixEpoch);

        Assert.Contains(build.Problems, p => p.Contains("future-rule") && p.Contains("wcag259"));
        Assert.Contains(build.Problems, p => p.Contains("level-only"));
        Assert.Contains(build.Problems, p => p.Contains("section-only"));
        Assert.Contains(build.Problems, p => p.Contains("no-impact"));
        Assert.DoesNotContain(build.Problems, p => p.Contains("old-rule"));
    }

    [Fact]
    public void A_new_rule_for_a_criterion_marked_manual_is_reported()
    {
        var build = RuleCatalogBuilder.Build("9.9.9",
        [
            Rule("multiple-ways", "serious", "wcag2aa", "wcag245"),
        ], DateTimeOffset.UnixEpoch);

        var problems = RuleCatalogBuilder.CheckAutomation(build.Catalog.Rules);
        Assert.Contains(problems, p => p.StartsWith("Criterion 2.4.5 is marked manual", StringComparison.Ordinal));
        // Criteria marked automated or partial that this engine does not cover are reported too.
        Assert.Contains(problems, p => p.StartsWith("Criterion 1.4.3 is marked automated", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("2.2", "AAA", new[] { "color-contrast", "color-contrast-enhanced", "image-alt", "region", "target-size" })]
    [InlineData("2.0", "AAA", new[] { "color-contrast", "color-contrast-enhanced", "image-alt", "region" })]
    [InlineData("2.2", "AA", new[] { "color-contrast", "image-alt", "region", "target-size" })]
    [InlineData("2.1", "AA", new[] { "color-contrast", "image-alt", "region" })]
    [InlineData("2.2", "A", new[] { "image-alt", "region" })]
    [InlineData("2.1", "A", new[] { "image-alt", "region" })]
    public void Rules_are_chosen_by_wcag_version_and_level(string version, string level, string[] expected)
    {
        var build = RuleCatalogBuilder.Build("9.9.9",
        [
            Rule("image-alt", "critical", "wcag2a", "wcag111"),
            Rule("color-contrast", "serious", "wcag2aa", "wcag143"),
            Rule("target-size", "serious", "wcag22aa", "wcag258") with { Enabled = false },
            Rule("color-contrast-enhanced", "serious", "wcag2aaa", "wcag146") with { Enabled = false },
            Rule("region", "moderate", "best-practice"),
            Rule("off-by-default", "minor", "best-practice") with { Enabled = false },
            Rule("p-as-heading", "serious", "wcag2a", "wcag131", "experimental"),
            Rule("duplicate-id", "minor", "wcag2a-obsolete", "wcag411", "deprecated"),
        ], DateTimeOffset.UnixEpoch);

        Assert.Equal(expected, RuleSelection.Select(build.Catalog.Rules, version, level));
    }
}
