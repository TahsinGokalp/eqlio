using System.Diagnostics.CodeAnalysis;

namespace Eqlio.Core.Scans;

public static class ScanUrl
{
    public const int MaxLength = 2048;

    /// <summary>Accepts absolute http and https URLs and returns them in normalised form.</summary>
    public static bool TryNormalize(string? input, [NotNullWhen(true)] out string? url)
    {
        url = null;

        var trimmed = input?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxLength)
        {
            return false;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        url = uri.AbsoluteUri;
        return true;
    }

    /// <summary>
    /// The scheme, host and port of an absolute address (<c>https://example.com</c>), as the scanner compares
    /// addresses: lower case, the port only when it is not the scheme's default.
    /// </summary>
    public static string Origin(string url) => new Uri(url).GetLeftPart(UriPartial.Authority).ToLowerInvariant();
}
