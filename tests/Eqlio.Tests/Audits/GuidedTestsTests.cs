using Eqlio.Core.Audits;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Audits;

/// <summary>The guided tests' content and how their answers add up to results per criterion.</summary>
public sealed class GuidedTestsTests
{
    private static GuidedTest Test(string id) => GuidedTestCatalog.Current.Find(id)!;

    private static AuditGuidedAnswer Answer(string test, string step, GuidedAnswer answer, string item = "") =>
        new() { Test = test, PageUrl = "https://example.com/", Step = step, Item = item, Answer = answer };

    private static readonly PageInventory TwoImages = new()
    {
        Images =
        [
            new InventoryImage("#a", "img", "/a.png", "A", "A", false, false, null),
            new InventoryImage("#b", "img", "/b.png", "", null, true, false, null),
        ],
    };

    [Fact]
    public void The_five_tests_load_with_known_criteria()
    {
        Assert.Equal(["keyboard", "forms", "images", "headings", "media"], GuidedTestCatalog.Current.Tests.Select(t => t.Id).ToList());
        Assert.All(
            GuidedTestCatalog.Current.Tests.SelectMany(t => t.Steps).SelectMany(s => s.AllCriteria),
            number => Assert.NotNull(WcagCatalog.Find(number)));
        Assert.Equal(["2.1.1", "2.1.2", "2.1.4", "2.4.1", "2.4.3", "2.4.7", "2.4.11", "3.2.1"], Test("keyboard").Criteria);
        Assert.Contains("1.1.1", Test("images").Criteria);
        Assert.Contains("1.2.2", Test("media").Criteria);
        Assert.Contains("3.3.1", Test("forms").Criteria);
        Assert.Contains("2.4.6", Test("headings").Criteria);
    }

    [Fact]
    public void A_test_with_a_precondition_that_checks_criteria_is_refused()
    {
        var catalog = new GuidedTestCatalog(1, [new GuidedTest("x", [new GuidedStep("a", GuidedStepKind.Precondition, ["1.1.1"])])]);
        Assert.Throws<InvalidOperationException>(() => GuidedTestCatalog.Validate(catalog));
        var unknown = new GuidedTestCatalog(1, [new GuidedTest("x", [new GuidedStep("a", Criteria: ["9.9.9"])])]);
        Assert.Throws<InvalidOperationException>(() => GuidedTestCatalog.Validate(unknown));
    }

    [Fact]
    public void Answering_every_step_yes_passes_the_criteria_checked_as_a_whole_only()
    {
        var keyboard = Test("keyboard");
        var answers = keyboard.Steps.Select(s => Answer("keyboard", s.Id, GuidedAnswer.Yes)).ToList();
        var evaluation = GuidedEvaluation.Evaluate(keyboard, answers, null);
        Assert.True(evaluation.Complete);
        Assert.Equal(keyboard.Steps.Count, evaluation.Answered);
        Assert.All(evaluation.Criteria.Values, outcome => Assert.Equal(AuditOutcome.Pass, outcome));

        // The image test checks only part of 1.1.1: it can fail it, not pass it.
        var images = Test("images");
        evaluation = GuidedEvaluation.Evaluate(images, [.. images.Steps.Select(s => Answer("images", s.Id, GuidedAnswer.Yes))], null);
        Assert.Equal(AuditOutcome.NotChecked, evaluation.Criteria["1.1.1"]);
        Assert.Equal(AuditOutcome.Pass, evaluation.Criteria["1.4.5"]);
    }

