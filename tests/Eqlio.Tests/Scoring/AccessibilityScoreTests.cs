using Eqlio.Core.Scoring;

namespace Eqlio.Tests.Scoring;

public sealed class AccessibilityScoreTests
{
    [Fact]
    public void Pages_without_issues_score_100()
    {
        Assert.Equal(100, AccessibilityScore.Compute(1, []));
        Assert.Equal(100, AccessibilityScore.Compute(250, []));
    }

    [Fact]
    public void No_score_without_checked_pages()
    {
        Assert.Null(AccessibilityScore.Compute(0, []));
        Assert.Null(AccessibilityScore.Compute(0, [new ScoredIssue("critical", 1)]));
    }

    [Theory]
    [InlineData("critical", 37)]
    [InlineData("serious", 50)]
    [InlineData("moderate", 66)]
    [InlineData("minor", 85)]
    public void One_issue_on_every_page_lowers_the_score_by_its_severity(string impact, int expected) =>
        Assert.Equal(expected, AccessibilityScore.Compute(4, [new ScoredIssue(impact, 4)]));

    [Fact]
    public void A_page_with_only_critical_issues_scores_clearly_low()
    {
        Assert.Equal(37, AccessibilityScore.Compute(1, [new ScoredIssue("critical", 1)]));
        Assert.Equal(23, AccessibilityScore.Compute(1, [new ScoredIssue("critical", 1), new ScoredIssue("critical", 1)]));
        Assert.Equal(16, AccessibilityScore.Compute(1, [.. Enumerable.Repeat(new ScoredIssue("critical", 1), 3)]));
    }

    [Fact]
    public void The_share_of_affected_pages_counts()
    {
        // A critical issue on one page of ten weighs as much as one minor issue on every page.
        Assert.Equal(85, AccessibilityScore.Compute(10, [new ScoredIssue("critical", 1)]));
        Assert.Equal(50, AccessibilityScore.Compute(10, [new ScoredIssue("critical", 6)]));
        Assert.Equal(37, AccessibilityScore.Compute(10, [new ScoredIssue("critical", 10)]));

        // More pages affected never raise the score.
        var scores = Enumerable.Range(0, 11).Select(pages => AccessibilityScore.Compute(10, [new ScoredIssue("serious", pages)])!.Value).ToList();
        Assert.Equal(scores.OrderDescending(), scores);
    }

    [Fact]
    public void Any_counted_issue_keeps_the_score_below_100()
    {
        Assert.Equal(99, AccessibilityScore.Compute(10_000, [new ScoredIssue("minor", 1)]));
    }

    [Fact]
    public void Issues_without_affected_pages_do_not_count_and_more_pages_than_checked_count_as_all()
    {
        Assert.Equal(100, AccessibilityScore.Compute(3, [new ScoredIssue("critical", 0)]));
        Assert.Equal(AccessibilityScore.Compute(3, [new ScoredIssue("critical", 3)]), AccessibilityScore.Compute(3, [new ScoredIssue("critical", 9)]));
    }

    [Fact]
    public void Unknown_severities_count_as_minor()
    {
        Assert.Equal(AccessibilityScore.Compute(2, [new ScoredIssue("minor", 1)]), AccessibilityScore.Compute(2, [new ScoredIssue(null, 1)]));
        Assert.Equal(AccessibilityScore.Compute(2, [new ScoredIssue("minor", 1)]), AccessibilityScore.Compute(2, [new ScoredIssue("other", 1)]));
        Assert.Equal(AccessibilityScore.Compute(2, [new ScoredIssue("critical", 1)]), AccessibilityScore.Compute(2, [new ScoredIssue("CRITICAL", 1)]));
    }

    [Fact]
    public void The_same_inputs_give_the_same_score_in_any_order()
    {
        var random = new Random(14);
        var impacts = new[] { "critical", "serious", "moderate", "minor" };
        var issues = Enumerable.Range(0, 200).Select(_ => new ScoredIssue(impacts[random.Next(4)], random.Next(1, 38))).ToList();

        var expected = AccessibilityScore.Compute(37, issues);
        for (var i = 0; i < 20; i++)
        {
            var shuffled = issues.OrderBy(_ => random.Next()).ToList();
            Assert.Equal(expected, AccessibilityScore.Compute(37, shuffled));
            Assert.Equal(AccessibilityScore.Load(37, issues), AccessibilityScore.Load(37, shuffled));
        }
    }

    [Fact]
    public void The_documented_formula_is_version_1()
    {
        // docs/score.md describes this version and these numbers; change them together and raise the version.
        Assert.Equal(1, AccessibilityScore.Version);
        Assert.Equal(6, AccessibilityScore.HalfScoreLoad);
        Assert.Equal([10d, 6, 3, 1], new[] { "critical", "serious", "moderate", "minor" }.Select(AccessibilityScore.Weight));
        Assert.Equal(50, AccessibilityScore.Compute(1, [new ScoredIssue("serious", 1)]));
    }
}
