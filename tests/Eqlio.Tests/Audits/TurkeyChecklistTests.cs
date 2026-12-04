using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Audits;

/// <summary>The Turkish Level A checklist as data, how its answers add up, and what the directive asks of a review.</summary>
public sealed class TurkeyChecklistTests
{
    private static readonly TurkeyChecklist List = TurkeyChecklist.Current;

    [Fact]
    public void The_current_version_is_kept_with_its_source()
    {
        Assert.Equal("V2.2.30.01", List.Version);
        Assert.Equal(new DateOnly(2026, 6, 3), List.DocumentDate);
        Assert.StartsWith("https://www.aile.gov.tr/", List.SourceUrl, StringComparison.Ordinal);
        Assert.Same(List, TurkeyChecklist.Find("V2.2.30.01"));
        Assert.Null(TurkeyChecklist.Find("V0"));
    }

    [Fact]
    public void Its_31_criteria_are_the_success_criteria_of_wcag_22_level_a_in_order()
    {
        var wcag = WcagCatalog.For("2.2", "A").Select(c => c.Number).ToList();
        Assert.Equal(31, List.Criteria.Count);
        Assert.Equal(wcag, List.Criteria.Select(c => c.Wcag).ToList());
        Assert.Equal(Enumerable.Range(1, 31), List.Criteria.Select(c => c.Number));
        Assert.Equal([1, 2, 3, 4], List.Criteria.Select(c => c.Principle).Distinct());
    }

    [Fact]
    public void Its_126_questions_follow_the_published_list()
    {
        Assert.Equal(126, List.Questions.Count);
        Assert.Equal([52, 81, 106], List.Questions.Where(q => q.Kind == ChecklistQuestionKind.Unwanted).Select(q => q.Number));
        Assert.Equal([73, 97, 101, 121], List.Questions.Where(q => q.Exception).Select(q => q.Number));
        Assert.Equal(63, List.Questions.Count(q => q.Branch is not null));
        Assert.Equal(new ChecklistBranch(ChecklistBranchOn.No, 17), List.Question(1)!.Branch);
        Assert.Equal(new ChecklistBranch(ChecklistBranchOn.Yes, 79), List.Question(77)!.Branch);
        Assert.Equal(new ChecklistBranch(ChecklistBranchOn.Yes, 91), List.Question(89)!.Branch);
        Assert.Equal(new ChecklistBranch(ChecklistBranchOn.No, 127), List.Question(123)!.Branch);
        Assert.Equal(ChecklistQuestionKind.Required, List.Question(104)!.Kind);

        // Each criterion's questions are consecutive: 1.1.1 has 1 to 16, 4.1.2 has 123 to 126.
        Assert.Equal(Enumerable.Range(1, 16), List.Questions.Where(q => q.Criterion == 1).Select(q => q.Number));
        Assert.Equal(Enumerable.Range(123, 4), List.Questions.Where(q => q.Criterion == 31).Select(q => q.Number));
        Assert.All(List.Questions, q => Assert.False(string.IsNullOrWhiteSpace(q.Summary)));
    }

    [Fact]
    public void A_question_names_the_audited_platform()
    {
        var first = List.Question(1)!;
        Assert.StartsWith("Web sayfasında ", TurkeyChecklist.Text(first, AuditPlatform.Web), StringComparison.Ordinal);
        Assert.StartsWith("Mobil uygulamada ", TurkeyChecklist.Text(first, AuditPlatform.Mobile), StringComparison.Ordinal);
        Assert.All(List.Questions, q => Assert.DoesNotContain("{", TurkeyChecklist.Text(q, AuditPlatform.Mobile), StringComparison.Ordinal));
    }

    [Fact]
    public void Answers_skip_the_questions_the_list_sends_past()
    {
        var results = Evaluate(new() { [1] = ChecklistAnswer.No, [17] = ChecklistAnswer.Yes, [18] = ChecklistAnswer.No });
        Assert.All(Enumerable.Range(2, 15), n => Assert.Equal(QuestionResult.Skipped, results[n - 1].Result));
        Assert.Equal(QuestionResult.Answered, results[0].Result);
        Assert.Equal(QuestionResult.NotMet, results[17].Result);
        Assert.Equal(QuestionResult.Unanswered, results[18].Result);

        // A "yes" branch: content that must not be paused skips the question about pausing it.
        results = Evaluate(new() { [75] = ChecklistAnswer.Yes, [76] = ChecklistAnswer.Yes, [77] = ChecklistAnswer.Yes });
        Assert.Equal(QuestionResult.Skipped, results[77].Result);

        // The last precondition answered no ends the list.
        results = Evaluate(new() { [123] = ChecklistAnswer.No });
        Assert.All(results.Skip(123), r => Assert.Equal(QuestionResult.Skipped, r.Result));
    }

    [Fact]
    public void A_skipped_answer_is_kept_and_counts_again_once_the_question_is_asked()
    {
        var answers = new Dictionary<int, ChecklistAnswer> { [2] = ChecklistAnswer.Yes, [3] = ChecklistAnswer.No };
        answers[1] = ChecklistAnswer.No;
        var results = Evaluate(answers);
        Assert.Equal(ChecklistAnswer.No, results[2].Answer);
        Assert.Equal(QuestionResult.Skipped, results[2].Result);

        answers[1] = ChecklistAnswer.Yes;
        results = Evaluate(answers);
        Assert.Equal(QuestionResult.NotMet, results[2].Result);
    }

