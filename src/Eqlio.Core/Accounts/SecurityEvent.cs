namespace Eqlio.Core.Accounts;

/// <summary>
/// A record of an important change: a user's role, access or account, or a stored secret. Kept when the users it
/// names are deleted, by their e-mail addresses.
/// </summary>
public class SecurityEvent
{
    public const int EmailMaxLength = 256;
    public const int DetailMaxLength = 500;

    public long Id { get; set; }

    public DateTimeOffset At { get; set; }

    public SecurityEventKind Kind { get; set; }

    /// <summary>The user who made the change; null once that user is deleted.</summary>
    public Guid? ActorId { get; set; }

    public string? ActorEmail { get; set; }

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
}
