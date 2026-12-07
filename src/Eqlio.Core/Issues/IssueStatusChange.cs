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

    /// <summary>The assignee's account was disabled, so the issue became unassigned.</summary>
    AccountDisabled,

    /// <summary>The assignee's account was deleted, so the issue became unassigned.</summary>
    AccountDeleted,

    /// <summary>
    /// The assignee can no longer work on the project (they left its team, or it moved to a team they are not in),
    /// so the issue became unassigned.
    /// </summary>
    AccessRemoved,
}

/// <summary>One change of an issue's status, note, review decision or assignee: who or which scan made it, and when.</summary>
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

    /// <summary>
    /// Whether the assignee was changed; <see cref="FromAssigneeId"/> and <see cref="ToAssigneeId"/> are then the
    /// people before and after (empty for unassigned, or once the account is deleted).
    /// </summary>
    public bool AssignmentChanged { get; set; }

    public Guid? FromAssigneeId { get; set; }

    public Guid? ToAssigneeId { get; set; }

    public IssueStatusCause Cause { get; set; }

    /// <summary>The person who made a manual change; empty for changes made by a scan, or once the account is deleted.</summary>
    public Guid? UserId { get; set; }

    /// <summary>The scan that made an automatic change; empty for manual changes, or once the scan is deleted.</summary>
    public Guid? ScanId { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
}
