using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;

namespace Eqlio.Core.Ai;

/// <summary>
/// Encrypts secrets stored in the database, such as AI provider keys. Its key ring is kept in a directory
/// (<c>Secrets:KeysPath</c>), apart from the database, so a copy of the database alone does not reveal them.
/// </summary>
public sealed class SecretProtector
{
    private const string Purpose = "Eqlio.Secrets.AiApiKey.v1";

    private readonly IDataProtector protector;

    public SecretProtector(string keysPath)
    {
        Directory.CreateDirectory(keysPath);
        var provider = DataProtectionProvider.Create(
            new DirectoryInfo(keysPath),
            builder => builder.SetApplicationName("Eqlio.Secrets"));
        protector = provider.CreateProtector(Purpose);
    }

    public static SecretProtector FromConfiguration(IConfiguration configuration, string contentRoot)
    {
        var path = configuration["Secrets:KeysPath"];
        return new SecretProtector(Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? "keys" : path, contentRoot));
    }

    public string Protect(string secret) => protector.Protect(secret);

    /// <summary>The secret, or null when it cannot be read (for example after the key ring was lost).</summary>
    public string? TryUnprotect(string cipher)
    {
        try
        {
            return protector.Unprotect(cipher);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
