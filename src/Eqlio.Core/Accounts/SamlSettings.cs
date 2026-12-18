namespace Eqlio.Core.Accounts;

/// <summary>
/// The rules both single sign-on protocols share for finding, linking and creating accounts and for mapping groups to
/// roles and teams.
/// </summary>
public interface ISingleSignOnAccountRules
{
    SingleSignOnSignUp SignUp { get; }

    /// <summary>Lower-case e-mail domains for <see cref="SingleSignOnSignUp.AllowedDomains"/>.</summary>
    List<string> AllowedDomains { get; }

    /// <summary>The claim or attribute that carries the user's groups or roles; null when roles are not taken from the provider.</summary>
    string? GroupClaim { get; }

    List<SingleSignOnRoleMapping> RoleMappings { get; }
}

/// <summary>
/// The SAML 2.0 identity provider users may sign in with (one per installation, next to the OpenID Connect provider).
/// A single row; without it, or while it is turned off, the sign-in page does not offer it.
/// </summary>
public class SamlSettings : ISingleSignOnAccountRules
{
    public const int SingletonId = 1;
    public const int UrlMaxLength = 2000;
    public const int MetadataMaxLength = 1_000_000;
    public const int EntityIdMaxLength = 1000;
    public const int AttributeMaxLength = 300;

    /// <summary>Always <see cref="SingletonId"/>.</summary>
    public int Id { get; set; } = SingletonId;

    /// <summary>The sign-in page offers the provider only while this is on.</summary>
    public bool Enabled { get; set; }

    /// <summary>Where the provider's metadata is read from; null when it was uploaded as a file.</summary>
    public string? MetadataUrl { get; set; }

    /// <summary>The provider's metadata as last read or uploaded. Its signing certificates are the only ones trusted.</summary>
    public required string MetadataXml { get; set; }

    /// <summary>When <see cref="MetadataXml"/> was last read from <see cref="MetadataUrl"/> or uploaded.</summary>
    public DateTimeOffset MetadataReadAt { get; set; }

    /// <summary>The provider's entity ID, from the metadata; the issuer every response and assertion must name.</summary>
    public required string IdpEntityId { get; set; }

    /// <summary>
    /// The attribute that carries the e-mail address; the name ID is used when it is missing and has the e-mail
    /// address format.
    /// </summary>
    public string EmailAttribute { get; set; } = "email";

    /// <summary>The attribute that carries the user's name; read for the security log only.</summary>
    public string? NameAttribute { get; set; }

    /// <summary>The attribute that carries the user's groups or roles; null when roles are not taken from the provider.</summary>
    public string? RoleAttribute { get; set; }

    /// <summary>
    /// The provider checks the e-mail addresses it sends, so an address may link an existing account or create one.
    /// SAML has no standard way to say an address was verified; this is the owner's statement about their provider.
    /// </summary>
    public bool TrustEmail { get; set; } = true;

    public SingleSignOnSignUp SignUp { get; set; } = SingleSignOnSignUp.Closed;

    public List<string> AllowedDomains { get; set; } = [];

    public List<SingleSignOnRoleMapping> RoleMappings { get; set; } = [];

    /// <summary>Sign-in with a password is refused while this is on; first-run setup is not affected.</summary>
    public bool LocalSignInDisabled { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    string? ISingleSignOnAccountRules.GroupClaim => RoleAttribute;
}

/// <summary>
/// The ID of an assertion Eqlio has accepted, kept until it expires so the same assertion cannot be used again, even
/// on another copy of the API.
/// </summary>
public class SamlAssertionUse
{
    public const int IdMaxLength = 64;

    /// <summary>Lower-case hexadecimal SHA-256 hash of the provider's entity ID and the assertion's ID.</summary>
    public required string Id { get; set; }

    /// <summary>After this the assertion is refused as expired anyway, so the row may go.</summary>
    public DateTimeOffset ExpiresAt { get; set; }
}
