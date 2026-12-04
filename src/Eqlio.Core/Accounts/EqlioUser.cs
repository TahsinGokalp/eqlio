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
}
