using System.Security.Cryptography;
using System.Text;

namespace Eqlio.Core.Reports;

/// <summary>
/// A read-only link to one ready report (a scan report or an audit report), or to the listening page of an audio
/// version, for someone without an account. The link shows only that report's HTML file, which never changes once built
/// (or the audio version's page and its audio files); only a SHA-256 hash of its secret is stored, and
/// the secret is shown once, when the link is created. Removed with its report, scan, audit, audio version or project.
/// </summary>
public class ReportShare
{
    /// <summary>The lifetime a link gets when none is chosen.</summary>
    public const int DefaultDays = 30;

    /// <summary>The longest lifetime a link may have.</summary>
    public const int MaxDays = 365;

    public const int EmailMaxLength = 256;

    public const int PasswordMinLength = 8;

    public const int PasswordMaxLength = 200;

    public Guid Id { get; set; }

    /// <summary>The project of the report, for the project's list of links.</summary>
    public Guid ProjectId { get; set; }

    /// <summary>The scan report shared; null for an audit report.</summary>
    public Guid? ScanReportId { get; set; }

    /// <summary>The audit report shared; null for a scan report.</summary>
    public Guid? AuditReportId { get; set; }

    /// <summary>The audio version shared: its listening page; null for a report.</summary>
    public Guid? AudioVersionId { get; set; }

    /// <summary>Lower-case hexadecimal SHA-256 hash of the secret in the link.</summary>
    public required string Hash { get; set; }

    /// <summary>A salted hash of the password asked for before the report is shown; null for a link without one.</summary>
    public string? PasswordHash { get; set; }

    /// <summary>Who created the link; null once that user is deleted.</summary>
    public Guid? CreatedById { get; set; }

    /// <summary>Who created the link, kept when the user is deleted.</summary>
    public string? CreatedByEmail { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>From this moment on the link answers 404.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>When the link was revoked; from then on it answers 404.</summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>When the report was last shown through the link, to the minute.</summary>
    public DateTimeOffset? LastAccessedAt { get; set; }

    /// <summary>How many times the report was shown through the link.</summary>
    public int AccessCount { get; set; }

    /// <summary>Whether the link shows its report at <paramref name="now"/>.</summary>
    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    /// <summary>A new secret: 32 random bytes in URL-safe Base64, 43 characters.</summary>
    public static string NewSecret() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>
    /// Hashes a secret for storage and lookup. The secret is 256 random bits, so a fast hash without salt is enough:
    /// it cannot be guessed, and a lookup by hash needs the same value every time.
    /// </summary>
    public static string HashSecret(string secret) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    /// <summary>Whether <paramref name="secret"/> has the shape of a secret, checked before anything is looked up.</summary>
    public static bool IsWellFormed(string? secret) =>
        secret is { Length: 43 } && secret.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
