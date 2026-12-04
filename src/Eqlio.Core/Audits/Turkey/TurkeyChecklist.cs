using System.Text.Json;
using System.Text.Json.Serialization;

namespace Eqlio.Core.Audits.Turkey;

/// <summary>What a question of the Turkish checklist asks about.</summary>
public enum ChecklistQuestionKind
{
    /// <summary>Whether some content is there at all; it only decides which questions follow.</summary>
    Precondition,

    /// <summary>A condition that must be met (one star): yes means it is met.</summary>
    Required,

    /// <summary>A situation that must not occur (two stars): yes means it occurs.</summary>
    Unwanted,
}

/// <summary>The answer that makes a question skip the ones after it.</summary>
public enum ChecklistBranchOn
{
    No,
    Yes,
}

/// <param name="On">The answer that skips.</param>
/// <param name="To">The question answering goes on with; one past the last question ends the list.</param>
public record ChecklistBranch(ChecklistBranchOn On, int To);

/// <param name="Number">The checklist's own success criterion number (1 to 31).</param>
/// <param name="Principle">The WCAG principle, 1 to 4.</param>
/// <param name="Wcag">The WCAG success criterion it stands for.</param>
public record ChecklistCriterion(int Number, int Principle, string Wcag);

/// <summary>
/// One question. <see cref="Summary"/> is Eqlio's own short wording, not the official text, which stays in the
/// ministry's document (see <c>docs/turkey-checklist.md</c>). <c>{Yer}</c> stands for the audited platform.
/// </summary>
/// <param name="Exception">
/// The list names exceptions that also skip the following questions; they are recorded by answering not applicable with
/// the reason.
/// </param>
public record ChecklistQuestion(
    int Number,
    int Criterion,
    ChecklistQuestionKind Kind,
    string Summary,
    ChecklistBranch? Branch,
    bool Exception);

/// <summary>Whether an audit checks a website or a mobile application; the checklist asks the same questions of both.</summary>
public enum AuditPlatform
{
    Web,
    Mobile,
}

/// <summary>
/// One version of the ministry's checklist for websites and mobile applications at Level A, as data: its criteria,
/// questions, question kinds and branching, with where it comes from. Only the question numbers and Eqlio's own
/// summaries are kept; the official text is not reproduced (see <c>docs/decisions.md</c>, decision 47).
/// </summary>
public sealed record TurkeyChecklist(
    string Id,
    string Version,
    string Title,
    string Publisher,
    string SourceUrl,
    DateOnly DocumentDate,
    DateOnly AccessedOn,
    string WcagVersion,
    string WcagLevel,
    IReadOnlyList<ChecklistCriterion> Criteria,
    IReadOnlyList<ChecklistQuestion> Questions)
{
    public const string CurrentVersion = "V2.2.30.01";

    private static readonly Lazy<IReadOnlyDictionary<string, TurkeyChecklist>> Loaded = new(Load);

    /// <summary>Every version kept, by version.</summary>
    public static IReadOnlyDictionary<string, TurkeyChecklist> Versions => Loaded.Value;

    /// <summary>The version a new audit uses.</summary>
    public static TurkeyChecklist Current => Versions[CurrentVersion];

    public static TurkeyChecklist? Find(string? version) => version is null ? null : Versions.GetValueOrDefault(version);

    public ChecklistQuestion? Question(int number) =>
        number >= 1 && number <= Questions.Count ? Questions[number - 1] : null;

    /// <summary>The question's summary for a platform: <c>{Yer}</c> becomes "Web sayfasında" or "Mobil uygulamada".</summary>
    public static string Text(ChecklistQuestion question, AuditPlatform platform) =>
        question.Summary.Replace("{Yer}", platform == AuditPlatform.Mobile ? "Mobil uygulamada" : "Web sayfasında", StringComparison.Ordinal);

    private static IReadOnlyDictionary<string, TurkeyChecklist> Load()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        };
        var assembly = typeof(TurkeyChecklist).Assembly;
        var lists = new Dictionary<string, TurkeyChecklist>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("Eqlio.TurkeyChecklist.", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            var list = JsonSerializer.Deserialize<TurkeyChecklist>(stream, options)
                       ?? throw new InvalidOperationException($"The checklist {name} is empty.");
            Validate(list);
            lists[list.Version] = list;
        }

        return lists;
    }

    /// <summary>Questions are numbered from 1 without gaps, belong to a known criterion and branch forwards only.</summary>
    private static void Validate(TurkeyChecklist list)
    {
        for (var i = 0; i < list.Questions.Count; i++)
        {
            var question = list.Questions[i];
            if (question.Number != i + 1 ||
                list.Criteria.All(c => c.Number != question.Criterion) ||
                question.Branch is { } branch && (branch.To <= question.Number || branch.To > list.Questions.Count + 1))
            {
                throw new InvalidOperationException($"Question {question.Number} of checklist {list.Version} is not valid.");
            }
        }
    }
}
