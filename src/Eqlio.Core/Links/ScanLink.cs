namespace Eqlio.Core.Links;

/// <summary>What the broken-link check found for a link.</summary>
public enum LinkStatus
{
    /// <summary>Found on a page; not checked yet.</summary>
    Pending,

    /// <summary>The address answered and, for a fragment on the site, the place it points at exists.</summary>
    Ok,

    /// <summary>The address answers, but only after a chain of two or more redirects.</summary>
    Warning,

    /// <summary>Error status, no answer in time, unknown host, a missing place on the page or a redirect loop.</summary>
    Broken,

    /// <summary>The server refused the check itself (429, or a bot block on another site); not counted as broken.</summary>
    Unverified,

    /// <summary>Not requested: robots.txt, the scan target checks or the project's setting for other sites.</summary>
    Skipped,
}

/// <summary>Why a link is broken, unverified, skipped or a warning.</summary>
public enum LinkProblem
{
    /// <summary>The server answered with an error status (4xx or 5xx).</summary>
    HttpError,

    /// <summary>No answer within the time allowed.</summary>
    Timeout,

    /// <summary>The host name does not resolve.</summary>
    DnsError,

    /// <summary>The server could not be reached.</summary>
    Unreachable,

    /// <summary>The page answers but has no element with the fragment's id or anchor name.</summary>
    MissingAnchor,

    /// <summary>The redirects go round in a loop or do not end.</summary>
    TooManyRedirects,

    /// <summary>Two or more redirects before the address answers.</summary>
    RedirectChain,

    /// <summary>Too many requests (429), or another site turning automated requests away (401, 403, 999).</summary>
    BotBlocked,

    /// <summary>The site's robots.txt does not allow it.</summary>
    Robots,

    /// <summary>The scan target checks refused the address (for example an internal address).</summary>
    Blocked,

    /// <summary>The project does not check links to other sites.</summary>
    ExternalOff,
}

/// <summary>
/// A link found on the pages of a site scan, checked once per scan. Broken links do not count in the score; a broken
/// skip link is tied to criterion 2.4.1.
/// </summary>
public class ScanLink
{
    /// <summary>Most redirects followed before a link counts as broken.</summary>
    public const int MaxRedirects = 10;

    /// <summary>Redirects from which a link is listed as a chain.</summary>
    public const int ChainRedirects = 2;

    /// <summary>The criterion a broken skip link fails (Bypass Blocks).</summary>
    public const string SkipLinkCriterion = "2.4.1";

    public long Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The normalised address with its fragment, if any; unique within a scan.</summary>
    public required string Url { get; set; }

    /// <summary>Whether the address is on another site than the scan's.</summary>
    public bool External { get; set; }

    public LinkStatus Status { get; set; } = LinkStatus.Pending;

    public LinkProblem? Problem { get; set; }

    /// <summary>The last status the server answered with, after redirects.</summary>
    public int? HttpStatus { get; set; }

    /// <summary>Where the redirects ended; null without redirects.</summary>
    public string? FinalUrl { get; set; }

    /// <summary>Redirects followed.</summary>
    public int Redirects { get; set; }

    public DateTimeOffset FoundAt { get; set; }

    public DateTimeOffset? CheckedAt { get; set; }

    public List<ScanLinkOccurrence> Occurrences { get; set; } = [];

    /// <summary>The fragment of an address, decoded, without the <c>#</c>; null when it has none.</summary>
    public static string? FragmentOf(string url)
    {
        var hash = url.IndexOf('#', StringComparison.Ordinal);
        if (hash < 0 || hash == url.Length - 1)
        {
            return null;
        }

        try
        {
            return Uri.UnescapeDataString(url[(hash + 1)..]);
        }
        catch (UriFormatException)
        {
            return url[(hash + 1)..];
        }
    }

    /// <summary>The address without its fragment.</summary>
    public static string WithoutFragment(string url)
    {
        var hash = url.IndexOf('#', StringComparison.Ordinal);
        return hash < 0 ? url : url[..hash];
    }

    /// <summary>
    /// Whether a fragment points at a place that exists: an element with that id, an anchor with that name, or the
    /// top of the page (<c>#top</c>), as browsers do.
    /// </summary>
    public static bool AnchorExists(string fragment, IReadOnlySet<string> anchors) =>
        anchors.Contains(fragment) || string.Equals(fragment, "top", StringComparison.OrdinalIgnoreCase);
}

/// <summary>A page of the scan with the link on it, and the link's text there.</summary>
public class ScanLinkOccurrence
{
    public const int TextMaxLength = 300;

    public long Id { get; set; }

    public long LinkId { get; set; }

    public long PageId { get; set; }

    /// <summary>The link's text (or its label), shortened; null when the link has none.</summary>
    public string? Text { get; set; }

    /// <summary>Whether the link is a skip link on this page: one of its first links, pointing at a place on it.</summary>
    public bool SkipLink { get; set; }
}
