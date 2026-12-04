using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;

namespace Eqlio.Core.Projects;

/// <summary>
/// Encrypts the sign-in details of scanned sites with a key ring of their own (<c>Secrets:SiteKeysPath</c>), apart
/// from the database and from the key ring of the installation's other secrets. The worker, which opens untrusted
/// pages, needs these details to send them and so reads this key ring; it never gets the other one, which holds AI
/// provider keys, the mail password and webhook secrets. With a <see cref="KeyRingCertificates">certificate</see>
/// configured, this key ring is encrypted too.
/// </summary>
public sealed class SiteCredentialProtector
{
    private const string Purpose = "Eqlio.SiteCredentials.v1";

    private readonly IDataProtector protector;

    public SiteCredentialProtector(string keysPath, KeyRingCertificates? certificates = null)
    {
        Directory.CreateDirectory(keysPath);
        var provider = DataProtectionProvider.Create(
            new DirectoryInfo(keysPath),
            builder =>
            {
                builder.SetApplicationName("Eqlio.SiteCredentials");
                certificates?.ApplyTo(builder);
            });
        protector = provider.CreateProtector(Purpose);
    }

    public static SiteCredentialProtector FromConfiguration(
        IConfiguration configuration, string contentRoot, KeyRingCertificates? certificates = null)
    {
        var path = configuration["Secrets:SiteKeysPath"];
        return new SiteCredentialProtector(Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? "site-keys" : path, contentRoot), certificates);
    }

    public string Protect(SiteCredentials credentials) => protector.Protect(credentials.ToJson());

    /// <summary>The details, or null when they cannot be read (for example after the key ring was lost).</summary>
    public SiteCredentials? TryUnprotect(string cipher)
    {
        try
        {
            return SiteCredentials.FromJson(protector.Unprotect(cipher));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
