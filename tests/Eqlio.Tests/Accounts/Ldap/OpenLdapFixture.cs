using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Novell.Directory.Ldap;

namespace Eqlio.Tests.Accounts.Ldap;

/// <summary>
/// An OpenLDAP server with the entries in <c>seed.ldif</c>: a service account, users and two groups. It speaks LDAPS
/// on 636 and StartTLS on 389 with a certificate for <c>localhost</c> from a CA the test makes, and keeps <c>memberOf</c> on
/// the users of <c>groupOfUniqueNames</c> groups. Anonymous reads are not allowed.
/// </summary>
public sealed class OpenLdapFixture : IAsyncLifetime
{
    public const string BaseDn = "dc=example,dc=org";
    public const string ServiceDn = "cn=eqlio,ou=services,dc=example,dc=org";
    public const string ServicePassword = "service-secret-7f3a";
    private const string AdminDn = "cn=admin,dc=example,dc=org";
    private const string AdminPassword = "admin-secret-9c1d";
    private const string CertificateDirectory = "/container/service/slapd/assets/certs";

    private readonly IContainer container;

    public OpenLdapFixture()
    {
        // The image's own CA has expired, so the test makes a CA and a server certificate for localhost of its own.
        var (ca, certificate, key) = Certificates();
        CaCertificate = ca;
        container = new ContainerBuilder("osixia/openldap:1.5.0")
            .WithHostname("localhost")
            .WithEnvironment("LDAP_DOMAIN", "example.org")
            .WithEnvironment("LDAP_ADMIN_PASSWORD", AdminPassword)
            .WithEnvironment("LDAP_TLS_VERIFY_CLIENT", "never")
            .WithEnvironment("LDAP_TLS_CRT_FILENAME", "server.crt")
            .WithEnvironment("LDAP_TLS_KEY_FILENAME", "server.key")
            .WithEnvironment("LDAP_TLS_CA_CRT_FILENAME", "test-ca.crt")
            .WithResourceMapping(Encoding.ASCII.GetBytes(certificate), $"{CertificateDirectory}/server.crt")
            .WithResourceMapping(Encoding.ASCII.GetBytes(key), $"{CertificateDirectory}/server.key")
            .WithResourceMapping(Encoding.ASCII.GetBytes(ca), $"{CertificateDirectory}/test-ca.crt")
            .WithResourceMapping(
                new FileInfo(Path.Combine(AppContext.BaseDirectory, "Accounts", "Ldap", "seed.ldif")),
                "/container/service/slapd/assets/config/bootstrap/ldif/custom/")
            .WithResourceMapping(new FileInfo(Path.Combine(AppContext.BaseDirectory, "Accounts", "Ldap", "acl.ldif")), "/tmp/")
            .WithPortBinding(389, true)
            .WithPortBinding(636, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted(
                "sh", "-c",
                $"LDAPTLS_CACERT={CertificateDirectory}/test-ca.crt ldapsearch -x -H ldaps://localhost -D '{AdminDn}' -w '{AdminPassword}' -b 'cn=web-team,ou=groups,{BaseDn}' cn"))
            .Build();
    }

    private static (string Ca, string Certificate, string Key) Certificates()
    {
        using var caKey = RSA.Create(2048);
        var caRequest = new CertificateRequest("CN=Eqlio LDAP test CA", caKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        caRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        caRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        using var ca = caRequest.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));

        using var serverKey = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", serverKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        using var server = request.Create(ca, DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddDays(30), RandomNumberGenerator.GetBytes(16));
        return (ca.ExportCertificatePem(), server.ExportCertificatePem(), serverKey.ExportPkcs8PrivateKeyPem());
    }

    /// <summary>The certificate is issued for localhost, so Eqlio must reach the server by that name.</summary>
    public string Host => container.Hostname is "127.0.0.1" or "::1" ? "localhost" : container.Hostname;

    public int LdapsPort => container.GetMappedPublicPort(636);

    public int LdapPort => container.GetMappedPublicPort(389);

    /// <summary>The CA that issued the server's certificate, in PEM.</summary>
    public string CaCertificate { get; }

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        // The image lets only the administrator read entries; the service account gets read access too (not to passwords).
        var acl = await container.ExecAsync(["ldapmodify", "-Q", "-Y", "EXTERNAL", "-H", "ldapi:///", "-f", "/tmp/acl.ldif"]);
        if (acl.ExitCode != 0)
        {
            throw new InvalidOperationException("The OpenLDAP access rule could not be added: " + acl.Stderr);
        }
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    /// <summary>Changes entries as the directory's administrator, for example to take a user out of a group.</summary>
    public async Task ModifyAsync(string dn, params LdapModification[] modifications)
    {
        using var connection = new LdapConnection();
        await connection.ConnectAsync(Host, LdapPort);
        await connection.BindAsync(AdminDn, AdminPassword);
        await connection.ModifyAsync(dn, modifications);
    }

    /// <summary>Like <see cref="ModifyAsync"/>, for putting things back: a value already there or already gone is fine.</summary>
    public async Task RestoreAsync(string dn, LdapModification modification)
    {
        try
        {
            await ModifyAsync(dn, modification);
        }
        catch (LdapException exception) when (exception.ResultCode is LdapException.AttributeOrValueExists or LdapException.NoSuchAttribute)
        {
        }
    }
}

[CollectionDefinition(Name)]
public sealed class OpenLdapCollection : ICollectionFixture<OpenLdapFixture>, ICollectionFixture<PostgresFixture>
{
    public const string Name = "OpenLDAP";
}
