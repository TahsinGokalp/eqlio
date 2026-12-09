using System.Collections.Specialized;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using ITfoxtec.Identity.Saml2;
using ITfoxtec.Identity.Saml2.Schemas;
using ITfoxtec.Identity.Saml2.Schemas.Metadata;
using Microsoft.IdentityModel.Tokens.Saml2;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Accounts;

/// <summary>Something went wrong between Eqlio and the SAML identity provider; the message is for the log, never for the user.</summary>
public sealed class SamlException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>The identity provider as its metadata describes it.</summary>
/// <param name="EntityId">The issuer every response and assertion must name.</param>
/// <param name="SingleSignOnUrl">Where the browser is sent with the authentication request (HTTP-Redirect binding).</param>
/// <param name="SigningCertificates">The only certificates whose signatures are accepted.</param>
public sealed record SamlIdentityProvider(string EntityId, Uri SingleSignOnUrl, IReadOnlyList<X509Certificate2> SigningCertificates, bool WantsSignedRequests);

/// <summary>Which attributes of the assertion carry what.</summary>
public sealed record SamlAttributeNames(string EmailAttribute, string? NameAttribute, string? RoleAttribute, bool TrustEmail);

/// <summary>A response that passed every check.</summary>
/// <param name="AssertionId">With the provider's entity ID it names the assertion, so it can be refused when it comes again.</param>
/// <param name="ExpiresAt">After this the assertion is refused as expired anyway.</param>
/// <param name="Name">The user's name, when the provider sends it.</param>
public sealed record SamlSignIn(ProviderIdentity Identity, string AssertionId, DateTimeOffset ExpiresAt, string? Name);

/// <summary>
/// The SAML 2.0 service provider: reads the identity provider's metadata, builds the authentication request and checks
/// the response. The provider is configured at run time, so the protocol steps are done here with the
/// ITfoxtec.Identity.Saml2 library (signature checks that resist XML signature wrapping, audience and lifetime) and the
/// checks the library leaves to its caller: the issuer of the assertion, the recipient, the request the response
/// answers and a bearer subject confirmation. Refusing an assertion that was already used is the caller's part,
/// because it needs the database.
/// </summary>
public sealed class SamlProvider(IHttpClientFactory httpClients, IOptions<SingleSignOnOptions> options)
{
    public const string AcsPath = "/api/auth/saml/acs";
    public const string MetadataPath = "/api/auth/saml/metadata";

    /// <summary>How far the provider's clock may be off from ours.</summary>
    public static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(3);

    private static readonly string[] SignatureAlgorithms =
    [
        Microsoft.IdentityModel.Tokens.SecurityAlgorithms.RsaSha256Signature,
        Microsoft.IdentityModel.Tokens.SecurityAlgorithms.RsaSha384Signature,
        Microsoft.IdentityModel.Tokens.SecurityAlgorithms.RsaSha512Signature,
    ];

    private const string BearerMethod = "urn:oasis:names:tc:SAML:2.0:cm:bearer";

    public bool RequireHttps => options.Value.RequireHttps;

    /// <summary>Reads metadata from <paramref name="url"/>; at most <see cref="Core.Accounts.SamlSettings.MetadataMaxLength"/> characters.</summary>
    public async Task<string> FetchMetadataAsync(string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !(uri.Scheme == Uri.UriSchemeHttps || (!RequireHttps && uri.Scheme == Uri.UriSchemeHttp)))
        {
            throw new SamlException("The metadata address must use HTTPS.");
        }

        try
        {
            using var response = await httpClients.CreateClient(OidcProvider.HttpClientName).GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new SamlException($"The metadata address answered {(int)response.StatusCode}.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var buffer = new char[Core.Accounts.SamlSettings.MetadataMaxLength + 1];
            var read = 0;
            int count;
            while (read < buffer.Length && (count = await reader.ReadAsync(buffer.AsMemory(read), cancellationToken)) > 0)
            {
                read += count;
            }

            if (read > Core.Accounts.SamlSettings.MetadataMaxLength)
            {
                throw new SamlException("The metadata is too large.");
            }

            return new string(buffer, 0, read);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new SamlException("The metadata could not be read: " + exception.Message, exception);
        }
    }

