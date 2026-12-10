using System.Text.Json;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Audits;

/// <summary>
/// One test step of a success criterion: what the auditor does and what must hold. Its wording, in every language, is in
/// <c>web/src/locales/*/auditSteps.json</c>.
/// </summary>
/// <param name="Tools">What the step is done with: <c>visual</c>, <c>keyboard</c>, <c>screenReader</c> and so on.</param>
public sealed record AuditTestStep(string Id, IReadOnlyList<string> Tools);

/// <summary>
/// The test steps of every WCAG success criterion at Level A and AA, read from <c>web/src/workspace/steps.json</c>. See
/// <c>docs/audit-workspace.md</c>.
/// </summary>
public sealed record AuditStepCatalog(int Version, IReadOnlyDictionary<string, IReadOnlyList<AuditTestStep>> Criteria)
{
    public static readonly IReadOnlyList<string> Tools =
        ["visual", "keyboard", "screenReader", "devTools", "zoom", "contrastTool", "pointer", "textSpacing", "mediaPlayer", "device"];

    private static readonly Lazy<AuditStepCatalog> Loaded = new(Load);

    public static AuditStepCatalog Current => Loaded.Value;

    /// <summary>The steps of a WCAG success criterion; none for a criterion without steps (Level AAA).</summary>
    public IReadOnlyList<AuditTestStep> For(string criterion) => Criteria.GetValueOrDefault(criterion) ?? [];

    private static AuditStepCatalog Load()
    {
        using var stream = typeof(AuditStepCatalog).Assembly.GetManifestResourceStream("Eqlio.AuditSteps.json")
            ?? throw new InvalidOperationException("The audit test steps are not embedded.");
        var file = JsonSerializer.Deserialize<StepFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("The audit test steps are empty.");
        var criteria = new Dictionary<string, IReadOnlyList<AuditTestStep>>(StringComparer.Ordinal);
        foreach (var (number, steps) in file.Criteria)
        {
            if (WcagCatalog.Find(number) is null)
            {
                throw new InvalidOperationException($"The audit test steps name an unknown criterion {number}.");
            }

            criteria[number] = [.. steps.Select(s => new AuditTestStep(s.Id, s.Tools ?? []))];
        }

        return new AuditStepCatalog(file.Version, criteria);
    }

    private sealed record StepFile(int Version, Dictionary<string, List<StepEntry>> Criteria);

    private sealed record StepEntry(string Id, List<string>? Tools);
}

/// <summary>
/// The result of one test step of a criterion, on one sample page or for the whole criterion. <see cref="Version"/>
/// rises with every change, so a change made from an older copy is refused instead of overwriting another person's.
/// </summary>
public class AuditStepResult
{
    public const int StepMaxLength = 64;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    /// <summary>The audit's item: a success criterion, an EN 301 549 clause or a BITV 2.0 test step.</summary>
    public required string Criterion { get; set; }

    /// <summary>The sample page; empty for the whole criterion.</summary>
    public string? PageUrl { get; set; }

    public required string Step { get; set; }

    public AuditOutcome Outcome { get; set; }

    public string? Note { get; set; }

    public int Version { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>How a finding carried into a retest round stands.</summary>
public enum FindingRetest
{
    /// <summary>Not checked again yet.</summary>
    Pending,

    Fixed,

    /// <summary>Still there.</summary>
    Persists,
}

/// <summary>
/// A problem an auditor found for a criterion: how severe it is, whom it affects, how to see it and how to fix it, on
/// one or more sample pages. A retest round carries the previous round's findings over (<see cref="PreviousId"/>).
/// </summary>
public class AuditFinding
{
    public const int TitleMaxLength = 300;
    public const int TextMaxLength = 4000;
    public const int MaxPerAudit = 2000;

    public static readonly IReadOnlyList<string> Severities = ["critical", "serious", "moderate", "minor"];

    /// <summary>The groups of people a finding can affect.</summary>
    public static readonly IReadOnlyList<string> UserGroups =
        ["blind", "lowVision", "colourVision", "hearing", "mobility", "cognitive", "speech", "seizures"];

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public required string Criterion { get; set; }

    public required string Title { get; set; }

    public required string Severity { get; set; }

    public List<string> AffectedUsers { get; set; } = [];

    public string? StepsToReproduce { get; set; }

    public string? Recommendation { get; set; }

    /// <summary>The sample pages it is on; empty for the whole site.</summary>
    public List<string> Pages { get; set; } = [];

    /// <summary>The finding of the previous round it was carried over from.</summary>
    public long? PreviousId { get; set; }

    /// <summary>For a finding carried over from the previous round, whether it is fixed now.</summary>
    public FindingRetest? Retest { get; set; }

    public int Version { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Who is to check a criterion or a sample page of an audit; one person each.</summary>
public class AuditAssignment
{
    public long Id { get; set; }

    public Guid AuditId { get; set; }

    /// <summary>The criterion assigned; empty for a page assignment.</summary>
    public string? Criterion { get; set; }

    /// <summary>The sample page assigned; empty for a criterion assignment.</summary>
    public string? PageUrl { get; set; }

    public Guid UserId { get; set; }

    public Guid? AssignedBy { get; set; }

    public DateTimeOffset AssignedAt { get; set; }
}

/// <summary>A second person's confirmation of a criterion's results; a change to its results afterwards removes it.</summary>
public class AuditCriterionReview
{
    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public required string Criterion { get; set; }

    public Guid? ReviewedBy { get; set; }

    public DateTimeOffset ReviewedAt { get; set; }
}

/// <summary>Reusable settings for new audits: the standard, its version and level, and how the sample is drawn.</summary>
public class AuditTemplate
{
    public const int NameMaxLength = 200;
    public const int MaxCount = 100;

    public Guid Id { get; set; }

    public required string Name { get; set; }

    public AuditStandard Standard { get; set; }

    public required string WcagVersion { get; set; }

    public required string WcagLevel { get; set; }

    /// <summary>For EN 301 549 and BITV 2.0, the version of EN 301 549.</summary>
    public string? ChecklistVersion { get; set; }

    public AuditPlatform Platform { get; set; }

    /// <summary>How many random pages a suggested sample takes.</summary>
    public int? RandomCount { get; set; }

    public bool RequireSecondReview { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>How the test steps of a criterion add up to a result.</summary>
public static class StepOutcomes
{
    /// <summary>
    /// A failed step fails it; once every step has a result, it passes when a step passed and is not applicable when
    /// all are; until then nothing is suggested.
    /// </summary>
    public static AuditOutcome Suggested(IReadOnlyCollection<AuditOutcome> steps)
    {
        if (steps.Contains(AuditOutcome.Fail))
        {
            return AuditOutcome.Fail;
        }

        if (steps.Count == 0 || steps.Contains(AuditOutcome.NotChecked))
        {
            return AuditOutcome.NotChecked;
        }

        return steps.Contains(AuditOutcome.Pass) ? AuditOutcome.Pass : AuditOutcome.NotApplicable;
    }
}
