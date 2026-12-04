namespace Eqlio.Api.Accounts;

/// <summary>Settings under the <c>Accounts</c> configuration section.</summary>
public class AccountOptions
{
    public const string Section = "Accounts";

    /// <summary>Sign-in, setup and password-change requests allowed per client address in one window.</summary>
    public int AttemptLimit { get; set; } = 10;

    public TimeSpan AttemptWindow { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Failed passwords from one client address before that address may no longer sign in to the account for
    /// <see cref="LockoutDuration"/>. Other addresses can still sign in, so someone who knows an e-mail address
    /// cannot keep its owner out.
    /// </summary>
    public int MaxFailedAttempts { get; set; } = 5;

    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Failed passwords in a row, from any addresses, before the whole account is locked for
    /// <see cref="LockoutDuration"/>; a backstop against guessing from many addresses.
    /// </summary>
    public int AccountLockoutAttempts { get; set; } = 50;

    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(8);

    /// <summary>Requests allowed per API token in one <see cref="TokenRequestWindow"/>.</summary>
    public int TokenRequestLimit { get; set; } = 120;

    public TimeSpan TokenRequestWindow { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Unknown, revoked or expired API tokens allowed per client address in one <see cref="InvalidTokenWindow"/>;
    /// after that, token requests from the address get <c>429</c> without being looked up.
    /// </summary>
    public int InvalidTokenLimit { get; set; } = 20;

    public TimeSpan InvalidTokenWindow { get; set; } = TimeSpan.FromMinutes(1);
}
