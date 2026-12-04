using System.Text.Json;
using System.Text.Json.Serialization;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Audits;

/// <summary>What a step of a guided test is.</summary>
public enum GuidedStepKind
{
    /// <summary>A check; yes means the page does what the step expects.</summary>
    Question,

    /// <summary>Whether the content the rest of the test is about is there; no skips the steps after it.</summary>
    Precondition,
}

/// <summary>One step of a guided test. Its wording, in every language, is in <c>web/src/locales/*/guided.json</c>.</summary>
/// <param name="Criteria">Criteria the step checks as a whole: no fails them, yes counts towards passing them.</param>
/// <param name="Partial">Criteria the step checks only part of: no fails them, yes does not pass them.</param>
/// <param name="List">The scanned page's items to judge one by one: <c>images</c>, <c>headings</c>, <c>fields</c> or <c>media</c>.</param>
/// <param name="Show">What of the scanned page the step shows, without judging it item by item.</param>
public sealed record GuidedStep(
    string Id,
    GuidedStepKind Kind = GuidedStepKind.Question,
    IReadOnlyList<string>? Criteria = null,
    IReadOnlyList<string>? Partial = null,
    string? List = null,
    string? Show = null)
{
    public IReadOnlyList<string> FullCriteria => Criteria ?? [];

    public IReadOnlyList<string> PartialCriteria => Partial ?? [];

    public IEnumerable<string> AllCriteria => FullCriteria.Concat(PartialCriteria);
}

public sealed record GuidedTest(string Id, IReadOnlyList<GuidedStep> Steps)
{
    public GuidedStep? Step(string id) => Steps.FirstOrDefault(s => s.Id == id);

    /// <summary>Every criterion the test's steps check, in WCAG order.</summary>
    public IReadOnlyList<string> Criteria =>
        [.. Steps.SelectMany(s => s.AllCriteria).Distinct().Order(Comparer<string>.Create(WcagCatalog.CompareNumbers))];
}

/// <summary>
/// The guided tests: step-by-step checks a person does by hand (keyboard, forms, images, headings, media), read from
/// <c>web/src/guided/tests.json</c>. See <c>docs/guided-tests.md</c>.
/// </summary>
public sealed record GuidedTestCatalog(int Version, IReadOnlyList<GuidedTest> Tests)
{
    public static readonly IReadOnlyList<string> Lists = ["images", "headings", "fields", "media"];

    public static readonly IReadOnlyList<string> Shows =
        ["images", "headings", "fields", "media", "landmarks", "skipLinks", "linkedImages", "title", "language"];

    private static readonly Lazy<GuidedTestCatalog> Loaded = new(Load);

    public static GuidedTestCatalog Current => Loaded.Value;

    public GuidedTest? Find(string? id) => Tests.FirstOrDefault(t => t.Id == id);

    /// <summary>The keys of the items of a list in an inventory; their selectors.</summary>
    public static IReadOnlyList<string> ItemKeys(PageInventory? inventory, string? list) => (inventory, list) switch
    {
        (null, _) or (_, null) => [],
        (_, "images") => [.. inventory.Images.Select(i => i.Selector)],
        (_, "headings") => [.. inventory.Headings.Select(h => h.Selector)],
        (_, "fields") => [.. inventory.Fields.Select(f => f.Selector)],
        (_, "media") => [.. inventory.Media.Select(m => m.Selector)],
        _ => [],
    };

    private static GuidedTestCatalog Load()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        };
        using var stream = typeof(GuidedTestCatalog).Assembly.GetManifestResourceStream("Eqlio.GuidedTests.json")
                           ?? throw new InvalidOperationException("The guided tests are missing.");
        var catalog = JsonSerializer.Deserialize<GuidedTestCatalog>(stream, options)
                      ?? throw new InvalidOperationException("The guided tests are empty.");
        Validate(catalog);
        return catalog;
    }

    /// <summary>Test and step ids are unique, criteria exist, lists and shows are known and a precondition checks nothing itself.</summary>
    internal static void Validate(GuidedTestCatalog catalog)
    {
        if (catalog.Tests.Select(t => t.Id).Distinct().Count() != catalog.Tests.Count)
        {
            throw new InvalidOperationException("Guided test ids must be unique.");
        }

        foreach (var test in catalog.Tests)
        {
            if (test.Steps.Count == 0 || test.Steps.Select(s => s.Id).Distinct().Count() != test.Steps.Count)
            {
                throw new InvalidOperationException($"The steps of guided test {test.Id} must be there and unique.");
            }

            foreach (var step in test.Steps)
            {
                var valid = step.AllCriteria.All(c => WcagCatalog.Find(c) is not null) &&
                            (step.List is null || Lists.Contains(step.List)) &&
                            (step.Show is null || Shows.Contains(step.Show)) &&
                            (step.Kind == GuidedStepKind.Question
                                ? step.AllCriteria.Any()
                                : !step.AllCriteria.Any() && step.List is null);
                if (!valid)
                {
                    throw new InvalidOperationException($"Step {step.Id} of guided test {test.Id} is not valid.");
                }
            }
        }
    }
}

/// <summary>An answer in a guided test: to a step, or to one item of the scanned page a step lists.</summary>
public enum GuidedAnswer
{
    Yes,
    No,
    NotApplicable,
}

/// <summary>A person's answer to a step of a guided test, or to one item it lists, on one sample page.</summary>
public class AuditGuidedAnswer
{
    public const int TestMaxLength = 32;
    public const int StepMaxLength = 64;
    public const int ItemMaxLength = 1000;
    public const int NoteMaxLength = 2000;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public required string Test { get; set; }

    /// <summary>The sample page's address; empty for a test done for the whole site.</summary>
    public required string PageUrl { get; set; }

