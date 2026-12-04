using Eqlio.Core.Scans;

namespace Eqlio.Core.Issues;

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

    public List<ScanIssue> Occurrences { get; set; } = [];

    public List<IssueStatusChange> StatusChanges { get; set; } = [];

    public const int SignatureMaxLength = 4000;

    public const int NoteMaxLength = 2000;
}
