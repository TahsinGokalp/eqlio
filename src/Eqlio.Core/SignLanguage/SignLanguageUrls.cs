namespace Eqlio.Core.SignLanguage;

/// <summary>
/// Addresses as bindings keep them, so that the toolbar can compare them with the page it runs on. The toolbar's
/// <c>normalizeUrl</c> does the same: lower-case scheme and host, no default port, no fragment, no trailing slash
/// except for the root; the query stays, because it can name another page.
/// </summary>
public static class SignLanguageUrls
{
    /// <summary>The normalised address, or null when the text is not an absolute http or https address.</summary>
    public static string? Normalize(string? value)
    {
        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.Host.Length == 0)
        {
            return null;
        }

        var path = uri.AbsolutePath;
        if (path.Length > 1 && path.EndsWith('/'))
        {
            path = path.TrimEnd('/');
            if (path.Length == 0)
            {
                path = "/";
            }
        }

        var port = uri.IsDefaultPort ? string.Empty : ":" + uri.Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return $"{uri.Scheme}://{uri.IdnHost.ToLowerInvariant()}{port}{path}{uri.Query}";
    }
}
