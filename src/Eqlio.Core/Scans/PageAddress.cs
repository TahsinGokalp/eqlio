namespace Eqlio.Core.Scans;

/// <summary>
/// Compares page addresses across scans. Two addresses that differ only in form (scheme, letter case of the host,
/// default port, a trailing slash, the fragment, the order of query parameters or tracking parameters) are taken as
/// the same page.
/// </summary>
public static class PageAddress
{
    /// <summary>Query parameters that only track visitors; they do not change the page.</summary>
    public static readonly IReadOnlySet<string> TrackingParameters = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "gclid", "gclsrc", "dclid", "gbraid", "wbraid", "fbclid", "msclkid", "yclid", "twclid", "ttclid", "li_fat_id",
        "igshid", "mc_cid", "mc_eid", "_ga", "_gl", "_hsenc", "_hsmi", "mkt_tok", "srsltid", "oly_anon_id", "oly_enc_id",
        "vero_id", "rb_clickid", "s_cid",
    };

    /// <summary>Whether a query parameter only tracks visitors: <c>utm_*</c> or one of <see cref="TrackingParameters"/>.</summary>
    public static bool IsTrackingParameter(string name) =>
        name.StartsWith("utm_", StringComparison.OrdinalIgnoreCase) || TrackingParameters.Contains(name);

    /// <summary>
    /// The address in a form that is equal for two addresses of the same page: host in lower case without a final
    /// dot, the port only when it is not the scheme's default, the path without a trailing slash, the query
    /// parameters sorted and without tracking parameters. The scheme and the fragment are left out. Text that is not
    /// an absolute http or https address is returned trimmed.
    /// </summary>
    public static string Key(string url)
    {
        var text = url.Trim();
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrEmpty(uri.Host))
        {
            return text;
        }

        var host = uri.IdnHost.TrimEnd('.').ToLowerInvariant();
        var port = uri.IsDefaultPort ? string.Empty : ":" + uri.Port;
        var path = uri.AbsolutePath.TrimEnd('/');
        var query = uri.Query.Length <= 1
            ? []
            : uri.Query[1..]
                .Split('&')
                .Where(part => part.Length > 0 && !IsTrackingParameter(Uri.UnescapeDataString(part.Split('=', 2)[0])))
                .Order(StringComparer.Ordinal)
                .ToArray();

        return host + port + (path.Length == 0 ? "/" : path) + (query.Length == 0 ? string.Empty : "?" + string.Join('&', query));
    }

    /// <summary>The keys of a checked page: of the address it was queued at and, after redirects, the one it ended on.</summary>
    public static IEnumerable<string> Keys(string url, string? finalUrl) =>
        finalUrl is null ? [Key(url)] : new[] { Key(url), Key(finalUrl) }.Distinct(StringComparer.Ordinal);
}
