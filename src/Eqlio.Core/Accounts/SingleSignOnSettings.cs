namespace Eqlio.Core.Accounts;

/// <summary>Who may get an account the first time they sign in through the identity provider.</summary>
public enum SingleSignOnSignUp
{
    /// <summary>Only users who already have an account (or an open invitation) may sign in.</summary>
    Closed,

    /// <summary>Anyone the provider signs in with a verified e-mail address gets an account.</summary>
    Open,

    /// <summary>Only verified e-mail addresses of the listed domains get an account.</summary>
    AllowedDomains,
}

/// <summary>A value of the provider's group or role claim and the role it gives.</summary>
public class SingleSignOnRoleMapping
{
    public required string Value { get; set; }

    /// <summary>Viewer, member or admin; owners are only made in Eqlio.</summary>
    public UserRole Role { get; set; }
}

/// <summary>
/// The OpenID Connect provider users may sign in with (one per installation). A single row; without it, or while
/// it is turned off, only local accounts sign in.
/// </summary>
public class SingleSignOnSettings : ISingleSignOnAccountRules
{
    public const int SingletonId = 1;
    public const int UrlMaxLength = 2000;
    public const int ClientIdMaxLength = 500;
    public const int ClientSecretMaxLength = 2000;
    public const int ScopesMaxLength = 500;
    public const int ClaimMaxLength = 200;
    public const int MaxDomains = 50;
    public const int MaxRoleMappings = 50;

    /// <summary>Always <see cref="SingletonId"/>.</summary>
    public int Id { get; set; } = SingletonId;

    /// <summary>The sign-in page offers the provider only while this is on.</summary>
    public bool Enabled { get; set; }

    /// <summary>The provider's discovery document (<c>…/.well-known/openid-configuration</c>).</summary>
    public required string DiscoveryUrl { get; set; }

    public required string ClientId { get; set; }

    /// <summary>The client secret, encrypted with <see cref="Ai.SecretProtector"/>; null for a public client.</summary>
    public string? ClientSecretCipher { get; set; }

    /// <summary>Space-separated scopes; always contains <c>openid</c>.</summary>
    public string Scopes { get; set; } = "openid profile email";

    public SingleSignOnSignUp SignUp { get; set; } = SingleSignOnSignUp.Closed;

    /// <summary>Lower-case e-mail domains for <see cref="SingleSignOnSignUp.AllowedDomains"/>.</summary>
    public List<string> AllowedDomains { get; set; } = [];

    /// <summary>
    /// The claim that carries the user's groups or roles, for example <c>groups</c>; a dotted path reads a nested
    /// value (<c>realm_access.roles</c>). Null when roles are not taken from the provider.
    /// </summary>
    public string? RoleClaim { get; set; }

    public List<SingleSignOnRoleMapping> RoleMappings { get; set; } = [];

    /// <summary>Sign-in with a password is refused while this is on; first-run setup is not affected.</summary>
    public bool LocalSignInDisabled { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    string? ISingleSignOnAccountRules.GroupClaim => RoleClaim;
}
