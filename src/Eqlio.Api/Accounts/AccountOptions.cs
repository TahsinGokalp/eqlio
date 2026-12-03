namespace Eqlio.Api.Accounts;

/// <summary>Settings under the <c>Accounts</c> configuration section.</summary>
public class AccountOptions
{
    public const string Section = "Accounts";

    /// <summary>Sign-in, setup and password-change requests allowed per client address in one window.</summary>
    public int AttemptLimit { get; set; } = 10;

    public TimeSpan AttemptWindow { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Failed passwords in a row before the account is locked.</summary>
    public int MaxFailedAttempts { get; set; } = 5;

    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(15);

    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(8);

    /// <summary>Requests allowed per API token in one <see cref="TokenRequestWindow"/>.</summary>
    public int TokenRequestLimit { get; set; } = 120;

    public TimeSpan TokenRequestWindow { get; set; } = TimeSpan.FromMinutes(1);
}
