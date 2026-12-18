namespace Eqlio.Core.Accounts;

/// <summary>How the connection to the directory is protected.</summary>
public enum LdapSecurity
{
    /// <summary>TLS from the first byte (LDAPS, usually port 636).</summary>
    Ldaps,

    /// <summary>A plain connection that is switched to TLS before anything is sent (usually port 389).</summary>
    StartTls,

    /// <summary>No encryption: passwords cross the network readable. Only for a directory on the same host or network segment.</summary>
    None,
}

/// <summary>Where a user's groups are read from.</summary>
public enum LdapGroupSource
{
    /// <summary>Groups are not read; roles and teams are not taken from the directory.</summary>
    None,

    /// <summary>An attribute of the user's entry lists the groups' names (for example <c>memberOf</c>).</summary>
    Attribute,

    /// <summary>The groups are searched for with a filter that names the user (for example <c>member={dn}</c>).</summary>
    Search,
}

/// <summary>
/// The LDAP directory (for example Active Directory or OpenLDAP) users may sign in with, next to the single sign-on
/// providers. A single row; without it, or while it is turned off, the sign-in page does not offer it. Eqlio looks the
/// user up with a service account and checks the password by binding as the user; the password is never stored.
/// </summary>
public class LdapSettings : ISingleSignOnAccountRules
{
    public const int SingletonId = 1;
    public const int HostMaxLength = 253;
    public const int DnMaxLength = 1000;
    public const int FilterMaxLength = 1000;
    public const int AttributeMaxLength = 100;
    public const int PasswordMaxLength = 1000;
    public const int CertificateMaxLength = 20_000;

    /// <summary>The placeholder in <see cref="UserFilter"/> and <see cref="GroupFilter"/> for what the user typed, escaped.</summary>
    public const string UserNamePlaceholder = "{username}";

    /// <summary>The placeholder in <see cref="GroupFilter"/> for the user's distinguished name, escaped.</summary>
    public const string DnPlaceholder = "{dn}";

    /// <summary>Always <see cref="SingletonId"/>.</summary>
    public int Id { get; set; } = SingletonId;

    /// <summary>The sign-in page offers the directory only while this is on.</summary>
    public bool Enabled { get; set; }

    public required string Host { get; set; }

    public int Port { get; set; } = 636;

    public LdapSecurity Security { get; set; } = LdapSecurity.Ldaps;

    /// <summary>The server's certificate must be valid for <see cref="Host"/> and trusted. Off only for testing.</summary>
    public bool VerifyCertificate { get; set; } = true;

    /// <summary>
    /// A CA certificate (PEM) trusted for the directory in addition to the system's, for a directory whose certificate
    /// comes from the organisation's own CA.
    /// </summary>
    public string? TrustedCertificate { get; set; }

    /// <summary>The service account that looks users up, as a distinguished name (or <c>user@domain</c> for Active Directory).</summary>
    public required string BindDn { get; set; }

    /// <summary>The service account's password, encrypted with <see cref="Ai.SecretProtector"/>.</summary>
    public string? BindPasswordCipher { get; set; }

    /// <summary>Where users are searched for (the whole subtree).</summary>
    public required string SearchBase { get; set; }

    /// <summary>The filter that finds one user; <see cref="UserNamePlaceholder"/> stands for what they typed.</summary>
    public string UserFilter { get; set; } = "(&(objectClass=inetOrgPerson)(uid={username}))";

    public string EmailAttribute { get; set; } = "mail";

    /// <summary>The attribute with the user's name; shown when testing a user and written to the server log only.</summary>
    public string? NameAttribute { get; set; } = "cn";

    /// <summary>
    /// The directory checks the e-mail addresses it holds, so an address may link an existing account or create one.
    /// Off when users can change their own address in the directory.
    /// </summary>
    public bool TrustEmail { get; set; } = true;

    public LdapGroupSource GroupSource { get; set; } = LdapGroupSource.None;

    /// <summary>For <see cref="LdapGroupSource.Attribute"/>: the user's attribute that lists the groups.</summary>
    public string GroupAttribute { get; set; } = "memberOf";

    /// <summary>For <see cref="LdapGroupSource.Search"/>: where groups are searched for; <see cref="SearchBase"/> when null.</summary>
    public string? GroupSearchBase { get; set; }

    /// <summary>For <see cref="LdapGroupSource.Search"/>: the filter that finds the user's groups.</summary>
    public string GroupFilter { get; set; } = "(&(objectClass=groupOfNames)(member={dn}))";

    public SingleSignOnSignUp SignUp { get; set; } = SingleSignOnSignUp.Closed;

    public List<string> AllowedDomains { get; set; } = [];

    public List<SingleSignOnRoleMapping> RoleMappings { get; set; } = [];

    /// <summary>Sign-in with an Eqlio password is refused while this is on; first-run setup is not affected.</summary>
    public bool LocalSignInDisabled { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Group names are the role values; null while groups are not read.</summary>
    string? ISingleSignOnAccountRules.GroupClaim => GroupSource == LdapGroupSource.None ? null : "groups";
}
