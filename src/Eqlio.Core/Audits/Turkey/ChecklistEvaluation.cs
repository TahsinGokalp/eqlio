namespace Eqlio.Core.Audits.Turkey;

/// <summary>What a question's answer comes to.</summary>
public enum QuestionResult
{
    /// <summary>No answer yet, and the question is not skipped.</summary>
    Unanswered,

    /// <summary>A precondition was answered; it only decides which questions follow.</summary>
    Answered,

    /// <summary>The condition is met: yes to a required question, no to an unwanted one.</summary>
    Met,

    /// <summary>The condition is not met: no to a required question, yes to an unwanted one.</summary>
    NotMet,

    /// <summary>A person chose not applicable, with the reason.</summary>
    NotApplicable,

    /// <summary>Not applicable because an earlier answer skips it; an answer given before is kept but not counted.</summary>
    Skipped,
}

/// <summary>A checklist criterion's status, from the results of its questions.</summary>
public enum ChecklistCriterionStatus
{
    /// <summary>Every question of it is met, answered, skipped or not applicable, and at least one is met.</summary>
    Met,

    /// <summary>A question of it is not met.</summary>
    NotMet,

    /// <summary>All of its questions are skipped, not applicable or preconditions.</summary>
    NotApplicable,

    /// <summary>A question of it still waits for an answer.</summary>
    Open,
}

/// <param name="Answer">The answer as given, also when the question is skipped.</param>
public record EvaluatedQuestion(ChecklistQuestion Question, ChecklistAnswer? Answer, QuestionResult Result);

public record EvaluatedCriterion(ChecklistCriterion Criterion, ChecklistCriterionStatus Status, IReadOnlyList<EvaluatedQuestion> Questions);

/// <param name="Unanswered">Questions still waiting for an answer; skipped ones are not counted.</param>
public record ChecklistSummary(int Criteria, int Met, int NotMet, int NotApplicable, int Open, int Questions, int Unanswered, int QuestionsNotMet);

/// <summary>
/// How the answers to a checklist add up (see <c>docs/turkey-checklist.md</c>). Questions are read in order; an answer
/// that branches skips the questions up to the branch's target. A precondition answered not applicable skips like its
/// "no" branch, which is how the exceptions the list names are recorded. A skipped question's own answer and branch do
/// not count, so changing an earlier answer brings back the questions it no longer skips, with their answers.
/// </summary>
public static class ChecklistEvaluation
{
    public static IReadOnlyList<EvaluatedQuestion> Questions(TurkeyChecklist list, IReadOnlyDictionary<int, ChecklistAnswer> answers)
    {
        var results = new List<EvaluatedQuestion>(list.Questions.Count);
        var skipUntil = 0;
        foreach (var question in list.Questions)
        {
            ChecklistAnswer? answer = answers.TryGetValue(question.Number, out var given) ? given : null;
            if (question.Number < skipUntil)
            {
                results.Add(new EvaluatedQuestion(question, answer, QuestionResult.Skipped));
                continue;
            }

            if (question.Branch is { } branch && Skips(question, branch, answer))
            {
                skipUntil = Math.Max(skipUntil, branch.To);
            }

            results.Add(new EvaluatedQuestion(question, answer, Result(question.Kind, answer)));
        }

        return results;
    }

    public static QuestionResult Result(ChecklistQuestionKind kind, ChecklistAnswer? answer) => (kind, answer) switch
    {
        (_, null) => QuestionResult.Unanswered,
        (_, ChecklistAnswer.NotApplicable) => QuestionResult.NotApplicable,
        (ChecklistQuestionKind.Precondition, _) => QuestionResult.Answered,
        (ChecklistQuestionKind.Required, ChecklistAnswer.Yes) => QuestionResult.Met,
        (ChecklistQuestionKind.Required, _) => QuestionResult.NotMet,
        (ChecklistQuestionKind.Unwanted, ChecklistAnswer.No) => QuestionResult.Met,
        _ => QuestionResult.NotMet,
    };

    public static IReadOnlyList<EvaluatedCriterion> Criteria(TurkeyChecklist list, IReadOnlyList<EvaluatedQuestion> questions) =>
    [
        .. list.Criteria.Select(c =>
        {
            var own = questions.Where(q => q.Question.Criterion == c.Number).ToList();
            return new EvaluatedCriterion(c, Status(own.Select(q => q.Result).ToList()), own);
        }),
    ];

    public static ChecklistCriterionStatus Status(IReadOnlyCollection<QuestionResult> results) =>
        results.Contains(QuestionResult.NotMet) ? ChecklistCriterionStatus.NotMet
        : results.Contains(QuestionResult.Unanswered) ? ChecklistCriterionStatus.Open
        : results.Contains(QuestionResult.Met) ? ChecklistCriterionStatus.Met
        : ChecklistCriterionStatus.NotApplicable;

    public static ChecklistSummary Summarize(IReadOnlyList<EvaluatedCriterion> criteria)
    {
        var questions = criteria.SelectMany(c => c.Questions).ToList();
        return new ChecklistSummary(
            criteria.Count,
            criteria.Count(c => c.Status == ChecklistCriterionStatus.Met),
            criteria.Count(c => c.Status == ChecklistCriterionStatus.NotMet),
            criteria.Count(c => c.Status == ChecklistCriterionStatus.NotApplicable),
            criteria.Count(c => c.Status == ChecklistCriterionStatus.Open),
            questions.Count,
            questions.Count(q => q.Result == QuestionResult.Unanswered),
            questions.Count(q => q.Result == QuestionResult.NotMet));
    }

    private static bool Skips(ChecklistQuestion question, ChecklistBranch branch, ChecklistAnswer? answer) =>
        answer switch
        {
            ChecklistAnswer.Yes => branch.On == ChecklistBranchOn.Yes,
            ChecklistAnswer.No => branch.On == ChecklistBranchOn.No,
            ChecklistAnswer.NotApplicable => question.Kind == ChecklistQuestionKind.Precondition && branch.On == ChecklistBranchOn.No,
            _ => false,
        };
}