    /// <summary>The identity provider in <paramref name="metadataXml"/>, or why it cannot be used.</summary>
    public SamlIdentityProvider ReadMetadata(string metadataXml)
    {
        EntityDescriptor descriptor;
        try
        {
            descriptor = new EntityDescriptor().ReadIdPSsoDescriptor(metadataXml);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new SamlException("The metadata is not SAML 2.0 metadata: " + exception.Message, exception);
        }

        if (descriptor.IdPSsoDescriptor is not { } idp || string.IsNullOrWhiteSpace(descriptor.EntityId))
        {
            throw new SamlException("The metadata describes no identity provider.");
        }

        var certificates = idp.SigningCertificates?.ToList() ?? [];
        if (certificates.Count == 0)
        {
            throw new SamlException("The metadata has no signing certificate.");
        }

        var sso = idp.SingleSignOnServices?.FirstOrDefault(s => s.Binding == ProtocolBindings.HttpRedirect)
            ?? throw new SamlException("The identity provider has no single sign-on address with the HTTP-Redirect binding.");
        if (!(sso.Location.Scheme == Uri.UriSchemeHttps || (!RequireHttps && sso.Location.Scheme == Uri.UriSchemeHttp)))
        {
            throw new SamlException("The single sign-on address must use HTTPS.");
        }

        return new SamlIdentityProvider(descriptor.EntityId, sso.Location, certificates, idp.WantAuthnRequestsSigned ?? false);
    }

    /// <summary>Where the browser goes to sign in, and the ID of the request the response must answer.</summary>
    public static (Uri Location, string RequestId) AuthenticationRequest(SamlIdentityProvider idp, string spEntityId, string acsUrl)
    {
        var config = Configuration(idp, spEntityId);
        var request = new Saml2AuthnRequest(config)
        {
            AssertionConsumerServiceUrl = new Uri(acsUrl),
            ProtocolBinding = ProtocolBindings.HttpPost,
        };
        var binding = new ITfoxtec.Identity.Saml2.Saml2RedirectBinding();
        binding.Bind(request);
        return (binding.RedirectLocation, request.IdAsString);
    }

