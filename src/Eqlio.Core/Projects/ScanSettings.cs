namespace Eqlio.Core.Projects;

/// <summary>How a project's site is scanned. Stored with the project as JSON.</summary>
public class ScanSettings
{
    /// <summary>Most pages one scan visits.</summary>
    public int MaxPages { get; set; } = ProjectRules.DefaultMaxPages;

    /// <summary>Find pages in the site's sitemap.</summary>
    public bool UseSitemap { get; set; } = true;

    /// <summary>Find pages by following links on the scanned pages.</summary>
    public bool FollowLinks { get; set; } = true;

    /// <summary>Most links followed from the start page.</summary>
    public int MaxDepth { get; set; } = ProjectRules.DefaultMaxDepth;

    /// <summary>Path patterns a page must match to be scanned; empty means every page.</summary>
    public List<string> IncludePatterns { get; set; } = [];

    /// <summary>Path patterns of pages that are never scanned.</summary>
    public List<string> ExcludePatterns { get; set; } = [];

    /// <summary>
    /// Path patterns of the site's most important pages; issues found on them get a higher priority
    /// (<c>docs/issue-priority.md</c>). Scans do not use them.
    /// </summary>
    public List<string> ImportantPatterns { get; set; } = [];

    /// <summary>Leave out pages the site's robots.txt does not allow.</summary>
    public bool RespectRobotsTxt { get; set; } = true;

    /// <summary>Milliseconds to wait between two page requests of one scan.</summary>
    public int RequestDelayMs { get; set; } = ProjectRules.DefaultRequestDelayMs;

    /// <summary>Viewports each page is scanned in: <c>desktop</c>, <c>mobile</c>.</summary>
    public List<string> Viewports { get; set; } = [.. ProjectRules.Viewports];

    /// <summary>Store a screenshot of the whole of every checked page, besides those of the failing elements.</summary>
    public bool FullPageScreenshots { get; set; }

    /// <summary>
    /// Press Tab through every page in the first viewport and run the keyboard rules (<c>docs/keyboard-checks.md</c>).
    /// </summary>
    public bool KeyboardChecks { get; set; } = true;

    /// <summary>
    /// Check every page in the first viewport at 320 CSS pixels, at 200 % zoom and with wider text spacing, and
    /// measure its controls, with the layout rules (<c>docs/layout-checks.md</c>).
    /// </summary>
    public bool LayoutChecks { get; set; } = true;

    /// <summary>
    /// Extra modes every page is also checked in, in the first viewport: <c>dark</c>, <c>reduced-motion</c>,
    /// <c>forced-colors</c> (<c>docs/display-modes.md</c>). Empty for none; each one adds to the time a scan takes.
    /// </summary>
    public List<string> Modes { get; set; } = [];

    /// <summary>In a site scan, check the links on every checked page for broken links (<c>docs/broken-links.md</c>).</summary>
    public bool CheckLinks { get; set; } = true;

    /// <summary>With <see cref="CheckLinks"/>, also check the links to other sites.</summary>
    public bool CheckExternalLinks { get; set; } = true;

    /// <summary><c>2.1</c> or <c>2.2</c>.</summary>
    public string WcagVersion { get; set; } = ProjectRules.DefaultWcagVersion;

    /// <summary><c>A</c> or <c>AA</c>.</summary>
    public string WcagLevel { get; set; } = ProjectRules.DefaultWcagLevel;

    /// <summary>Pages opened at the same time during one scan.</summary>
    public int Concurrency { get; set; } = ProjectRules.DefaultConcurrency;

    public ScanSettings Copy() => new()
    {
        MaxPages = MaxPages,
        UseSitemap = UseSitemap,
        FollowLinks = FollowLinks,
        MaxDepth = MaxDepth,
        IncludePatterns = [.. IncludePatterns],
        ExcludePatterns = [.. ExcludePatterns],
        ImportantPatterns = [.. ImportantPatterns],
        RespectRobotsTxt = RespectRobotsTxt,
        RequestDelayMs = RequestDelayMs,
        Viewports = [.. Viewports],
        FullPageScreenshots = FullPageScreenshots,
        KeyboardChecks = KeyboardChecks,
        LayoutChecks = LayoutChecks,
        Modes = [.. Modes],
        CheckLinks = CheckLinks,
        CheckExternalLinks = CheckExternalLinks,
        WcagVersion = WcagVersion,
        WcagLevel = WcagLevel,
        Concurrency = Concurrency,
    };
}
