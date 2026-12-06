using Microsoft.AspNetCore.Identity;

namespace Eqlio.Core.Accounts;

/// <summary>A local user account. Sign-in uses the e-mail address, which is also the user name.</summary>
public class EqlioUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>What the user may do in the installation.</summary>
    public UserRole Role { get; set; } = UserRole.Viewer;

    /// <summary>When the account was disabled; a disabled account cannot sign in and its tokens are refused.</summary>
    public DateTimeOffset? DisabledAt { get; set; }

    /// <summary>
    /// Lower-case hexadecimal SHA-256 hash of the open invitation's secret; null once the invitation is accepted or
    /// for an account that was never invited.
    /// </summary>
    public string? InvitationHash { get; set; }

    /// <summary>When the open invitation stops working.</summary>
    public DateTimeOffset? InvitationExpiresAt { get; set; }

    /// <summary>The user who sent the invitation, if any.</summary>
    public Guid? InvitedBy { get; set; }

    /// <summary>
    /// Whether the user gets an e-mail when an issue is assigned to them or a comment mentions them (when a mail
    /// server is set up). On by default.
    /// </summary>
    public bool IssueNotifications { get; set; } = true;

    /// <summary>The language of the e-mails the user gets about issues: en, tr, de, fr, es, it, nl, pt or pl; empty for English.</summary>
    public string? MailLanguage { get; set; }

    public const int MailLanguageMaxLength = 8;

    /// <summary>Whether the user gets the weekly digest e-mail (when a mail server is set up). Off by default.</summary>
    public bool WeeklyDigest { get; set; }

    /// <summary>Whether the weekly digest is sent even in a week in which nothing changed in the user's projects.</summary>
    public bool DigestWhenQuiet { get; set; }

    /// <summary>The projects the weekly digest covers; empty for every project the user can see.</summary>
    public List<Guid> DigestProjects { get; set; } = [];
}