    /// <summary>
    /// Checks the response posted to the assertion consumer service and returns the user it signs in.
    /// </summary>
    /// <param name="requestId">The ID of the request this browser started; a response to any other request is refused.</param>
    public static SamlSignIn ReadResponse(
        NameValueCollection form, SamlIdentityProvider idp, string spEntityId, string acsUrl, string requestId, SamlAttributeNames attributes, DateTimeOffset now)
    {
        var config = Configuration(idp, spEntityId);
        var request = new ITfoxtec.Identity.Saml2.Http.HttpRequest { Method = "POST", Form = form, Query = [] };

        // An answer without an assertion (the user cancelled, or the provider refused) cannot pass the signature check
        // below; its status, read without trusting it, only picks the message the user sees.
        if (StatusOf(form) is { } status && status != StatusSuccess)
        {
            throw new SamlStatusException(status);
        }

        var response = new Saml2AuthnResponse(config);
        try
        {
            new ITfoxtec.Identity.Saml2.Saml2PostBinding().Unbind(request, response);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Unsigned, signed by another key, wrapped, expired, for another audience, malformed: the library refuses.
            throw new SamlException("The response was refused: " + exception.Message, exception);
        }

        if (response.Status != Saml2StatusCodes.Success)
        {
            throw new SamlStatusException(response.Status.ToString());
        }

        if (response.InResponseTo?.Value is not { } inResponseTo || !OidcProvider.FixedTimeEquals(inResponseTo, requestId))
        {
            throw new SamlException("The response does not answer the request this browser started.");
        }

        if (response.Destination is { } destination && !string.Equals(destination.OriginalString, acsUrl, StringComparison.Ordinal))
        {
            throw new SamlException($"The response is for {destination}, not for this installation.");
        }

        if (response.Issuer is { } responseIssuer && !string.Equals(responseIssuer, idp.EntityId, StringComparison.Ordinal))
        {
            throw new SamlException("The response comes from another identity provider.");
        }

        var assertion = response.Saml2SecurityToken?.Assertion ?? throw new SamlException("The response carries no assertion.");
        if (!string.Equals(assertion.Issuer?.Value, idp.EntityId, StringComparison.Ordinal))
        {
            throw new SamlException("The assertion comes from another identity provider.");
        }

        // The library checks the audience only when the assertion restricts it; an assertion for anyone is not taken.
        var restrictions = assertion.Conditions?.AudienceRestrictions;
        if (restrictions is null || restrictions.Count == 0
            || restrictions.Any(r => !r.Audiences.Contains(spEntityId, StringComparer.Ordinal)))
        {
            throw new SamlException("The assertion is not restricted to this installation.");
        }

        var confirmation = assertion.Subject?.SubjectConfirmations.FirstOrDefault(c =>
            c.Method?.OriginalString == BearerMethod
            && c.SubjectConfirmationData is { } data
            && string.Equals(data.Recipient?.OriginalString, acsUrl, StringComparison.Ordinal)
            && (data.InResponseTo is null || OidcProvider.FixedTimeEquals(data.InResponseTo.Value, requestId))
            && data.NotOnOrAfter is { } notOnOrAfter && new DateTimeOffset(DateTime.SpecifyKind(notOnOrAfter, DateTimeKind.Utc)) + ClockSkew > now
            && (data.NotBefore is not { } notBefore || new DateTimeOffset(DateTime.SpecifyKind(notBefore, DateTimeKind.Utc)) - ClockSkew <= now));
        if (confirmation is null)
        {
            throw new SamlException("The assertion has no bearer confirmation for this installation's address that is still valid.");
        }

        if (assertion.Conditions?.NotOnOrAfter is { } conditionsEnd && new DateTimeOffset(DateTime.SpecifyKind(conditionsEnd, DateTimeKind.Utc)) + ClockSkew <= now)
        {
            throw new SamlException("The assertion has expired.");
        }

        if (assertion.Conditions?.NotBefore is { } conditionsStart && new DateTimeOffset(DateTime.SpecifyKind(conditionsStart, DateTimeKind.Utc)) - ClockSkew > now)
        {
            throw new SamlException("The assertion is not valid yet.");
        }

        var nameId = assertion.Subject?.NameId;
        if (nameId is null || string.IsNullOrWhiteSpace(nameId.Value))
        {
            throw new SamlException("The assertion names no subject.");
        }

        if (nameId.Format == NameIdentifierFormats.Transient)
        {
            // A transient name changes at every sign-in, so it cannot link an account for good.
            throw new SamlException("The name ID is transient; set the provider to send a persistent, e-mail or unspecified name ID.");
        }

        var values = assertion.Statements.OfType<Saml2AttributeStatement>().SelectMany(s => s.Attributes).ToList();
        IReadOnlyList<string> Values(string? name) => name is null
            ? []
            : values.Where(a => string.Equals(a.Name, name, StringComparison.Ordinal) || string.Equals(a.FriendlyName, name, StringComparison.Ordinal))
                .SelectMany(a => a.Values).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).Distinct(StringComparer.Ordinal).ToList();

        var email = Values(attributes.EmailAttribute).FirstOrDefault();
        if (email is null && nameId.Format == NameIdentifierFormats.Email)
        {
            email = nameId.Value.Trim();
        }