    public required string Step { get; set; }

    /// <summary>The item's selector for an answer about one item; empty for the answer to the step.</summary>
    public required string Item { get; set; }

    public GuidedAnswer Answer { get; set; }

    public string? Note { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Where a step stands.</summary>
public enum GuidedStepStatus
{
    Open,
    Yes,
    No,
    NotApplicable,

    /// <summary>A precondition before it was answered no.</summary>
    Skipped,
}

/// <summary>How a guided test's answers on one page add up: each step's status, the progress and a result per criterion.</summary>
public sealed record GuidedEvaluation(
    IReadOnlyDictionary<string, GuidedStepStatus> Steps,
    int Answered,
    int Total,
    string? NextStep,
    IReadOnlyDictionary<string, AuditOutcome> Criteria)
{
    public bool Complete => NextStep is null;

    public bool Started => Answered > 0;

    /// <summary>
    /// A step is answered by its own answer or by answering every item it lists. Any item answered no makes it no;
    /// otherwise its own answer counts; otherwise, once every item is answered, it is yes if one is, else not applicable.
    /// A precondition answered no skips the steps after it.
    /// </summary>
    /// <param name="answers">The test's answers on the page.</param>
    /// <param name="inventory">The scanned page, for the items the steps list; null when there is no scan of it.</param>
    public static GuidedEvaluation Evaluate(GuidedTest test, IReadOnlyCollection<AuditGuidedAnswer> answers, PageInventory? inventory)
    {
        var steps = new Dictionary<string, GuidedStepStatus>(StringComparer.Ordinal);
        var skipping = false;
        foreach (var step in test.Steps)
        {
            if (skipping)
            {
                steps[step.Id] = GuidedStepStatus.Skipped;
                continue;
            }

            var status = StepStatus(step, answers.Where(a => a.Step == step.Id).ToList(), inventory);
            steps[step.Id] = status;
            if (step.Kind == GuidedStepKind.Precondition && status == GuidedStepStatus.No)
            {
                skipping = true;
            }
        }

        var answered = steps.Values.Count(s => s != GuidedStepStatus.Open);
        var next = test.Steps.FirstOrDefault(s => steps[s.Id] == GuidedStepStatus.Open)?.Id;

        var criteria = new Dictionary<string, AuditOutcome>(StringComparer.Ordinal);
        foreach (var criterion in test.Criteria)
        {
            criteria[criterion] = CriterionOutcome(test, steps, criterion);
        }

        return new GuidedEvaluation(steps, answered, test.Steps.Count, next, criteria);
    }

    /// <summary>
    /// A criterion fails when a step that checks it is answered no; stays not checked while one is open, or when the
    /// test checks only part of it; otherwise passes when a step that checks it as a whole is answered yes, and is not
    /// applicable when none is.
    /// </summary>
    private static AuditOutcome CriterionOutcome(GuidedTest test, Dictionary<string, GuidedStepStatus> steps, string criterion)
    {
        var related = test.Steps.Where(s => s.AllCriteria.Contains(criterion)).ToList();
        if (related.Any(s => steps[s.Id] == GuidedStepStatus.No))
        {
            return AuditOutcome.Fail;
        }

        if (related.Any(s => steps[s.Id] == GuidedStepStatus.Open))
        {
            return AuditOutcome.NotChecked;
        }

        var whole = related.Where(s => s.FullCriteria.Contains(criterion)).ToList();
        if (whole.Count == 0)
        {
            return AuditOutcome.NotChecked;
        }

        return whole.Any(s => steps[s.Id] == GuidedStepStatus.Yes) ? AuditOutcome.Pass : AuditOutcome.NotApplicable;
    }

    private static GuidedStepStatus StepStatus(GuidedStep step, List<AuditGuidedAnswer> answers, PageInventory? inventory)
    {
        var own = answers.FirstOrDefault(a => a.Item.Length == 0)?.Answer;
        if (step.List is null)
        {
            return Status(own);
        }

        var keys = GuidedTestCatalog.ItemKeys(inventory, step.List);
        var items = answers.Where(a => a.Item.Length > 0 && keys.Contains(a.Item)).ToList();
        if (items.Any(a => a.Answer == GuidedAnswer.No))
        {
            return GuidedStepStatus.No;
        }

        if (own is not null)
        {
            return Status(own);
        }

        if (keys.Count > 0 && keys.All(k => items.Any(a => a.Item == k)))
        {
            return items.Any(a => a.Answer == GuidedAnswer.Yes) ? GuidedStepStatus.Yes : GuidedStepStatus.NotApplicable;
        }

        return GuidedStepStatus.Open;
    }

    private static GuidedStepStatus Status(GuidedAnswer? answer) => answer switch
    {
        GuidedAnswer.Yes => GuidedStepStatus.Yes,
        GuidedAnswer.No => GuidedStepStatus.No,
        GuidedAnswer.NotApplicable => GuidedStepStatus.NotApplicable,
        _ => GuidedStepStatus.Open,
    };

    /// <summary>
    /// The result of a criterion on a page from every guided test there: a failure in any fails it; otherwise a pass in
    /// any passes it; otherwise not applicable in any makes it not applicable; otherwise it is not checked.
    /// </summary>
    public static AuditOutcome Combine(IEnumerable<AuditOutcome> outcomes)
    {
        var list = outcomes.ToList();
        if (list.Contains(AuditOutcome.Fail))
        {
            return AuditOutcome.Fail;
        }

        if (list.Contains(AuditOutcome.Pass))
        {
            return AuditOutcome.Pass;
        }

        return list.Contains(AuditOutcome.NotApplicable) ? AuditOutcome.NotApplicable : AuditOutcome.NotChecked;
    }
}
