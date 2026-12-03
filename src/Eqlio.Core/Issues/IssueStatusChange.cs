namespace Eqlio.Core.Issues;

/// <summary>Why an issue's status or note changed.</summary>
public enum IssueStatusCause
{
    /// <summary>A person changed it.</summary>
    Manual,

    /// <summary>A scan found the issue again after it had been fixed, so it is open again.</summary>
    FoundAgain,

    /// <summary>A completed scan checked every page the issue was last found on and did not find it, so it is fixed.</summary>
    NotFound,
}

/// <summary>One change of an issue's status or note: who or which scan made it, and when.</summary>
public class IssueStatusChange
{
    public long Id { get; set; }

    public long IssueId { get; set; }

    public IssueStatus FromStatus { get; set; }

    public IssueStatus ToStatus { get; set; }

    /// <summary>Whether the note was changed; <see cref="Note"/> is then the new note (empty when it was removed).</summary>
    public bool NoteChanged { get; set; }

    public string? Note { get; set; }

    /// <summary>Whether the review decision was changed; <see cref="Review"/> is then the new one (empty when it was removed).</summary>
    public bool ReviewChanged { get; set; }

    public IssueReview? Review { get; set; }

    public IssueStatusCause Cause { get; set; }

    /// <summary>The person who made a manual change; empty for changes made by a scan, or once the account is deleted.</summary>
    public Guid? UserId { get; set; }

    /// <summary>The scan that made an automatic change; empty for manual changes, or once the scan is deleted.</summary>
    public Guid? ScanId { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
}