        var ends = new[] { confirmation.SubjectConfirmationData.NotOnOrAfter, assertion.Conditions?.NotOnOrAfter }
            .Where(d => d is not null).Select(d => new DateTimeOffset(DateTime.SpecifyKind(d!.Value, DateTimeKind.Utc)) + ClockSkew);
        var identity = new ProviderIdentity(
            idp.EntityId,
            nameId.Value,
            email,
            attributes.TrustEmail,
            Values(attributes.RoleAttribute),
            SingleSignOnAccounts.SamlLoginProvider(idp.EntityId));
        return new SamlSignIn(identity, assertion.Id.Value, ends.Max(), Values(attributes.NameAttribute).FirstOrDefault());
    }

    private const string StatusSuccess = "urn:oasis:names:tc:SAML:2.0:status:Success";

    /// <summary>The top-level status code of the posted response, read without any check; null when it cannot be read.</summary>
    private static string? StatusOf(NameValueCollection form)
    {
        try
        {
            var xml = Encoding.UTF8.GetString(Convert.FromBase64String(form["SAMLResponse"] ?? string.Empty));
            using var reader = System.Xml.XmlReader.Create(new StringReader(xml), new System.Xml.XmlReaderSettings
            {
                DtdProcessing = System.Xml.DtdProcessing.Prohibit,
                XmlResolver = null,
            });
            var document = new System.Xml.XmlDocument { XmlResolver = null };
            document.Load(reader);
            const string protocol = "urn:oasis:names:tc:SAML:2.0:protocol";
            return document.DocumentElement?["Status", protocol]?["StatusCode", protocol]?.GetAttribute("Value");
        }
        catch (Exception exception) when (exception is FormatException or System.Xml.XmlException)
        {
            return null;
        }
    }

    /// <summary>The key a used assertion is remembered under.</summary>
    public static string AssertionKey(string entityId, string assertionId) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(entityId + " " + assertionId)));

    /// <summary>Eqlio's own metadata, for the identity provider: entity ID and assertion consumer service.</summary>
    public static string ServiceProviderMetadata(string spEntityId, string acsUrl)
    {
        var config = new Saml2Configuration { Issuer = spEntityId };
        var descriptor = new EntityDescriptor(config, signMetadata: false)
        {
            SPSsoDescriptor = new SPSsoDescriptor
            {
                AuthnRequestsSigned = false,
                WantAssertionsSigned = true,
                NameIDFormats = [NameIdentifierFormats.Persistent, NameIdentifierFormats.Email, NameIdentifierFormats.Unspecified],
                AssertionConsumerServices =
                [
                    new AssertionConsumerService { Binding = ProtocolBindings.HttpPost, Location = new Uri(acsUrl), Index = 0, IsDefault = true },
                ],
            },
        };
        return new Saml2Metadata(descriptor).CreateMetadata().ToXml();
    }

    private static Saml2Configuration Configuration(SamlIdentityProvider idp, string spEntityId)
    {
        var config = new Saml2Configuration
        {
            Issuer = spEntityId,
            SingleSignOnDestination = idp.SingleSignOnUrl,
            AllowedIssuer = idp.EntityId,
            AudienceRestricted = true,
            AllowedAudienceUris = [spEntityId],
            // The certificates come from the provider's metadata, which the owner chose; that is the trust, not a chain.
            CertificateValidationMode = System.ServiceModel.Security.X509CertificateValidationMode.None,
            RevocationMode = X509RevocationMode.NoCheck,
            DetectReplayedTokens = false,
            SignatureAlgorithm = Microsoft.IdentityModel.Tokens.SecurityAlgorithms.RsaSha256Signature,
        };
        config.SignatureValidationAlgorithms.AddRange(SignatureAlgorithms);
        config.SignatureValidationCertificates.AddRange(idp.SigningCertificates);
        return config;
    }
}

/// <summary>The identity provider answered with a status other than success, for example because the user cancelled.</summary>
public sealed class SamlStatusException(string status) : Exception($"The identity provider answered {status}.")
{
    public string Status { get; } = status;
}
