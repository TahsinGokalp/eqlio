using Eqlio.Core.Audits.Turkey;

namespace Eqlio.Core.Audits;

/// <summary>Where a manual audit stands.</summary>
public enum AuditStatus
{
    Draft,
    InProgress,
    Completed,
}

/// <summary>
/// A manual check of a project's site against a WCAG version and level, done by a person on a sample of its pages
/// (see <c>docs/audits.md</c>).
/// </summary>
public class Audit
{
    public const int NameMaxLength = 200;
    public const int AuditorMaxLength = 200;
    public const int InstitutionMaxLength = 300;

    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public required string Name { get; set; }

    /// <summary>The day the audit is dated; set by the auditor.</summary>
    public DateOnly Date { get; set; }

    /// <summary>The WCAG version audited against, for example 2.2.</summary>
    public required string WcagVersion { get; set; }

    /// <summary>The conformance level audited against: A, AA or AAA.</summary>
    public required string WcagLevel { get; set; }

    /// <summary>Who does the audit, as entered; not tied to an account.</summary>
    public string? Auditor { get; set; }

    public AuditStatus Status { get; set; } = AuditStatus.Draft;

    /// <summary>What the audit is checked against; set when it is started.</summary>
    public AuditStandard Standard { get; set; } = AuditStandard.Wcag;

    /// <summary>
    /// For the Turkish checklist, the version of the list the audit answers (<see cref="TurkeyChecklist.Version"/>); a
    /// later version added to Eqlio does not change it.
    /// </summary>
    public string? ChecklistVersion { get; set; }

    /// <summary>Whether a website or a mobile application is audited; the checklist's questions name it.</summary>
    public AuditPlatform Platform { get; set; } = AuditPlatform.Web;

    /// <summary>The institution the review is for, as named in its review report.</summary>
    public string? Institution { get; set; }

    /// <summary>The scan the sample was suggested from; empty for a sample entered by hand, or once the scan is deleted.</summary>
    public Guid? SampleScanId { get; set; }

    /// <summary>
    /// The seed of the sample's random pages. The same seed on the same scan picks the same pages again
    /// (see <see cref="SampleSuggester"/>).
    /// </summary>
    public int? SampleSeed { get; set; }

    /// <summary>How many random pages the sample was asked for.</summary>
    public int? SampleRandomCount { get; set; }

    /// <summary>When the sample was frozen; from then on every change to it is recorded in <see cref="SampleChanges"/>.</summary>
    public DateTimeOffset? SampleFrozenAt { get; set; }

    public Guid? SampleFrozenBy { get; set; }

    /// <summary>
    /// When the audit was locked as completed; from then on nothing of it can change: its details, sample, results
    /// and evidence.
    /// </summary>
    public DateTimeOffset? LockedAt { get; set; }

    public Guid? LockedBy { get; set; }

    /// <summary>Whether a second person has to confirm each checked criterion before the audit can be locked.</summary>
    public bool RequireSecondReview { get; set; }

    /// <summary>For a retest round, the audit it checks again; its failed findings were carried over.</summary>
    public Guid? PreviousAuditId { get; set; }

    /// <summary>1 for a first audit, one more for each retest round.</summary>
    public int Round { get; set; } = 1;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<AuditSamplePage> SamplePages { get; set; } = [];

    public List<AuditSampleChange> SampleChanges { get; set; } = [];

    public bool SampleFrozen => SampleFrozenAt is not null;

    public bool Locked => LockedAt is not null;
}

/// <summary>What kind of page a sample page stands for.</summary>
public enum SamplePageType
{
    Home,
    SignIn,
    Contact,
    Search,
    Sitemap,
    Help,
    Legal,
    AccessibilityStatement,

    /// <summary>A page of one of the site's services or sections, one per kind.</summary>
    Service,

    /// <summary>A page with a form.</summary>
    Form,

    /// <summary>A document such as a PDF.</summary>
    Document,

    Other,
}

/// <summary>Why a page is in the sample.</summary>
public enum SamplePageReason
{
    /// <summary>Suggested for its page type from the scan's addresses and titles.</summary>
    Suggested,

    /// <summary>Picked at random from the scan's other pages.</summary>
    Random,

    /// <summary>Added by a person.</summary>
    Manual,
}

/// <summary>One page of an audit's sample.</summary>
public class AuditSamplePage
{
    public const int TitleMaxLength = 500;
    public const int NoteMaxLength = 500;
    public const int MaxPerAudit = 200;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    /// <summary>The order the pages are listed in.</summary>
    public int Position { get; set; }

    /// <summary>The normalised address; unique within an audit.</summary>
    public required string Url { get; set; }

    public string? Title { get; set; }

    public SamplePageType PageType { get; set; }

    public SamplePageReason Reason { get; set; }

    /// <summary>A note on why the page was chosen, as entered.</summary>
    public string? Note { get; set; }
}

/// <summary>What happened to a page of a frozen sample.</summary>
public enum SampleChangeKind
{
    Added,
    Removed,

    /// <summary>Its type, reason, title or note changed.</summary>
    Changed,
}

/// <summary>A change to a frozen sample: which page, what it became, who changed it and when.</summary>
public class AuditSampleChange
{
    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public SampleChangeKind Kind { get; set; }

    public required string Url { get; set; }

    /// <summary>The page's type after the change; before it for a removed page.</summary>
    public SamplePageType PageType { get; set; }

    /// <summary>The page's reason after the change; before it for a removed page.</summary>
    public SamplePageReason Reason { get; set; }

    public Guid? UserId { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
}
