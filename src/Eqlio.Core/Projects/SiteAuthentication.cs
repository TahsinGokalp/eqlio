using System.Text.Json;

namespace Eqlio.Core.Projects;

/// <summary>
/// The sign-in details a project's scans send to its site: HTTP basic authentication, request headers and cookies.
/// Stored with the project as JSON. The details themselves are only in <see cref="Cipher"/>, encrypted with
/// <see cref="SiteCredentialProtector"/>; the rest is what the interface may show about them.
/// </summary>
public class SiteAuthentication
{
    /// <summary>The <see cref="SiteCredentials"/> as JSON, encrypted.</summary>
    public required string Cipher { get; set; }

    /// <summary>
    /// The only origin (<c>https://example.com</c>, with a port when it is not the default) the details are sent to:
    /// the project's home address when they were saved.
    /// </summary>
    public required string Origin { get; set; }

    /// <summary>Whether a basic authentication user name and password are set.</summary>
    public bool HasBasic { get; set; }

    /// <summary>The names of the headers sent, without their values.</summary>
    public List<string> HeaderNames { get; set; } = [];

    /// <summary>The names of the cookies sent, without their values.</summary>
    public List<string> CookieNames { get; set; } = [];

    /// <summary>
    /// A path pattern of the site's sign-in page (as the include and exclude patterns): a page that ends there has
    /// lost the session. Optional.
    /// </summary>
    public string? SignInPattern { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>A header or a cookie: a name and its value.</summary>
public sealed record NamedValue(string Name, string Value);

/// <summary>The sign-in details in plain text; only kept encrypted (<see cref="SiteAuthentication.Cipher"/>).</summary>
public sealed class SiteCredentials
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string? BasicUserName { get; set; }

    public string? BasicPassword { get; set; }

    public List<NamedValue> Headers { get; set; } = [];

    public List<NamedValue> Cookies { get; set; } = [];

    public bool HasBasic => BasicUserName is not null;

    public bool IsEmpty => !HasBasic && Headers.Count == 0 && Cookies.Count == 0;

    /// <summary>Every secret value, for checks that none of them is written anywhere it should not be.</summary>
    public IEnumerable<string> SecretValues() =>
        new[] { BasicPassword }
            .Concat(Headers.Select(header => header.Value))
            .Concat(Cookies.Select(cookie => cookie.Value))
            .Where(value => !string.IsNullOrEmpty(value))!;

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static SiteCredentials? FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<SiteCredentials>(json, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>Limits of the sign-in details, and the exclude patterns suggested with them.</summary>
public static class SiteAuthenticationRules
{
    public const int MaxHeaders = 20;
    public const int MaxCookies = 20;
    public const int NameMaxLength = 100;
    public const int ValueMaxLength = 4000;
    public const int UserNameMaxLength = 200;
    public const int PasswordMaxLength = 500;

    /// <summary>
    /// Headers that cannot be set: the browser sets them itself or refuses to (the forbidden request headers of the
    /// Fetch standard), cookies have their own list, and the rest would change how the request is sent.
    /// </summary>
    public static readonly IReadOnlySet<string> ForbiddenHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Accept-Charset", "Accept-Encoding", "Access-Control-Request-Headers", "Access-Control-Request-Method",
        "Connection", "Content-Length", "Content-Type", "Cookie", "Cookie2", "Date", "DNT", "Expect", "Host",
        "Keep-Alive", "Origin", "Referer", "Set-Cookie", "TE", "Trailer", "Transfer-Encoding", "Upgrade", "Via",
        "User-Agent",
    };

    /// <summary>Header names starting with these are refused as well.</summary>
    public static readonly IReadOnlyList<string> ForbiddenHeaderPrefixes = ["Proxy-", "Sec-"];

    /// <summary>
    /// Exclude patterns suggested while sign-in details are set: visiting a sign-out link would end the session
    /// half-way through the scan.
    /// </summary>
    public static readonly IReadOnlyList<string> SuggestedExcludePatterns =
    [
        "/*logout*", "/*log-out*", "/*signout*", "/*sign-out*", "/*logoff*", "/*cikis*", "/*abmelden*",
    ];

    /// <summary>The suggested exclude patterns the settings do not have yet.</summary>
    public static IReadOnlyList<string> MissingSuggestions(IEnumerable<string> excludePatterns)
    {
        var have = excludePatterns.ToHashSet(StringComparer.Ordinal);
        return [.. SuggestedExcludePatterns.Where(pattern => !have.Contains(pattern))];
    }

    /// <summary>A header or cookie name: an HTTP token (RFC 9110).</summary>
    public static bool IsToken(string name) =>
        name.Length is > 0 and <= NameMaxLength && name.All(c => c < 127 && (char.IsAsciiLetterOrDigit(c) || "!#$%&'*+-.^_`|~".Contains(c)));

    /// <summary>A header value: visible characters, spaces and tabs, without line breaks.</summary>
    public static bool IsHeaderValue(string value) =>
        value.Length is > 0 and <= ValueMaxLength && value.All(c => c == '\t' || (c >= ' ' && c != '\u007f')) &&
        value.Trim().Length == value.Length;

    /// <summary>A cookie value (RFC 6265 cookie-octets): no spaces, quotes, commas, semicolons or backslashes.</summary>
    public static bool IsCookieValue(string value) =>
        value.Length <= ValueMaxLength && value.All(c => c > ' ' && c < '\u007f' && c is not ('"' or ',' or ';' or '\\'));

    public static bool IsForbiddenHeader(string name) =>
        ForbiddenHeaders.Contains(name) ||
        ForbiddenHeaderPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}
