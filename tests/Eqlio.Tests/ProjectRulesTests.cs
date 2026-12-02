using Eqlio.Core.Projects;

namespace Eqlio.Tests;

public class ProjectRulesTests
{
    [Theory]
    [InlineData("2.1", "A", new[] { "wcag2a", "wcag21a", "best-practice" })]
    [InlineData("2.1", "AA", new[] { "wcag2a", "wcag21a", "wcag2aa", "wcag21aa", "best-practice" })]
    [InlineData("2.2", "A", new[] { "wcag2a", "wcag21a", "best-practice" })]
    [InlineData("2.2", "AA", new[] { "wcag2a", "wcag21a", "wcag2aa", "wcag21aa", "wcag22aa", "best-practice" })]
    public void Rule_tags_follow_the_wcag_version_and_level(string version, string level, string[] expected) =>
        Assert.Equal(expected, ProjectRules.RuleTags(version, level));
}
