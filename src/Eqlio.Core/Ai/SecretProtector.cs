using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;

namespace Eqlio.Core.Ai;

/// <summary>
/// Encrypts secrets stored in the database: AI provider keys, the mail server password, webhook secrets, chat channel addresses, issue tracker tokens, the single sign-on client secret and the LDAP service account's password.
/// (The sign-in details of scanned sites have a key ring of their own, see <see cref="Projects.SiteCredentialProtector"/>.) Its key ring is kept in a directory
/// (<c>Secrets:KeysPath</c>), apart from the database, so a copy of the database alone does not reveal them.
/// With a <see cref="KeyRingCertificates">certificate</see> configured, the key ring itself is encrypted too.
/// </summary>
public sealed class SecretProtector
{
    private const string Purpose = "Eqlio.Secrets.AiApiKey.v1";

    /// <summary>The password of the mail server alerts are sent through.</summary>
    public const string MailPassword = "Eqlio.Secrets.MailPassword.v1";

    /// <summary>The client secret of the single sign-on provider.</summary>
    public const string SingleSignOnClientSecret = "Eqlio.Secrets.SingleSignOnClientSecret.v1";

    /// <summary>The password of the service account that looks users up in the LDAP directory.</summary>
    public const string LdapBindPassword = "Eqlio.Secrets.LdapBindPassword.v1";

    /// <summary>The secrets webhook events are signed with.</summary>
    public const string WebhookSecret = "Eqlio.Secrets.WebhookSecret.v1";

    /// <summary>The addresses of chat channels (Slack, Teams, Discord), which act as their secret.</summary>
    public const string ChatWebhookUrl = "Eqlio.Secrets.ChatWebhookUrl.v1";

    /// <summary>The access tokens of issue trackers (GitHub, GitLab, Jira, Azure DevOps).</summary>
    public const string IssueTrackerToken = "Eqlio.Secrets.IssueTrackerToken.v1";

    private readonly IDataProtectionProvider provider;
    private readonly IDataProtector protector;

    public SecretProtector(string keysPath, KeyRingCertificates? certificates = null)
    {
        Directory.CreateDirectory(keysPath);
        provider = DataProtectionProvider.Create(
            new DirectoryInfo(keysPath),
            builder =>
            {
                builder.SetApplicationName("Eqlio.Secrets");
                certificates?.ApplyTo(builder);
            });
        protector = provider.CreateProtector(Purpose);
    }

    public static SecretProtector FromConfiguration(
        IConfiguration configuration, string contentRoot, KeyRingCertificates? certificates = null)
    {
        var path = configuration["Secrets:KeysPath"];
        return new SecretProtector(Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? "keys" : path, contentRoot), certificates);
    }

    /// <summary>Encrypts an AI provider key.</summary>
    public string Protect(string secret) => protector.Protect(secret);

    /// <summary>Encrypts another kind of secret; a cipher made for one purpose cannot be read as another.</summary>
    public string Protect(string secret, string purpose) => provider.CreateProtector(purpose).Protect(secret);

    /// <summary>The AI provider key, or null when it cannot be read (for example after the key ring was lost).</summary>
    public string? TryUnprotect(string cipher) => TryUnprotect(protector, cipher);

    /// <summary>The secret encrypted for <paramref name="purpose"/>, or null when it cannot be read.</summary>
    public string? TryUnprotect(string cipher, string purpose) => TryUnprotect(provider.CreateProtector(purpose), cipher);

    private static string? TryUnprotect(IDataProtector protector, string cipher)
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
