using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;

namespace Eqlio.Core;

/// <summary>
/// The optional certificate that encrypts both key rings at rest: the session key ring in the database and the
/// secrets key ring in its directory. Without one, the keys are stored unencrypted, as before.
/// </summary>
/// <remarks>
/// Settings: <c>DataProtection:CertificatePath</c> (a PKCS #12 file with the private key) and
/// <c>DataProtection:CertificatePassword</c>. After the certificate is replaced, the previous one goes into
/// <c>DataProtection:PreviousCertificates:0:Path</c> and <c>…:Password</c>, so the keys it encrypted can still be read.
/// </remarks>
public sealed class KeyRingCertificates
{
    public const string Section = "DataProtection";

    private KeyRingCertificates(X509Certificate2 current, IReadOnlyList<X509Certificate2> previous)
    {
        Current = current;
        Previous = previous;
    }

    /// <summary>The certificate new keys are encrypted with.</summary>
    public X509Certificate2 Current { get; }

    /// <summary>Earlier certificates, only used to read keys they encrypted.</summary>
    public IReadOnlyList<X509Certificate2> Previous { get; }

    /// <summary>The configured certificates, or null when none is configured.</summary>
    /// <exception cref="InvalidOperationException">A configured certificate cannot be loaded.</exception>
    public static KeyRingCertificates? FromConfiguration(IConfiguration configuration, string contentRoot)
    {
        var section = configuration.GetSection(Section);
        var path = section["CertificatePath"];
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var current = Load(path, section["CertificatePassword"], contentRoot, $"{Section}:CertificatePath");
        var previous = section.GetSection("PreviousCertificates").GetChildren()
            .Where(child => !string.IsNullOrWhiteSpace(child["Path"]))
            .Select(child => Load(child["Path"]!, child["Password"], contentRoot, $"{Section}:PreviousCertificates:{child.Key}:Path"))
            .ToList();
        return new KeyRingCertificates(current, previous);
    }

    /// <summary>Encrypts the keys <paramref name="builder"/> stores with the current certificate.</summary>
    public void ApplyTo(IDataProtectionBuilder builder)
    {
        builder.ProtectKeysWithCertificate(Current);
        if (Previous.Count > 0)
        {
            builder.UnprotectKeysWithAnyCertificate([.. Previous]);
        }
    }

    private static X509Certificate2 Load(string path, string? password, string contentRoot, string setting)
    {
        var fullPath = Path.GetFullPath(path, contentRoot);
        X509Certificate2 certificate;
        try
        {
            certificate = X509CertificateLoader.LoadPkcs12FromFile(
                fullPath, string.IsNullOrEmpty(password) ? null : password, X509KeyStorageFlags.EphemeralKeySet);
        }
        catch (Exception exception) when (exception is CryptographicException or IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException(
                $"The key ring certificate in {setting} ('{fullPath}') cannot be read: {exception.Message} " +
                "It must be a PKCS #12 (.pfx) file with the private key, readable by the user Eqlio runs as, and the password must match.",
                exception);
        }

        using var key = certificate.HasPrivateKey ? certificate.GetRSAPrivateKey() : null;
        if (key is null)
        {
            certificate.Dispose();
            throw new InvalidOperationException(
                $"The key ring certificate in {setting} ('{fullPath}') must contain an RSA private key.");
        }

        return certificate;
    }
}
