using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Rules;

public class WcagCatalogTests
{
    [Fact]
    public void Wcag_2_2_has_31_level_a_and_24_level_aa_criteria()
    {
        var criteria = WcagCatalog.For("2.2", "AA").ToList();
        Assert.Equal(31, criteria.Count(c => c.Level == "A"));
        Assert.Equal(24, criteria.Count(c => c.Level == "AA"));
        Assert.DoesNotContain(criteria, c => c.Number == "4.1.1");
        Assert.Equal(86, WcagCatalog.All.Count(c => c.AppliesTo("2.2", "AAA")));
    }

    [Fact]
    public void Wcag_2_1_leaves_out_the_2_2_criteria_and_keeps_parsing()
    {
        var criteria = WcagCatalog.For("2.1", "AA").Select(c => c.Number).ToList();
        Assert.Equal(50, criteria.Count);
        Assert.Contains("4.1.1", criteria);
        Assert.Contains("1.4.10", criteria);
        Assert.DoesNotContain("2.5.8", criteria);
        Assert.DoesNotContain("2.4.11", criteria);
        Assert.DoesNotContain("3.2.6", criteria);
    }

    [Fact]
    public void Level_a_leaves_out_level_aa()
    {
        var criteria = WcagCatalog.For("2.2", "A").ToList();
        Assert.Equal(31, criteria.Count);
        Assert.All(criteria, c => Assert.Equal("A", c.Level));
    }

    [Fact]
    public void Every_criterion_has_a_unique_number_and_a_name_in_every_language()
    {
        Assert.Equal(WcagCatalog.All.Count, WcagCatalog.All.Select(c => c.Number).Distinct().Count());
        foreach (var criterion in WcagCatalog.All)
        {
            foreach (var language in Eqlio.Core.Localization.InterfaceLanguages.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(criterion.Name(language)), $"{criterion.Number} has no {language} name");
            }

            Assert.Contains(criterion.Level, WcagCatalog.Levels);
            Assert.Contains(criterion.Version, WcagCatalog.Versions);
        }
    }

    [Theory]
    [InlineData("wcag111", "1.1.1")]
    [InlineData("wcag1412", "1.4.12")]
    [InlineData("wcag258", "2.5.8")]
    [InlineData("wcag2411", "2.4.11")]
    public void Engine_tags_name_criteria(string tag, string number)
    {
        Assert.True(WcagCatalog.IsCriterionTag(tag));
        Assert.Equal(number, WcagCatalog.FromTag(tag)?.Number);
    }

    [Theory]
    [InlineData("wcag2a")]
    [InlineData("wcag21aa")]
    [InlineData("wcag2a-obsolete")]
    [InlineData("best-practice")]
    public void Level_and_other_tags_are_not_criteria(string tag) => Assert.False(WcagCatalog.IsCriterionTag(tag));

    [Fact]
    public void Criteria_link_to_their_understanding_page()
    {
        Assert.Equal("https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum", WcagCatalog.Find("1.4.3")!.UnderstandingUrl);
        Assert.Equal(
            "https://www.w3.org/WAI/WCAG22/Understanding/error-prevention-legal-financial-data",
            WcagCatalog.Find("3.3.4")!.UnderstandingUrl);
        Assert.Equal("https://www.w3.org/WAI/WCAG22/Understanding/name-role-value", WcagCatalog.Find("4.1.2")!.UnderstandingUrl);
        Assert.Null(WcagCatalog.Find("4.1.1")!.UnderstandingUrl);
    }

    [Fact]
    public void Numbers_sort_numerically() =>
        Assert.True(WcagCatalog.CompareNumbers("1.4.3", "1.4.10") < 0);
}
