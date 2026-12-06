using Eqlio.Core.Issues;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Issues;

/// <summary>The priority formula, as <c>docs/issue-priority.md</c> describes it.</summary>
public sealed class IssuePriorityTests
{
    private static IssuePriorityResult Compute(
        string impact, int pages, int checkedPages, string[]? criteria = null, bool important = false) =>
        IssuePriority.Compute(new IssuePriorityInput(impact, pages, checkedPages, criteria ?? ["1.1.1"], important));

    [Fact]
    public void A_critical_issue_in_a_shared_header_comes_before_the_same_issue_on_one_page()
    {
        var header = Compute("critical", 10, 10);
        var single = Compute("critical", 1, 10);

        Assert.True(header.Score > single.Score);
        Assert.True(header.Shared);
        Assert.False(single.Shared);
    }

    [Theory]
    // severity × (1 + 4 × share + 2 if shared) × level × (1 + 0.1 × groups) × important
    // 1.1.1 is level A (1.3) and affects three groups (1.3).
    [InlineData("critical", 10, 10, false, 118)] // 10 × 7 × 1.3 × 1.3 = 118.3
    [InlineData("critical", 1, 10, false, 24)]   // 10 × 1.4 × 1.3 × 1.3 = 23.66
    [InlineData("serious", 5, 10, false, 51)]    // 6 × 5 × 1.3 × 1.3 = 50.7
    [InlineData("minor", 1, 1, false, 8)]        // 1 × 5 × 1.3 × 1.3 = 8.45
    [InlineData("minor", 1, 1, true, 13)]        // × 1.5 = 12.675
    [InlineData("unknown", 1, 1, false, 8)]      // an unknown impact counts as minor
    public void The_numbers_follow_the_documented_formula(string impact, int pages, int checkedPages, bool important, int expected)
    {
        Assert.Equal(expected, Compute(impact, pages, checkedPages, important: important).Value);
    }

    [Fact]
    public void Level_A_comes_before_level_AA_and_a_best_practice_last()
    {
        // 2.1.1 (A) and 2.4.7 (AA) affect two and three groups; 1.4.4 (AA) and 2.5.8 (AA) one each, like 2.1.4 (A).
        var levelA = Compute("serious", 1, 1, ["2.1.4"]);
        var levelAA = Compute("serious", 1, 1, ["1.4.4"]);
        var bestPractice = Compute("serious", 1, 1, []);

        Assert.Equal("A", levelA.Level);
        Assert.Equal("AA", levelAA.Level);
        Assert.Null(bestPractice.Level);
        Assert.True(levelA.Score > levelAA.Score);
        Assert.True(levelAA.Score > bestPractice.Score);
        Assert.Empty(bestPractice.Groups);
    }

    [Fact]
    public void The_lowest_level_and_every_group_of_the_criteria_count()
    {
        var result = Compute("moderate", 1, 1, ["1.4.3", "4.1.2"]);

        Assert.Equal("A", result.Level);
        Assert.Equal(["blind", "lowVision", "colour", "motor"], result.Groups);
    }

    [Fact]
    public void More_groups_and_an_important_page_raise_the_priority()
    {
        Assert.True(Compute("serious", 1, 1, ["2.1.1"]).Score > Compute("serious", 1, 1, ["2.1.4"]).Score);
        Assert.True(Compute("serious", 1, 5, important: true).Score > Compute("serious", 1, 5).Score);
    }

    [Fact]
    public void Unknown_criteria_and_odd_page_counts_do_not_break_it()
    {
        var result = IssuePriority.Compute(new IssuePriorityInput(null, 3, 0, ["9.9.9"], false));

        Assert.Equal(3, result.CheckedPages);
        Assert.Null(result.Level);
        Assert.Equal("minor", result.Impact);

        var recorded = IssuePriority.Compute(new IssuePriorityInput("serious", 0, 0, ["1.4.3"], false));
        Assert.Equal(0, recorded.Pages);
        Assert.False(recorded.Shared);
    }

    [Fact]
    public void The_same_issues_always_give_the_same_order()
    {
        var inputs = Enumerable.Range(0, 200)
            .Select(n => new IssuePriorityInput(
                IssueQueryImpacts[n % 4],
                1 + (n * 7 % 13),
                13,
                [WcagCatalog.All[n % WcagCatalog.All.Count].Number],
                n % 5 == 0))
            .ToList();

        static List<int> Order(IEnumerable<(IssuePriorityInput Input, int Index)> items) =>
            [.. items.OrderByDescending(i => IssuePriority.Compute(i.Input).Score).ThenBy(i => i.Index).Select(i => i.Index)];

        var indexed = inputs.Select((input, index) => (input, index)).ToList();
        var first = Order(indexed);
        var shuffled = indexed.OrderBy(i => (i.index * 7919) % 211).ToList();

        Assert.Equal(first, Order(shuffled));
        Assert.Equal(first, Order(indexed));
    }

    [Fact]
    public void Every_success_criterion_has_user_groups()
    {
        foreach (var criterion in WcagCatalog.All)
        {
            Assert.True(UserGroups.ByCriterion.TryGetValue(criterion.Number, out var groups), criterion.Number);
            Assert.NotEmpty(groups);
            Assert.All(groups, group => Assert.Contains(group, UserGroups.All));
        }

        Assert.Equal(WcagCatalog.All.Count, UserGroups.ByCriterion.Count);
    }

    [Theory]
    [InlineData("/checkout/*", "https://example.com/checkout/pay?step=2", true)]
    [InlineData("/checkout/*", "https://example.com/checkout", false)]
    [InlineData("/", "https://example.com/", true)]
    [InlineData("/", "https://example.com/about", false)]
    [InlineData("/*login*", "https://example.com/en/login", true)]
    [InlineData("/a.b", "https://example.com/axb", false)]
    public void Important_page_patterns_match_the_path_and_query(string pattern, string url, bool expected)
    {
        Assert.Equal(expected, new ImportantPages([pattern]).IsMatch(url));
    }

    [Fact]
    public void Without_patterns_no_page_is_important()
    {
        var none = new ImportantPages([]);

        Assert.False(none.Any);
        Assert.False(none.IsMatch("https://example.com/"));
        Assert.False(new ImportantPages(["/"]).IsMatch(null));
    }

    private static readonly string[] IssueQueryImpacts = ["critical", "serious", "moderate", "minor"];
}
