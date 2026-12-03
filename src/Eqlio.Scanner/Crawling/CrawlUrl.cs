using System.Diagnostics.CodeAnalysis;
using Eqlio.Core.Scans;

namespace Eqlio.Scanner.Crawling;

/// <summary>Address handling for crawling: normalisation, origins and file types that are not pages.</summary>
public static class CrawlUrl
{
    /// <summary>Query parameters that only track visitors; dropped so the same page is not visited twice.</summary>
    private static readonly HashSet<string> TrackingParameters = new(StringComparer.OrdinalIgnoreCase)
    {
        "gclid", "gclsrc", "dclid", "gbraid", "wbraid", "fbclid", "msclkid", "yclid", "twclid", "ttclid", "li_fat_id",
        "igshid", "mc_cid", "mc_eid", "_ga", "_gl", "_hsenc", "_hsmi", "mkt_tok", "srsltid", "oly_anon_id", "oly_enc_id",
        "vero_id", "rb_clickid", "s_cid",
    };

    /// <summary>Extensions of files that are not HTML pages; such links are not visited.</summary>
    private static readonly HashSet<string> NonPageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".odt", ".rtf", ".xls", ".xlsx", ".ods", ".csv", ".ppt", ".pptx", ".odp", ".txt",
        ".zip", ".rar", ".7z", ".gz", ".tgz", ".tar", ".bz2", ".xz", ".dmg", ".exe", ".msi", ".apk", ".iso", ".bin",
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".avif", ".svg", ".ico", ".bmp", ".tif", ".tiff", ".heic",
        ".mp3", ".wav", ".ogg", ".oga", ".flac", ".aac", ".m4a", ".mp4", ".m4v", ".webm", ".avi", ".mov", ".mkv", ".ogv",
        ".css", ".js", ".mjs", ".json", ".xml", ".rss", ".atom", ".woff", ".woff2", ".ttf", ".otf", ".eot", ".map",
        ".epub", ".ics", ".vcf",
    };

    /// <summary>
    /// Resolves <paramref name="href"/> against <paramref name="baseUri"/> and normalises it: http and https only,
    /// no user name or password, no fragment, no tracking parameters, lower-case host and no default port.
    /// </summary>
    public static bool TryNormalize(string? href, Uri? baseUri, [NotNullWhen(true)] out Uri? normalized)
    {
        normalized = null;
        var text = href?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > ScanUrl.MaxLength)
        {
            return false;
        }

        Uri? uri;
        if (baseUri is null ? !Uri.TryCreate(text, UriKind.Absolute, out uri) : !Uri.TryCreate(baseUri, text, out uri))
        {
            return false;
        }

        if ((uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        var builder = new UriBuilder(uri) { Fragment = string.Empty };
        if (uri.IsDefaultPort)
        {
            builder.Port = -1;
        }

        builder.Query = CleanQuery(uri.Query);
        var result = builder.Uri;
        if (result.AbsoluteUri.Length > ScanUrl.MaxLength)
        {
            return false;
        }

        normalized = result;
        return true;
    }

    /// <summary>Scheme, host and port, for example <c>https://example.com:8443</c>.</summary>
    public static string Origin(Uri uri) => uri.GetLeftPart(UriPartial.Authority).ToLowerInvariant();

    /// <summary>The path with the query string, which patterns and robots.txt rules are matched against.</summary>
    public static string PathAndQuery(Uri uri) => uri.PathAndQuery;

    /// <summary>Whether the address points at a file type that is not a page, judged by its extension.</summary>
    public static bool LooksLikeFile(Uri uri)
    {
        var path = uri.AbsolutePath;
        var slash = path.LastIndexOf('/');
        var dot = path.LastIndexOf('.');
        return dot > slash && NonPageExtensions.Contains(path[dot..]);
    }

    private static string CleanQuery(string query)
    {
        if (query.Length <= 1)
        {
            return string.Empty;
        }

        var kept = query[1..]
            .Split('&')
            .Where(part => part.Length > 0)
            .Where(part =>
            {
                var name = Uri.UnescapeDataString(part.Split('=', 2)[0]);
                return !name.StartsWith("utm_", StringComparison.OrdinalIgnoreCase) && !TrackingParameters.Contains(name);
            });

        return string.Join('&', kept);
    }
}
