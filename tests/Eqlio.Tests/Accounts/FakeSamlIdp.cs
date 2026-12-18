using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Web;
using System.Xml;

namespace Eqlio.Tests.Accounts;

/// <summary>
/// A SAML identity provider in the test: its metadata, and responses it signs with its own key (or does not sign, or
/// that an attacker changed), so every check of the service provider can be tried.
/// </summary>
public sealed class FakeSamlIdp : IDisposable
{
    public const string EntityId = "https://idp.example.test/saml";
    public const string SsoUrl = "https://idp.example.test/saml/sso";
    public const string SpEntityId = "http://localhost/api/auth/saml/metadata";
    public const string AcsUrl = "http://localhost/api/auth/saml/acs";

    private const string Protocol = "urn:oasis:names:tc:SAML:2.0:protocol";
    private const string Assertion = "urn:oasis:names:tc:SAML:2.0:assertion";

    public FakeSamlIdp(string subject = "CN=Test identity provider")
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var created = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(2));
        Certificate = X509CertificateLoader.LoadPkcs12(created.Export(X509ContentType.Pkcs12), null, X509KeyStorageFlags.Exportable);
        created.Dispose();
    }

    public X509Certificate2 Certificate { get; }

    /// <param name="certificates">The signing certificates to publish; this provider's own when none are given.</param>
    public string Metadata(string entityId = EntityId, params X509Certificate2[] certificates)
    {
        var keys = string.Concat((certificates.Length == 0 ? [Certificate] : certificates).Select(c => $"""
            <md:KeyDescriptor use="signing"><ds:KeyInfo><ds:X509Data><ds:X509Certificate>{Convert.ToBase64String(c.RawData)}</ds:X509Certificate></ds:X509Data></ds:KeyInfo></md:KeyDescriptor>
            """));
        return $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <md:EntityDescriptor xmlns:md="urn:oasis:names:tc:SAML:2.0:metadata" xmlns:ds="http://www.w3.org/2000/09/xmldsig#" entityID="{entityId}">
              <md:IDPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol">
                {keys}
                <md:NameIDFormat>urn:oasis:names:tc:SAML:2.0:nameid-format:persistent</md:NameIDFormat>
                <md:SingleSignOnService Binding="urn:oasis:names:tc:SAML:2.0:bindings:HTTP-Redirect" Location="{SsoUrl}"/>
              </md:IDPSSODescriptor>
            </md:EntityDescriptor>
            """;
    }

    /// <summary>The ID of the authentication request in a redirect to <see cref="SsoUrl"/>.</summary>
    public static string RequestId(Uri redirect)
    {
        var encoded = HttpUtility.ParseQueryString(redirect.Query)["SAMLRequest"]!;
        using var inflate = new DeflateStream(new MemoryStream(Convert.FromBase64String(encoded)), CompressionMode.Decompress);
        using var reader = new StreamReader(inflate, Encoding.UTF8);
        var document = new XmlDocument();
        document.LoadXml(reader.ReadToEnd());
        Assert.Equal(AcsUrl, document.DocumentElement!.GetAttribute("AssertionConsumerServiceURL"));
        return document.DocumentElement.GetAttribute("ID");
    }

    public enum Signing
    {
        Response,
        Assertion,
        Both,
        None,
    }

    /// <summary>What a response says; every field starts out right for the request it answers.</summary>
    public sealed record ResponseOptions
    {
        public required string InResponseTo { get; init; }
        public string Subject { get; init; } = "user-1";
        public string NameIdFormat { get; init; } = "urn:oasis:names:tc:SAML:2.0:nameid-format:persistent";
        public string? Email { get; init; } = "user@example.org";
        public string[] Groups { get; init; } = [];
        public string Issuer { get; init; } = EntityId;
        public string Audience { get; init; } = SpEntityId;
        public string Recipient { get; init; } = AcsUrl;
        public string Destination { get; init; } = AcsUrl;
        public string? ConfirmationInResponseTo { get; init; }
        public TimeSpan Expires { get; init; } = TimeSpan.FromMinutes(5);
        public string AssertionId { get; init; } = "_a" + Guid.NewGuid().ToString("N");
        public Signing Signing { get; init; } = Signing.Response;
        public string Status { get; init; } = "urn:oasis:names:tc:SAML:2.0:status:Success";

        /// <summary>The key that signs; the provider's own when null.</summary>
        public X509Certificate2? SignWith { get; init; }
    }

    public string Response(ResponseOptions options) => Encode(ResponseDocument(options));

    public static string Encode(XmlDocument document) => Convert.ToBase64String(Encoding.UTF8.GetBytes(document.OuterXml));

    public XmlDocument ResponseDocument(ResponseOptions o)
    {
        var now = DateTime.UtcNow;
        string Time(DateTime t) => t.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        var attributes = new StringBuilder();
        if (o.Email is not null)
        {
            attributes.Append($"""<saml:Attribute Name="email"><saml:AttributeValue>{o.Email}</saml:AttributeValue></saml:Attribute>""");
        }

        if (o.Groups.Length > 0)
        {
            attributes.Append("""<saml:Attribute Name="groups">""");
            foreach (var group in o.Groups)
            {
                attributes.Append($"<saml:AttributeValue>{group}</saml:AttributeValue>");
            }

            attributes.Append("</saml:Attribute>");
        }

        var assertion = o.Status.EndsWith(":Success", StringComparison.Ordinal) ? $"""
            <saml:Assertion ID="{o.AssertionId}" Version="2.0" IssueInstant="{Time(now)}">
            <saml:Issuer>{o.Issuer}</saml:Issuer>
            <saml:Subject>
            <saml:NameID Format="{o.NameIdFormat}">{o.Subject}</saml:NameID>
            <saml:SubjectConfirmation Method="urn:oasis:names:tc:SAML:2.0:cm:bearer">
            <saml:SubjectConfirmationData InResponseTo="{o.ConfirmationInResponseTo ?? o.InResponseTo}" NotOnOrAfter="{Time(now + o.Expires)}" Recipient="{o.Recipient}"/>
            </saml:SubjectConfirmation>
            </saml:Subject>
            <saml:Conditions NotBefore="{Time(now.AddMinutes(-1) + (o.Expires < TimeSpan.Zero ? o.Expires : TimeSpan.Zero))}" NotOnOrAfter="{Time(now + o.Expires)}">
            <saml:AudienceRestriction><saml:Audience>{o.Audience}</saml:Audience></saml:AudienceRestriction>
            </saml:Conditions>
            <saml:AuthnStatement AuthnInstant="{Time(now)}" SessionIndex="session-1">
            <saml:AuthnContext><saml:AuthnContextClassRef>urn:oasis:names:tc:SAML:2.0:ac:classes:PasswordProtectedTransport</saml:AuthnContextClassRef></saml:AuthnContext>
            </saml:AuthnStatement>
            <saml:AttributeStatement>{attributes}</saml:AttributeStatement>
            </saml:Assertion>
            """ : string.Empty;

        var xml = $"""
            <samlp:Response xmlns:samlp="{Protocol}" xmlns:saml="{Assertion}" ID="_r{Guid.NewGuid():N}" Version="2.0" IssueInstant="{Time(now)}" Destination="{o.Destination}" InResponseTo="{o.InResponseTo}">
            <saml:Issuer>{o.Issuer}</saml:Issuer>
            <samlp:Status><samlp:StatusCode Value="{o.Status}"/></samlp:Status>
            {assertion}
            </samlp:Response>
            """;
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(xml);
        var key = o.SignWith ?? Certificate;
        if (o.Signing is Signing.Assertion or Signing.Both && assertion.Length > 0)
        {
            Sign(document, (XmlElement)document.GetElementsByTagName("Assertion", Assertion)[0]!, key);
        }

        if (o.Signing is Signing.Response or Signing.Both)
        {
            Sign(document, document.DocumentElement!, key);
        }

        return document;
    }

    /// <summary>Signs <paramref name="element"/> with an enveloped signature placed right after its issuer.</summary>
    public static void Sign(XmlDocument document, XmlElement element, X509Certificate2 certificate)
    {
        var signed = new SignedXml(document) { SigningKey = certificate.GetRSAPrivateKey() };
        signed.SignedInfo!.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;
        signed.SignedInfo.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
        var reference = new Reference("#" + element.GetAttribute("ID")) { DigestMethod = SignedXml.XmlDsigSHA256Url };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        reference.AddTransform(new XmlDsigExcC14NTransform());
        signed.AddReference(reference);
        var keyInfo = new KeyInfo();
        keyInfo.AddClause(new KeyInfoX509Data(certificate));
        signed.KeyInfo = keyInfo;
        signed.ComputeSignature();
        var issuer = element.GetElementsByTagName("Issuer", Assertion).Cast<XmlElement>().First(e => e.ParentNode == element);
        element.InsertAfter(document.ImportNode(signed.GetXml(), true), issuer);
    }

    public void Dispose() => Certificate.Dispose();
}
