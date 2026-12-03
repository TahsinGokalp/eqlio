using System.Security.Cryptography;
using System.Text;

namespace Eqlio.Core.Accounts;

/// <summary>
/// A personal API token. Only a SHA-256 hash of the secret is stored; the secret itself is shown once, when the token is created.
/// </summary>
public class ApiToken
{
    public const int NameMaxLength = 100;

    /// <summary>Every token starts with this, so it is easy to recognise in code and in secret scanners.</summary>
    public const string SecretPrefix = "eqlio_";

    /// <summary>Characters of the secret kept in clear (prefix included) so users can tell their tokens apart.</summary>
    public const int HintLength = 10;

    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public EqlioUser? User { get; set; }

    public required string Name { get; set; }

    /// <summary>Lower-case hexadecimal SHA-256 hash of the secret.</summary>
    public required string Hash { get; set; }

    /// <summary>The first <see cref="HintLength"/> characters of the secret.</summary>
    public required string Hint { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastUsedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>When the token stops working; null for a token that does not expire.</summary>
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>What requests signed with the token may do.</summary>
    public ApiTokenScope Scope { get; set; } = ApiTokenScope.ReadWrite;

    /// <summary>Whether the token has expired at <paramref name="now"/>.</summary>
    public bool IsExpired(DateTimeOffset now) => ExpiresAt is { } expiresAt && expiresAt <= now;

    /// <summary>Creates a new random secret: the prefix and 32 random bytes in URL-safe Base64.</summary>
    public static string NewSecret() =>
        SecretPrefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>
    /// Hashes a secret for storage and lookup. The secret is 256 random bits, so a fast hash without salt is enough:
    /// it cannot be guessed, and a lookup by hash needs the same value every time.
    /// </summary>
    public static string HashSecret(string secret) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}

/// <summary>What requests signed with an API token may do.</summary>
public enum ApiTokenScope
{
    /// <summary>Everything the user may do, except managing tokens and the password.</summary>
    ReadWrite,

    /// <summary>Read only: GET and HEAD requests.</summary>
    Read,
}