    [Fact]
    public void A_no_fails_the_step_s_criteria_and_open_steps_leave_them_not_checked()
    {
        var keyboard = Test("keyboard");
        var evaluation = GuidedEvaluation.Evaluate(keyboard, [Answer("keyboard", "trap", GuidedAnswer.No)], null);
        Assert.Equal(AuditOutcome.Fail, evaluation.Criteria["2.1.2"]);
        Assert.Equal(AuditOutcome.NotChecked, evaluation.Criteria["2.1.1"]);
        Assert.Equal("skipLink", evaluation.NextStep);
        Assert.Equal(1, evaluation.Answered);
        Assert.False(evaluation.Complete);

        evaluation = GuidedEvaluation.Evaluate(keyboard, [Answer("keyboard", "shortcuts", GuidedAnswer.NotApplicable)], null);
        Assert.Equal(AuditOutcome.NotApplicable, evaluation.Criteria["2.1.4"]);
    }

    [Fact]
    public void A_precondition_answered_no_skips_the_rest_and_makes_its_criteria_not_applicable()
    {
        var media = Test("media");
        var answers = new[] { "autoplay", "moving", "flashing" }.Select(s => Answer("media", s, GuidedAnswer.Yes))
            .Append(Answer("media", "hasMedia", GuidedAnswer.No))
            .ToList();
        var evaluation = GuidedEvaluation.Evaluate(media, answers, null);
        Assert.True(evaluation.Complete);
        Assert.Equal(GuidedStepStatus.Skipped, evaluation.Steps["captions"]);
        Assert.Equal(AuditOutcome.Pass, evaluation.Criteria["1.4.2"]);
        Assert.Equal(AuditOutcome.NotApplicable, evaluation.Criteria["1.2.2"]);
        Assert.Equal(AuditOutcome.NotApplicable, evaluation.Criteria["1.2.5"]);
        // Only partly checked by the test, so not decided by it either way.
        Assert.Equal(AuditOutcome.NotChecked, evaluation.Criteria["2.1.1"]);
    }

    [Fact]
    public void A_listed_step_is_answered_item_by_item_and_one_item_answered_no_fails_it()
    {
        var images = Test("images");
        var answers = new List<AuditGuidedAnswer> { Answer("images", "hasImages", GuidedAnswer.Yes), Answer("images", "alt", GuidedAnswer.Yes, "#a") };
        Assert.Equal(GuidedStepStatus.Open, GuidedEvaluation.Evaluate(images, answers, TwoImages).Steps["alt"]);

        answers.Add(Answer("images", "alt", GuidedAnswer.Yes, "#b"));
        Assert.Equal(GuidedStepStatus.Yes, GuidedEvaluation.Evaluate(images, answers, TwoImages).Steps["alt"]);

        answers[^1] = Answer("images", "alt", GuidedAnswer.No, "#b");
        var evaluation = GuidedEvaluation.Evaluate(images, answers, TwoImages);
        Assert.Equal(GuidedStepStatus.No, evaluation.Steps["alt"]);
        Assert.Equal(AuditOutcome.Fail, evaluation.Criteria["1.1.1"]);

        // An item no longer on the scanned page does not count; without a scan, the step takes its own answer.
        Assert.Equal(GuidedStepStatus.Open, GuidedEvaluation.Evaluate(images, answers, null).Steps["alt"]);
        answers.Add(Answer("images", "alt", GuidedAnswer.Yes));
        Assert.Equal(GuidedStepStatus.Yes, GuidedEvaluation.Evaluate(images, answers, null).Steps["alt"]);
    }

    [Fact]
    public void Results_of_several_tests_combine_with_a_failure_first()
    {
        Assert.Equal(AuditOutcome.Fail, GuidedEvaluation.Combine([AuditOutcome.Pass, AuditOutcome.Fail]));
        Assert.Equal(AuditOutcome.Pass, GuidedEvaluation.Combine([AuditOutcome.NotChecked, AuditOutcome.Pass, AuditOutcome.NotApplicable]));
        Assert.Equal(AuditOutcome.NotApplicable, GuidedEvaluation.Combine([AuditOutcome.NotChecked, AuditOutcome.NotApplicable]));
        Assert.Equal(AuditOutcome.NotChecked, GuidedEvaluation.Combine([]));
    }
}
