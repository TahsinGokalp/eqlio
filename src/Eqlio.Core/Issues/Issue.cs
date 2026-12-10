using Eqlio.Core.Scans;

namespace Eqlio.Core.Issues;

/// <summary>Where an issue comes from.</summary>
public enum IssueSource
{
    /// <summary>Found by the rule engine in a scan.</summary>
    Scan,

    /// <summary>Recorded by a person from a failed criterion of a manual audit.</summary>
    Manual,
}

/// <summary>
/// One issue of a project: a rule failing on one element, wherever and however often it is found. Every finding
/// (<see cref="ScanIssue"/>, one per scan, page and element, with the viewports it was found in) is an occurrence of
/// the issue with the same fingerprint, so an error in a shared header is one issue with an occurrence on each page,
/// and a later scan adds occurrences to the same issue.
/// </summary>
public class Issue
{
    public long Id { get; set; }

    public Guid ProjectId { get; set; }

    /// <summary>The SHA-256 of <see cref="Signature"/> in hexadecimal; unique within a project.</summary>
    public required string Fingerprint { get; set; }

    /// <summary>The normalised kind, rule, element path and markup the fingerprint is computed from.</summary>
    public required string Signature { get; set; }

    /// <summary>
    /// The kind the engine reported last; it is not part of the fingerprint, so an element that turns from undecided
    /// into a failure (or back) stays this issue and the kind follows. A <see cref="ScanIssueKind.NeedsReview"/> issue
    /// keeps it after a person decided it is a <see cref="IssueReview.Problem"/>; its occurrences then count as violations.
    /// </summary>
    public ScanIssueKind Kind { get; set; }

    /// <summary>A person's decision on an issue the engine could not decide on; empty while there is none.</summary>
    public IssueReview? Review { get; set; }

    public required string RuleId { get; set; }

    public DateTimeOffset FirstSeenAt { get; set; }

    public DateTimeOffset LastSeenAt { get; set; }

    /// <summary>The scan that last found the issue; empty once that scan is deleted.</summary>
    public Guid? LastScanId { get; set; }

    /// <summary>Open, fixed, ignored or a false positive; see <see cref="IssueStatusRules"/> for how scans change it.</summary>
    public IssueStatus Status { get; set; } = IssueStatus.Open;

    /// <summary>A note about the issue, for example why it is ignored.</summary>
    public string? Note { get; set; }

    /// <summary>When the status or the note last changed; empty while neither ever has.</summary>
    public DateTimeOffset? StatusChangedAt { get; set; }

    /// <summary>
    /// When a scan found the issue again after it had been counted as fixed. Cleared when the status is changed by
    /// hand or the issue is fixed again.
    /// </summary>
    public DateTimeOffset? ReopenedAt { get; set; }

    /// <summary>
    /// Whether the issue was found by a scan or recorded by hand. A manual issue has no occurrences and no scan; its
    /// <see cref="RuleId"/> is <see cref="ManualRuleId"/>, and scans never change its status.
    /// </summary>
    public IssueSource Source { get; set; } = IssueSource.Scan;

    /// <summary>The audit a manual issue was recorded in; empty for scan issues or once the audit is deleted.</summary>
    public Guid? AuditId { get; set; }

    /// <summary>The success criterion a manual issue fails, for example <c>2.1.2</c>.</summary>
    public string? Criterion { get; set; }

    /// <summary>A manual issue's short description.</summary>
    public string? Title { get; set; }

    /// <summary>The page a manual issue is on, if it names one.</summary>
    public string? PageUrl { get; set; }

    /// <summary>The element a manual issue concerns, as a CSS selector, if it names one.</summary>
    public string? Selector { get; set; }

    /// <summary>A manual issue's severity: <c>critical</c>, <c>serious</c>, <c>moderate</c> or <c>minor</c>.</summary>
    public string? Impact { get; set; }

    /// <summary>
    /// For a manual issue recorded from an observation of an assistive technology or user test session, that session;
    /// empty otherwise or once the session is deleted.
    /// </summary>
    public long? TestSessionId { get; set; }

    /// <summary>The task of <see cref="TestSessionId"/> the observation was made in, if one was named.</summary>
    public long? TestTaskId { get; set; }

    /// <summary>
    /// For a manual issue recorded from an AI review finding a person accepted, the kind of review; it stays when the
    /// finding is deleted with its scan, so the issue keeps saying where it came from.
    /// </summary>
    public Ai.Review.AiReviewKind? AiReview { get; set; }

    /// <summary>The AI review finding the issue was recorded from; empty otherwise or once the finding is deleted.</summary>
    public long? AiReviewFindingId { get; set; }

    /// <summary>The person the issue is assigned to; empty while it is unassigned.</summary>
    public Guid? AssigneeId { get; set; }

    public List<ScanIssue> Occurrences { get; set; } = [];

    public List<IssueStatusChange> StatusChanges { get; set; } = [];

    public const int SignatureMaxLength = 4000;

    public const int NoteMaxLength = 2000;

    public const int TitleMaxLength = 300;

    public const int SelectorMaxLength = 2000;

    /// <summary>The rule id of manual issues, which no rule engine rule has.</summary>
    public const string ManualRuleId = "manual";
}
