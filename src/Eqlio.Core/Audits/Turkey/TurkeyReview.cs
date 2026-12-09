namespace Eqlio.Core.Audits.Turkey;

/// <summary>What an audit is checked against.</summary>
public enum AuditStandard
{
    /// <summary>The success criteria of a WCAG version and level.</summary>
    Wcag,

    /// <summary>The ministry's Level A checklist for websites and mobile applications, with its review report.</summary>
    TurkeyLevelA,

    /// <summary>The clauses of EN 301 549 that apply to web content, in the version the audit was started with.</summary>
    En301549,

    /// <summary>
    /// The clauses of EN 301 549 that apply to web content, split into test steps for an audit under Germany's BITV 2.0,
    /// with the checks BITV 2.0 adds for websites of public bodies.
    /// </summary>
    Bitv,

    /// <summary>The criteria of France's RGAA, in the version the audit was started with, rated by its method.</summary>
    Rgaa,
}

/// <summary>The answer to a question of the checklist, as given; what it means depends on the question's kind.</summary>
public enum ChecklistAnswer
{
    Yes,
    No,

    /// <summary>Chosen by a person, with the reason; the list itself has only yes and no.</summary>
    NotApplicable,
}

/// <summary>A person's answer to one question of an audit's checklist, with its explanation and evidence.</summary>
public class AuditChecklistAnswer
{
    public const int NoteMaxLength = 4000;
    public const int EvidenceMaxLength = 4000;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    /// <summary>The question's number in the audit's checklist version.</summary>
    public int Question { get; set; }

    /// <summary>Empty while only a note or evidence is given. Kept when the question is skipped later, but not counted.</summary>
    public ChecklistAnswer? Answer { get; set; }

    /// <summary>The explanation; required for not applicable.</summary>
    public string? Note { get; set; }

    /// <summary>The evidence as text: addresses, element selectors, screen names, file names.</summary>
    public string? Evidence { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>A member of the institution's review commission recorded with an audit.</summary>
public class AuditCommissionMember
{
    public const int NameMaxLength = 200;
    public const int TitleMaxLength = 200;
    public const int UnitMaxLength = 200;
    public const int MaxPerAudit = 20;

    /// <summary>The directive asks for at least this many members.</summary>
    public const int MinimumMembers = 3;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public int Position { get; set; }

    public required string Name { get; set; }

    /// <summary>The member's title or role, for example "Yazılım Uzmanı".</summary>
    public string? Title { get; set; }

    /// <summary>The unit the member works in.</summary>
    public string? Unit { get; set; }

    /// <summary>Whether the member works in the unit responsible for the websites and mobile applications.</summary>
    public bool WebMobileUnit { get; set; }
}

/// <summary>The three stages of a review the directive names.</summary>
public enum ReviewStage
{
    Automated,
    Manual,

    /// <summary>A test with a user with a disability.</summary>
    User,
}

/// <summary>The disability groups of the user test; the first three are required by the directive, the rest recommended.</summary>
public enum DisabilityGroup
{
    Visual,
    Hearing,
    Physical,
    Cognitive,
    Autism,
    SpecificLearning,
    ColourBlindness,
}

/// <summary>One test of a review: automated, manual or with a user with a disability.</summary>
public class AuditReviewTest
{
    public const int TextMaxLength = 200;
    public const int ResultMaxLength = 4000;
    public const int MaxPerAudit = 100;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public ReviewStage Stage { get; set; }

    public DateOnly Date { get; set; }

    /// <summary>Who did the test; for a user test, the participant, as the institution chooses to name them.</summary>
    public required string PerformedBy { get; set; }

    /// <summary>For a user test, the participant's disability group.</summary>
    public DisabilityGroup? DisabilityGroup { get; set; }

    /// <summary>For a user test, the assistive technology used, for example a screen reader.</summary>
    public string? AssistiveTechnology { get; set; }

    /// <summary>The tools, browsers or devices used.</summary>
    public string? Tools { get; set; }

    /// <summary>What the test found.</summary>
    public string? Result { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>The disability groups and how many commission members the directive asks for.</summary>
public static class ReviewRequirements
{
    public static readonly IReadOnlyList<DisabilityGroup> RequiredGroups =
        [DisabilityGroup.Visual, DisabilityGroup.Hearing, DisabilityGroup.Physical];

    public static readonly IReadOnlyList<DisabilityGroup> RecommendedGroups =
        [DisabilityGroup.Cognitive, DisabilityGroup.Autism, DisabilityGroup.SpecificLearning, DisabilityGroup.ColourBlindness];

    /// <summary>The required groups no user test was recorded for.</summary>
    public static IReadOnlyList<DisabilityGroup> MissingGroups(IEnumerable<AuditReviewTest> tests)
    {
        var tested = tests.Where(t => t.Stage == ReviewStage.User).Select(t => t.DisabilityGroup).ToHashSet();
        return [.. RequiredGroups.Where(g => !tested.Contains(g))];
    }

    /// <summary>The stages no test was recorded for.</summary>
    public static IReadOnlyList<ReviewStage> MissingStages(IEnumerable<AuditReviewTest> tests)
    {
        var stages = tests.Select(t => t.Stage).ToHashSet();
        return [.. Enum.GetValues<ReviewStage>().Where(s => !stages.Contains(s))];
    }

    /// <summary>What the commission lacks: too few members, or none from the web and mobile unit.</summary>
    public static IReadOnlyList<string> CommissionWarnings(IReadOnlyCollection<AuditCommissionMember> members)
    {
        var warnings = new List<string>();
        if (members.Count < AuditCommissionMember.MinimumMembers)
        {
            warnings.Add("tooFewMembers");
        }

        if (!members.Any(m => m.WebMobileUnit))
        {
            warnings.Add("noWebMobileUnit");
        }

        return warnings;
    }
}
