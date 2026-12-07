namespace Eqlio.Core.Trackers;

/// <summary>The issue tracking services Eqlio can open issues in.</summary>
public enum IssueTrackerKind
{
    /// <summary>GitHub or GitHub Enterprise Server: issues of one repository.</summary>
    GitHub,

    /// <summary>GitLab, on gitlab.com or a self-managed instance: issues of one project.</summary>
    GitLab,

    /// <summary>Jira Cloud (REST API 3, signed in with an e-mail address and an API token).</summary>
    JiraCloud,

    /// <summary>Jira Data Center or Server (REST API 2, a personal access token).</summary>
    JiraDataCenter,

    /// <summary>Azure DevOps Services or Server: work items of one project.</summary>
    AzureDevOps,
}

/// <summary>What happens to the issue in the tracker when Eqlio's issue is fixed.</summary>
public enum IssueTrackerOnFixed
{
    /// <summary>A comment says it is fixed and the issue is closed.</summary>
    Close,

    /// <summary>Only a comment says it is fixed; people close it.</summary>
    Comment,

    /// <summary>Nothing is sent.</summary>
    Nothing,
}

/// <summary>Which person in the tracker an Eqlio user's issues are assigned to.</summary>
/// <param name="External">
/// The person in the tracker: a GitHub login, a GitLab user name, a Jira Cloud account id or Data Center user name, an
/// Azure DevOps user's e-mail address or unique name.
/// </param>
public sealed record IssueTrackerAssignee(Guid UserId, string External);

/// <summary>
/// The connection of a project to its issue tracker (see <c>docs/issue-trackers.md</c>). A project has at most one. The
/// access token is encrypted with <see cref="Ai.SecretProtector"/> (<see cref="Ai.SecretProtector.IssueTrackerToken"/>)
/// and never sent back by the API.
/// </summary>
public class IssueTracker
{
    public const int UrlMaxLength = 512;
    public const int TargetMaxLength = 300;
    public const int UserNameMaxLength = 256;
    public const int TokenMaxLength = 1024;
    public const int IssueTypeMaxLength = 100;
    public const int LabelMaxLength = 50;
    public const int MaxLabels = 10;
    public const int MaxAssignees = 100;
    public const int ExternalUserMaxLength = 256;

    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public IssueTrackerKind Kind { get; set; }

    /// <summary>
    /// The address of the service: for a self-hosted one its own (<c>https://gitlab.example.org</c>), for Jira the site,
    /// for Azure DevOps Server the collection's server path. Empty for the public service's default.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Where issues are opened: <c>owner/repository</c> on GitHub, the project path (or id) on GitLab, the project key on
    /// Jira, <c>organization/project</c> on Azure DevOps.
    /// </summary>
    public required string Target { get; set; }

    /// <summary>The account's e-mail address on Jira Cloud, which signs in with it and the API token; empty elsewhere.</summary>
    public string? UserName { get; set; }

    /// <summary>The access token, encrypted; never sent back by the API.</summary>
    public required string TokenCipher { get; set; }

    /// <summary>The issue type on Jira (for example <c>Bug</c>) or work item type on Azure DevOps; empty elsewhere.</summary>
    public string? IssueType { get; set; }

    /// <summary>Labels every issue gets (tags on Azure DevOps).</summary>
    public List<string> Labels { get; set; } = [];

    /// <summary>Whether issues also get a label for their severity, such as <c>a11y:critical</c>.</summary>
    public bool SeverityLabels { get; set; }

    /// <summary>The tracker's person for each Eqlio user an issue may be assigned to.</summary>
    public List<IssueTrackerAssignee> Assignees { get; set; } = [];

    public IssueTrackerOnFixed OnFixed { get; set; } = IssueTrackerOnFixed.Close;

    /// <summary>Whether a scan's new critical issues are opened in the tracker on their own.</summary>
    public bool AutoOpenCritical { get; set; }

    public bool Enabled { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Where opening an issue in the tracker stands.</summary>
public enum TrackerLinkStatus
{
    /// <summary>Waiting for its first or next attempt.</summary>
    Pending,

    /// <summary>Opened in the tracker.</summary>
    Open,

    /// <summary>Every attempt failed, or the tracker refused it; it can be tried again by hand.</summary>
    Failed,
}

/// <summary>Where telling the tracker that the issue is fixed stands.</summary>
public enum TrackerFixStatus
{
    /// <summary>The issue is not fixed, or nothing is sent when it is.</summary>
    None,

    /// <summary>Waiting for its first or next attempt.</summary>
    Pending,

    /// <summary>The comment was written (and the issue closed, if so set).</summary>
    Done,

    /// <summary>Every attempt failed.</summary>
    Failed,
}

/// <summary>
/// The issue in the tracker that one Eqlio issue was opened as. An Eqlio issue has at most one (a unique index), so it is
/// never opened twice; the link stays when the connection is removed.
/// </summary>
public class IssueTrackerLink
{
    public const int ExternalIdMaxLength = 100;
    public const int ErrorMaxLength = 500;

    /// <summary>Attempts in all for one step (opening, or telling that it is fixed): the first and the retries.</summary>
    public const int MaxAttempts = 6;

    /// <summary>How long after a failed attempt the next one is made, by the number of attempts made so far.</summary>
    public static readonly IReadOnlyList<TimeSpan> RetryDelays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(2),
        TimeSpan.FromHours(6),
    ];

    public long Id { get; set; }

    public long IssueId { get; set; }

    public Guid ProjectId { get; set; }

    /// <summary>The connection it was opened through; empty once that is removed.</summary>
    public Guid? TrackerId { get; set; }

    /// <summary>The kind of tracker it was opened in.</summary>
    public IssueTrackerKind Kind { get; set; }

    public TrackerLinkStatus Status { get; set; } = TrackerLinkStatus.Pending;

    /// <summary>Whether the element's screenshot is attached (chosen by the person who opened it).</summary>
    public bool IncludeScreenshot { get; set; }

    /// <summary>Opened on its own for a scan's new critical issue, not by a person.</summary>
    public bool Automatic { get; set; }

    /// <summary>The person who asked for it; empty for an automatic one or once the person is deleted.</summary>
    public Guid? CreatedById { get; set; }

    /// <summary>The tracker's id: the issue number on GitHub, the iid on GitLab, the key on Jira, the work item id on Azure DevOps.</summary>
    public string? ExternalId { get; set; }

    /// <summary>The issue's address in the tracker.</summary>
    public string? Url { get; set; }

    /// <summary>Whether the tracker said the issue was closed when it was last asked; shown only, Eqlio's status does not follow it.</summary>
    public bool? ExternalClosed { get; set; }

    /// <summary>When the tracker was last asked about the issue's state.</summary>
    public DateTimeOffset? StateCheckedAt { get; set; }

    public TrackerFixStatus FixStatus { get; set; } = TrackerFixStatus.None;

    /// <summary>When the tracker was told the issue is fixed.</summary>
    public DateTimeOffset? FixedSentAt { get; set; }

    /// <summary>Attempts made at the current step.</summary>
    public int Attempts { get; set; }

    /// <summary>Why the last attempt failed, in English; empty after a success.</summary>
    public string? Error { get; set; }

    /// <summary>When the next attempt is due; empty when none is.</summary>
    public DateTimeOffset? NextAttemptAt { get; set; }

    /// <summary>Until when an attempt holds the link, so two jobs never open the same issue at once.</summary>
    public DateTimeOffset? LockedUntil { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
