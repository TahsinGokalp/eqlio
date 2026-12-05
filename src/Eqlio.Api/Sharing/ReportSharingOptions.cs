namespace Eqlio.Api.Sharing;

/// <summary>Settings under the <c>ReportSharing</c> configuration section.</summary>
public class ReportSharingOptions
{
    public const string Section = "ReportSharing";

    /// <summary>
    /// Whether reports may be shared by link. Off, no link can be created and every existing link answers 404; the
    /// links are kept and work again once it is turned back on.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Unknown, expired or revoked links allowed per client address in one <see cref="InvalidLinkWindow"/>.</summary>
    public int InvalidLinkLimit { get; set; } = 20;

    public TimeSpan InvalidLinkWindow { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Wrong passwords for one link from one client address before the address is blocked for <see cref="PasswordLockout"/>.</summary>
    public int PasswordAttemptLimit { get; set; } = 5;

    /// <summary>Wrong passwords for one link from any addresses before the link itself is blocked for <see cref="PasswordLockout"/>.</summary>
    public int LinkPasswordAttemptLimit { get; set; } = 50;

    public TimeSpan PasswordLockout { get; set; } = TimeSpan.FromMinutes(15);
}
