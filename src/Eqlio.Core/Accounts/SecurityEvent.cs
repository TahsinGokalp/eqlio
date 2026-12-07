namespace Eqlio.Core.Accounts;

/// <summary>
/// An entry of the audit log: a sign-in, or an important change such as a user's role, access or account, a project,
/// a stored secret or deleted data. Entries are only ever added; nothing in the API changes or deletes them, and they
/// go only when they are older than the audit log's retention period. Kept when the users they name are deleted, by
/// their e-mail addresses (see <c>docs/audit-log.md</c>).
/// </summary>
public class SecurityEvent
{
    public const int EmailMaxLength = 256;
    public const int DetailMaxLength = 500;
    public const int TokenNameMaxLength = 100;
    public const int IpAddressMaxLength = 45;
    public const int RecordTypeMaxLength = 32;
    public const int RecordIdMaxLength = 64;
    public const int ChangeMaxLength = 2000;

    public long Id { get; set; }

    public DateTimeOffset At { get; set; }

    public SecurityEventKind Kind { get; set; }

    /// <summary>The user who made the change; null once that user is deleted.</summary>
    public Guid? ActorId { get; set; }

    public string? ActorEmail { get; set; }

    /// <summary>The API token the change was made with; null for a session.</summary>
    public Guid? ActorTokenId { get; set; }

    /// <summary>The name of that token, kept when the token is deleted.</summary>
    public string? ActorTokenName { get; set; }

    /// <summary>The client's address, unless the audit log is set not to keep addresses.</summary>
    public string? IpAddress { get; set; }

    /// <summary>The kind of record the entry is about, for example <c>project</c>, <c>scan</c> or <c>apiToken</c>.</summary>
    public string? RecordType { get; set; }

    /// <summary>The id of that record.</summary>
    public string? RecordId { get; set; }

    /// <summary>The changed fields as they were, as a JSON object; secret values are masked.</summary>
    public string? Before { get; set; }

    /// <summary>The changed fields as they are now, as a JSON object; secret values are masked.</summary>
    public string? After { get; set; }

    /// <summary>The user the change was about, for changes to users.</summary>
    public Guid? TargetUserId { get; set; }

    public string? TargetEmail { get; set; }

    /// <summary>The project the change was about, for project secrets.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>What changed, in English, never with a secret: for example <c>member → admin</c> or a provider's name.</summary>
    public string? Detail { get; set; }
}

public enum SecurityEventKind
{
    UserInvited,
    InvitationRenewed,
    InvitationAccepted,
    RoleChanged,
    UserDisabled,
    UserEnabled,
    UserDeleted,
    AiProviderCreated,
    AiProviderChanged,
    AiProviderDeleted,
    MailSettingsChanged,
    MailSettingsDeleted,
    SiteAuthenticationChanged,
    SiteAuthenticationDeleted,
    FlowSecretsChanged,
    WebhookCreated,
    WebhookChanged,
    WebhookDeleted,
    SingleSignOnChanged,
    SingleSignOnDeleted,
    SingleSignOnUserCreated,
    SingleSignOnLinked,
    SingleSignOnRoleChanged,
    LocalSignInEnabledFromCommandLine,
    PasswordResetFromCommandLine,
    ReportShareCreated,
    ReportShareRevoked,
    SignedIn,
    SignInFailed,
    PasswordChanged,
    ApiTokenCreated,
    ApiTokenRevoked,
    ProjectCreated,
    ProjectChanged,
    ProjectDeleted,
    FlowCreated,
    FlowChanged,
    FlowDeleted,
    AuditLocked,
    AuditDeleted,
    ScanDeleted,
    ProjectScansDeleted,
    ReportDeleted,
    RetentionChanged,
    ScanDataCleanedUp,
    AuditLogSettingsChanged,
    IssueTrackerChanged,
    IssueTrackerDeleted,
    TeamCreated,
    TeamChanged,
    TeamDeleted,
    TeamMembershipChanged,
}
