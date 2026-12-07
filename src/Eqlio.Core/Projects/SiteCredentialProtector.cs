using System.Security.Cryptography;
using Eqlio.Core.Flows;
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

    private const string FlowPurpose = "Eqlio.FlowSecrets.v1";

    private readonly IDataProtector protector;
    private readonly IDataProtector flowProtector;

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
        flowProtector = provider.CreateProtector(FlowPurpose);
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

    /// <summary>
    /// Makes the key ring's first key now, if it has none yet, so that several processes sharing the directory start
    /// with the same key instead of each making its own.
    /// </summary>
    public void EnsureKey() => protector.Protect("key ring check");

    /// <summary>Encrypts the secret values of a user flow (such as the password its sign-in form needs).</summary>
    public string Protect(FlowSecrets secrets) => flowProtector.Protect(secrets.ToJson());

    /// <summary>A flow's secret values, or null when they cannot be read (for example after the key ring was lost).</summary>
    public FlowSecrets? TryUnprotectFlow(string cipher)
    {
        try
        {
            return FlowSecrets.FromJson(flowProtector.Unprotect(cipher));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
