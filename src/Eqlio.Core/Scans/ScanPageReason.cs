namespace Eqlio.Core.Scans;

/// <summary>Why a page was skipped or failed. Stored as text so the interface can translate it.</summary>
public enum ScanPageReason
{
    /// <summary>The site's robots.txt does not allow it.</summary>
    Robots,

    /// <summary>The address answered with something other than an HTML page.</summary>
    NotHtml,

    /// <summary>The address redirected to another site.</summary>
    OffSite,

    /// <summary>The address redirected to a page that is already part of the scan.</summary>
    Duplicate,

    /// <summary>The site answered with an HTTP error status.</summary>
    HttpError,

    /// <summary>The address is on a network the scanner may not reach.</summary>
    Blocked,

    /// <summary>The page could not be loaded or checked.</summary>
    LoadFailed,

    /// <summary>The address leads to the site's sign-in page, which is not scanned as a result.</summary>
    SignInPage,
}