    [Fact]
    public void A_skipped_question_does_not_skip_on_its_own()
    {
        // In this list question 2 lies inside question 1's skip and would skip further; skipped, it does not count.
        ChecklistQuestion Question(int number, ChecklistBranch? branch) =>
            new(number, 1, branch is null ? ChecklistQuestionKind.Required : ChecklistQuestionKind.Precondition, "Soru", branch, false);
        var list = List with
        {
            Criteria = [new ChecklistCriterion(1, 1, "1.1.1")],
            Questions =
            [
                Question(1, new ChecklistBranch(ChecklistBranchOn.No, 3)),
                Question(2, new ChecklistBranch(ChecklistBranchOn.No, 5)),
                Question(3, null),
                Question(4, null),
            ],
        };
        var results = ChecklistEvaluation.Questions(list, new Dictionary<int, ChecklistAnswer> { [1] = ChecklistAnswer.No, [2] = ChecklistAnswer.No });
        Assert.Equal([QuestionResult.Answered, QuestionResult.Skipped, QuestionResult.Unanswered, QuestionResult.Unanswered], results.Select(r => r.Result));
    }

    [Fact]
    public void A_precondition_not_applicable_skips_like_no_which_records_an_exception()
    {
        var results = Evaluate(new() { [73] = ChecklistAnswer.NotApplicable });
        Assert.Equal(QuestionResult.NotApplicable, results[72].Result);
        Assert.Equal(QuestionResult.Skipped, results[73].Result);

        // A required question answered not applicable does not skip.
        results = Evaluate(new() { [84] = ChecklistAnswer.NotApplicable });
        Assert.Equal(QuestionResult.Unanswered, results[84].Result);
    }

    [Theory]
    [InlineData(ChecklistQuestionKind.Required, ChecklistAnswer.Yes, QuestionResult.Met)]
    [InlineData(ChecklistQuestionKind.Required, ChecklistAnswer.No, QuestionResult.NotMet)]
    [InlineData(ChecklistQuestionKind.Unwanted, ChecklistAnswer.Yes, QuestionResult.NotMet)]
    [InlineData(ChecklistQuestionKind.Unwanted, ChecklistAnswer.No, QuestionResult.Met)]
    [InlineData(ChecklistQuestionKind.Precondition, ChecklistAnswer.Yes, QuestionResult.Answered)]
    [InlineData(ChecklistQuestionKind.Unwanted, ChecklistAnswer.NotApplicable, QuestionResult.NotApplicable)]
    public void The_question_kind_tells_what_an_answer_means(ChecklistQuestionKind kind, ChecklistAnswer answer, QuestionResult expected) =>
        Assert.Equal(expected, ChecklistEvaluation.Result(kind, answer));

    [Fact]
    public void A_criterion_is_not_met_open_met_or_not_applicable()
    {
        var answers = new Dictionary<int, ChecklistAnswer>
        {
            [104] = ChecklistAnswer.Yes, // 3.1.1: met
            [105] = ChecklistAnswer.Yes, [106] = ChecklistAnswer.Yes, // 3.2.1: focus changes context, not met
            [109] = ChecklistAnswer.No, // 3.2.6: no help, not applicable
            [111] = ChecklistAnswer.Yes, [112] = ChecklistAnswer.Yes, // 3.3.1: two questions open
        };
        var criteria = ChecklistEvaluation.Criteria(List, ChecklistEvaluation.Questions(List, answers));
        Assert.Equal(ChecklistCriterionStatus.Met, criteria[23].Status);
        Assert.Equal(ChecklistCriterionStatus.NotMet, criteria[24].Status);
        Assert.Equal(ChecklistCriterionStatus.NotApplicable, criteria[26].Status);
        Assert.Equal(ChecklistCriterionStatus.Open, criteria[27].Status);

        var summary = ChecklistEvaluation.Summarize(criteria);
        Assert.Equal(31, summary.Criteria);
        Assert.Equal((1, 1, 1, 28), (summary.Met, summary.NotMet, summary.NotApplicable, summary.Open));
        Assert.Equal(1, summary.QuestionsNotMet);
    }

    [Fact]
    public void The_review_lists_what_the_directive_asks_for_and_is_missing()
    {
        var tests = new List<AuditReviewTest>
        {
            new() { Stage = ReviewStage.User, PerformedBy = "K1", DisabilityGroup = DisabilityGroup.Visual },
            new() { Stage = ReviewStage.User, PerformedBy = "K2", DisabilityGroup = DisabilityGroup.Cognitive },
            new() { Stage = ReviewStage.Automated, PerformedBy = "Eqlio" },
        };
        Assert.Equal([DisabilityGroup.Hearing, DisabilityGroup.Physical], ReviewRequirements.MissingGroups(tests));
        Assert.Equal([ReviewStage.Manual], ReviewRequirements.MissingStages(tests));

        var members = new List<AuditCommissionMember> { new() { Name = "A" }, new() { Name = "B" } };
        Assert.Equal(["tooFewMembers", "noWebMobileUnit"], ReviewRequirements.CommissionWarnings(members));
        members.Add(new AuditCommissionMember { Name = "C", WebMobileUnit = true });
        Assert.Empty(ReviewRequirements.CommissionWarnings(members));
    }

    private static IReadOnlyList<EvaluatedQuestion> Evaluate(Dictionary<int, ChecklistAnswer> answers) =>
        ChecklistEvaluation.Questions(List, answers);
}
