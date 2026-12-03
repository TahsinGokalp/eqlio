using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Eqlio.Core;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Hosting;

/// <summary>Encrypting the session and secrets key rings with a certificate from the configuration.</summary>
[Collection(PostgresCollection.Name)]
public sealed class KeyRingCertificateTests(PostgresFixture postgres) : IDisposable
{
    // A key stored without a certificate keeps its master key in a plain <value> element.
    private const string Encrypted = "EncryptedXmlDecryptor";
    private const string Plain = "<value>";

    private readonly string directory = Directory.CreateTempSubdirectory("eqlio-key-ring-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task With_a_certificate_both_key_rings_are_stored_encrypted()
    {
        var certificate = WriteCertificate("current.pfx", "pfx-password");
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?>
        {
            ["DataProtection:CertificatePath"] = certificate,
            ["DataProtection:CertificatePassword"] = "pfx-password",
        });
        var admin = await app.AdminClientAsync();
        var created = await admin.PostAsync("/api/ai/providers", new
        {
            name = "Local",
            kind = "openAiCompatible",
            baseUrl = "http://models.test/v1",
            apiKey = "sk-key-ring-test-0123456789",
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        // The session still works, so the encrypted session keys can be read back.
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/projects")).StatusCode);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var sessionKeys = await db.DataProtectionKeys.Select(key => key.Xml).ToListAsync();
        Assert.NotEmpty(sessionKeys);
        Assert.All(sessionKeys, xml =>
        {
            Assert.Contains(Encrypted, xml);
            Assert.DoesNotContain(Plain, xml);
        });

        var secretKeys = Directory.GetFiles(Path.Combine(app.StoragePath, "keys"), "*.xml").Select(File.ReadAllText).ToList();
        Assert.NotEmpty(secretKeys);
        Assert.All(secretKeys, xml =>
        {
            Assert.Contains(Encrypted, xml);
            Assert.DoesNotContain(Plain, xml);
        });

        var provider = Assert.Single(await db.AiProviders.ToListAsync());
        Assert.Equal("sk-key-ring-test-0123456789", scope.ServiceProvider.GetRequiredService<SecretProtector>().TryUnprotect(provider.ApiKeyCipher!));
    }

    [Fact]
    public async Task Without_a_certificate_the_keys_are_stored_as_before()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/projects")).StatusCode);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        Assert.All(await db.DataProtectionKeys.Select(key => key.Xml).ToListAsync(), xml => Assert.Contains(Plain, xml));
    }

    [Fact]
    public void Secrets_need_the_certificate_to_be_read_again()
    {
        var keys = Path.Combine(directory, "keys");
        var certificates = Load(WriteCertificate("current.pfx", "secret"), "secret");
        var cipher = new SecretProtector(keys, certificates).Protect("sk-1");

        Assert.Equal("sk-1", new SecretProtector(keys, Load(Path.Combine(directory, "current.pfx"), "secret")).TryUnprotect(cipher));
        Assert.Null(new SecretProtector(keys).TryUnprotect(cipher));
    }

    [Fact]
    public void After_a_new_certificate_the_previous_one_still_reads_older_keys()
    {
        var keys = Path.Combine(directory, "keys");
        var old = WriteCertificate("old.pfx", "old-password");
        var cipher = new SecretProtector(keys, Load(old, "old-password")).Protect("sk-2");

        var replaced = WriteCertificate("new.pfx", null);
        Assert.Null(new SecretProtector(keys, Load(replaced, null)).TryUnprotect(cipher));

        var withPrevious = KeyRingCertificates.FromConfiguration(Configuration(new()
        {
            ["DataProtection:CertificatePath"] = "new.pfx",
            ["DataProtection:PreviousCertificates:0:Path"] = "old.pfx",
            ["DataProtection:PreviousCertificates:0:Password"] = "old-password",
        }), directory);
        Assert.Equal("sk-2", new SecretProtector(keys, withPrevious).TryUnprotect(cipher));
    }

    [Fact]
    public void Without_the_setting_no_certificate_is_used()
    {
        Assert.Null(KeyRingCertificates.FromConfiguration(Configuration(new()), directory));
    }

    [Theory]
    [InlineData("missing.pfx", "secret")]
    [InlineData("current.pfx", "wrong")]
    public void A_certificate_that_cannot_be_read_stops_the_start(string file, string password)
    {
        WriteCertificate("current.pfx", "secret");

        var error = Assert.Throws<InvalidOperationException>(() => Load(Path.Combine(directory, file), password));

        Assert.Contains("DataProtection:CertificatePath", error.Message);
    }

    [Fact]
    public void A_certificate_without_its_private_key_is_refused()
    {
        using var rsa = RSA.Create(2048);
        using var certificate = new CertificateRequest("CN=Eqlio key ring", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        using var publicOnly = X509CertificateLoader.LoadCertificate(certificate.Export(X509ContentType.Cert));
        var path = Path.Combine(directory, "public.pfx");
        File.WriteAllBytes(path, publicOnly.ExportPkcs12(Pkcs12ExportPbeParameters.Pbes2Aes256Sha256, null));

        var error = Assert.Throws<InvalidOperationException>(() => Load(path, null));

        Assert.Contains("private key", error.Message);
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private KeyRingCertificates Load(string path, string? password) =>
        KeyRingCertificates.FromConfiguration(Configuration(new()
        {
            ["DataProtection:CertificatePath"] = path,
            ["DataProtection:CertificatePassword"] = password,
        }), directory)!;

    private string WriteCertificate(string name, string? password)
    {
        using var rsa = RSA.Create(2048);
        using var certificate = new CertificateRequest("CN=Eqlio key ring", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        var path = Path.Combine(directory, name);
        File.WriteAllBytes(path, certificate.ExportPkcs12(Pkcs12ExportPbeParameters.Pbes2Aes256Sha256, password));
        return path;
    }
}
