using Eqlio.Core.Projects;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Crawling;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner.Standalone;

/// <summary>What a scan without a server checks.</summary>
public sealed record StandaloneScanOptions
{
    /// <summary>The page to check; with <see cref="Crawl"/>, where the crawl starts. May be null when <see cref="Sitemap"/> is set.</summary>
    public Uri? Url { get; init; }

    /// <summary>A sitemap (or sitemap index) whose pages are checked, on the sitemap's own site.</summary>
    public Uri? Sitemap { get; init; }

    /// <summary>Pages to check as they are, for example the HTML files of a build directory; the include and exclude patterns apply.</summary>
    public IReadOnlyList<Uri> Pages { get; init; } = [];

    /// <summary>Follow the links of the checked pages on the same site.</summary>
    public bool Crawl { get; init; }

    /// <summary>Most pages checked, counting pages skipped on the way (but not pages robots.txt keeps out).</summary>
    public int MaxPages { get; init; } = 50;

    /// <summary>Most links away from the start page a crawl goes.</summary>
    public int MaxDepth { get; init; } = 3;

    /// <summary><c>desktop</c>, <c>mobile</c> or both.</summary>
    public IReadOnlyList<string> Viewports { get; init; } = [ProjectRules.Desktop];

    public string WcagVersion { get; init; } = "2.2";

    public string WcagLevel { get; init; } = "AA";

    public IReadOnlyList<string> Include { get; init; } = [];

    public IReadOnlyList<string> Exclude { get; init; } = [];

    /// <summary>Honour the site's robots.txt in a crawl or a sitemap scan; a single page is checked regardless.</summary>
    public bool RespectRobotsTxt { get; init; } = true;

    /// <summary>Also press Tab through each page (keyboard rules).</summary>
    public bool KeyboardChecks { get; init; }

    /// <summary>Also narrow, zoom and re-space each page (layout rules).</summary>
    public bool LayoutChecks { get; init; }
}

/// <summary>A finding on one page: one element that failed a rule, or that a person needs to look at.</summary>
public sealed record StandaloneFinding(
    ScanIssueKind Kind,
    string RuleId,
    string Impact,
    string Help,
    string? HelpUrl,
    IReadOnlyList<string> Viewports,
    string? Selector,
    string? Html,
    string? Fingerprint);

/// <summary>One page of the scan and what happened to it.</summary>
public sealed record StandalonePage(
    string Url,
    ScanPageStatus Status,
    ScanPageReason? Reason,
    string? Problem,
    int? HttpStatus,
    string? FinalUrl,
    string? Title,
    IReadOnlyList<string> CheckedViewports,
    IReadOnlyList<StandaloneFinding> Findings);

/// <summary>The result of a scan without a server.</summary>
/// <param name="Rules">The engine's rules by id, with their success criteria; includes every rule, not only those run.</param>
public sealed record StandaloneScanResult(
    string EngineVersion,
    IReadOnlyList<string> RulesRun,
    IReadOnlyDictionary<string, EngineRule> Rules,
    IReadOnlyList<StandalonePage> Pages,
    bool LimitReached);

/// <summary>
/// Checks a page, the pages of a sitemap or a crawl of a site without a database: the same browser, rule selection
/// and page checks as a server scan, with the pages held in memory. One page is checked at a time.
/// </summary>
public sealed class StandaloneScan(PageScanner scanner, ILogger logger)
{
    private const int MaxSitemapFiles = 50;
    private const int MaxSitemapNesting = 3;
    private const int MaxSitemapEntries = 50_000;

    /// <summary>Called after each page, for progress output.</summary>
    public Action<StandalonePage, int>? PageDone { get; init; }

    public async Task<StandaloneScanResult> RunAsync(StandaloneScanOptions options, CancellationToken cancellationToken)
    {
        if (options.Url is null && options.Sitemap is null && options.Pages.Count == 0)
        {
            throw new ArgumentException("A page address, a sitemap or a list of pages is needed.", nameof(options));
        }

        var build = await scanner.GetRuleCatalogAsync();
        var rules = build.Catalog.Rules.ToDictionary(rule => rule.RuleId, StringComparer.Ordinal);
        var ruleIds = RuleSelection.Select(build.Catalog.Rules, options.WcagVersion, options.WcagLevel)
            .Where(id => options.KeyboardChecks || !KeyboardRules.IsKeyboardRule(id))
            .Where(id => options.LayoutChecks || !LayoutRules.IsLayoutRule(id))
            // The command-line tool does not check the extra modes (docs/display-modes.md).
            .Where(id => !ModeRules.IsModeRule(id))
            .ToArray();
        var keyboard = ruleIds.Where(KeyboardRules.IsKeyboardRule).ToHashSet(StringComparer.Ordinal);
        var layout = ruleIds.Where(LayoutRules.IsLayoutRule).ToHashSet(StringComparer.Ordinal);
        var viewports = ProjectRules.OrderViewports(options.Viewports).Select(ScanViewport.For).ToList();
        if (viewports.Count == 0)
        {
            viewports.Add(ScanViewport.Desktop);
        }

        var state = new CrawlState(options);
        await using var fetcher = options.Sitemap is not null || (options.Crawl && options.RespectRobotsTxt)
            ? new SiteFetcher(scanner.Policy, await scanner.GetUserAgentAsync(), logger)
            : null;

        if (options.Url is not null)
        {
            CrawlUrl.TryNormalize(options.Url.AbsoluteUri, null, out var start);
            start ??= options.Url;
            state.Origins.Add(CrawlUrl.Origin(start));
            // The start page is checked even if the include and exclude patterns leave it out, as in a server scan.
            state.Add(start, 0);
        }

        foreach (var listed in options.Pages)
        {
            CrawlUrl.TryNormalize(listed.AbsoluteUri, null, out var uri);
            uri ??= listed;
            state.Origins.Add(CrawlUrl.Origin(uri));
            if (state.Filter.Allows(uri) && !state.Add(uri, 0) && state.BudgetFull)
            {
                break;
            }
        }

        if (options.Sitemap is not null)
        {
            state.Origins.Add(CrawlUrl.Origin(options.Sitemap));
            await ReadSitemapsAsync(fetcher!, state, options.Sitemap, cancellationToken);
        }

        var pages = new List<StandalonePage>();
        BrowserSlot? slot = null;
        try
        {
            while (state.Queue.TryDequeue(out var queued))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (fetcher is not null && options.RespectRobotsTxt && (options.Crawl || options.Sitemap is not null) &&
                    !await state.RobotsAllowAsync(fetcher, queued.Uri, cancellationToken))
                {
                    var robots = new StandalonePage(
                        queued.Uri.AbsoluteUri, ScanPageStatus.Skipped, ScanPageReason.Robots,
                        ScanProblem.Of(ScanProblemCode.RobotsDisallowed).Message, null, null, null, [], []);
                    pages.Add(robots);
                    PageDone?.Invoke(robots, pages.Count);
                    continue;
                }

                if (slot is null || slot.PagesVisited >= scanner.Options.PagesPerBrowserContext)
                {
                    if (slot is not null)
                    {
                        await slot.DisposeAsync();
                    }

                    slot = await scanner.OpenSlotAsync();
                }

                var (page, links, healthy) = await CheckAsync(slot, queued, viewports, ruleIds, keyboard, layout, state, cancellationToken);
                if (!healthy)
                {
                    await slot.DisposeAsync();
                    slot = null;
                }

                pages.Add(page);
                PageDone?.Invoke(page, pages.Count);

                if (options.Crawl && page.Status == ScanPageStatus.Completed && queued.Depth < options.MaxDepth)
                {
                    var baseUri = new Uri(page.FinalUrl ?? page.Url);
                    foreach (var href in links.Distinct(StringComparer.Ordinal))
                    {
                        if (CrawlUrl.TryNormalize(href, baseUri, out var uri) && state.OnSite(uri) && state.Filter.Allows(uri) &&
                            !CrawlUrl.LooksLikeFile(uri) && !state.Add(uri, queued.Depth + 1) && state.BudgetFull)
                        {
                            break;
                        }
                    }
                }
            }
        }
        finally
        {
            if (slot is not null)
            {
                await slot.DisposeAsync();
            }
        }

        return new StandaloneScanResult(build.Catalog.EngineVersion, ruleIds, rules, pages, state.LimitReached);
    }

    private static async Task<(StandalonePage Page, List<string> Links, bool Healthy)> CheckAsync(
        BrowserSlot slot,
        Queued queued,
        IReadOnlyList<ScanViewport> viewports,
        string[] ruleIds,
        IReadOnlySet<string> keyboard,
        IReadOnlySet<string> layout,
        CrawlState state,
        CancellationToken cancellationToken)
    {
        var healthy = true;
        var first = await VisitAsync(viewports[0], final => state.CheckFinalUrl(queued, final), first: true);
        var links = new List<string>();
        var checkedIn = new List<string>();
        var findings = new List<StandaloneFinding>();
        var problems = new List<string>();

        if (first.Status == ScanPageStatus.Completed)
        {
            checkedIn.Add(viewports[0].Name);
            Merge(findings, first.Issues, viewports[0].Name);
            links.AddRange(first.Links ?? []);
            foreach (var viewport in viewports.Skip(1))
            {
                var other = await VisitAsync(viewport, final => state.OnSite(final) ? null : OffSite(final), first: false);
                if (other.Status == ScanPageStatus.Completed)
                {
                    checkedIn.Add(viewport.Name);
                    Merge(findings, other.Issues, viewport.Name);
                    links.AddRange(other.Links ?? []);
                }
                else
                {
                    problems.Add($"Not checked in the {viewport.Name} viewport: {other.Problem?.Message ?? ScanProblem.Of(ScanProblemCode.CheckFailed).Message}");
                }
            }
        }

        var problem = first.Status == ScanPageStatus.Completed
            ? (problems.Count > 0 ? string.Join(" ", problems) : null)
            : first.Problem?.Message;
        var page = new StandalonePage(
            queued.Uri.AbsoluteUri, first.Status, first.Reason, problem, first.HttpStatus, first.FinalUrl, first.Title, checkedIn, findings);
        return (page, links, healthy);

        async Task<PageVisit> VisitAsync(ScanViewport viewport, Func<Uri, (ScanPageReason, ScanProblem)?> checkFinalUrl, bool first)
        {
            try
            {
                return await slot.VisitAsync(
                    queued.Uri, viewport, ruleIds, checkFinalUrl, fullPage: false, cancellationToken,
                    keyboard: first ? keyboard : null, layout: first ? layout : null);
            }
            catch (Exception exception) when (exception is not OperationCanceledException && !IsBrowserMissing(exception))
            {
                healthy = false;
                return PageVisit.Failed(ScanPageReason.LoadFailed, ScanProblem.Of(ScanProblemCode.CheckFailed));
            }
        }
    }

    /// <summary>Whether Playwright failed because its browser is not installed.</summary>
    public static bool IsBrowserMissing(Exception exception) =>
        exception is Microsoft.Playwright.PlaywrightException &&
        exception.Message.Contains("Executable doesn't exist", StringComparison.OrdinalIgnoreCase);

    private static (ScanPageReason, ScanProblem) OffSite(Uri final) =>
        (ScanPageReason.OffSite, ScanProblem.Of(ScanProblemCode.OffSite, ("url", final.AbsoluteUri)));

    /// <summary>An element failing the same rule in several viewports is one finding, as in a server scan.</summary>
    private static void Merge(List<StandaloneFinding> merged, IReadOnlyList<ScanIssue>? found, string viewport)
    {
        var earlier = merged
            .Select((finding, index) => (finding, index))
            .Where(pair => !pair.finding.Viewports.Contains(viewport))
            .GroupBy(pair => (pair.finding.Kind, pair.finding.RuleId, pair.finding.Selector))
            .ToDictionary(group => group.Key, group => new Queue<int>(group.Select(pair => pair.index)));

        foreach (var issue in found ?? [])
        {
            if (earlier.TryGetValue((issue.Kind, issue.RuleId, issue.Selector), out var same) && same.TryDequeue(out var index))
            {
                var match = merged[index];
                merged[index] = match with
                {
                    Viewports = [.. match.Viewports, viewport],
                    Impact = ImpactRank(issue.Impact) < ImpactRank(match.Impact) ? issue.Impact : match.Impact,
                };
            }
            else
            {
                merged.Add(new StandaloneFinding(
                    issue.Kind, issue.RuleId, issue.Impact, issue.Help, issue.HelpUrl, [viewport], issue.Selector, issue.Html, issue.Fingerprint));
            }
        }
    }

    /// <summary>0 for critical up to 3 for minor.</summary>
    public static int ImpactRank(string impact) => impact switch
    {
        "critical" => 0,
        "serious" => 1,
        "moderate" => 2,
        _ => 3,
    };

    private async Task ReadSitemapsAsync(SiteFetcher fetcher, CrawlState state, Uri sitemap, CancellationToken cancellationToken)
    {
        var pending = new Queue<(Uri Url, int Nesting)>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { sitemap.AbsoluteUri };
        pending.Enqueue((sitemap, 0));
        var files = 0;
        var found = 0;
        while (pending.Count > 0 && files < MaxSitemapFiles && !state.BudgetFull)
        {
            var (url, nesting) = pending.Dequeue();
            var content = await fetcher.GetSitemapAsync(url, MaxSitemapEntries, cancellationToken);
            files++;
            if (content is null)
            {
                continue;
            }

            if (nesting < MaxSitemapNesting)
            {
                foreach (var entry in content.Sitemaps)
                {
                    if (CrawlUrl.TryNormalize(entry, null, out var uri) && state.OnSite(uri) && seen.Add(uri.AbsoluteUri))
                    {
                        pending.Enqueue((uri, nesting + 1));
                    }
                }
            }

            foreach (var entry in content.Pages)
            {
                if (CrawlUrl.TryNormalize(entry, null, out var uri) && state.OnSite(uri) && state.Filter.Allows(uri))
                {
                    if (state.Add(uri, 1))
                    {
                        found++;
                    }
                    else if (state.BudgetFull)
                    {
                        break;
                    }
                }
            }
        }

        if (files > 0 && found == 0 && state.Queue.Count == 0)
        {
            logger.LogWarning("The sitemap {Sitemap} listed no pages that could be checked", sitemap);
        }
    }

    private sealed record Queued(Uri Uri, int Depth, int Sequence);

    /// <summary>The pages found so far and the site they belong to.</summary>
    private sealed class CrawlState(StandaloneScanOptions options)
    {
        private readonly HashSet<string> _known = new(StringComparer.Ordinal);
        private readonly Dictionary<string, RobotsTxt> _robots = new(StringComparer.Ordinal);
        private int _sequence;

        public HashSet<string> Origins { get; } = new(StringComparer.Ordinal);

        public Queue<Queued> Queue { get; } = new();

        public PathFilter Filter { get; } = new(options.Include, options.Exclude);

        public bool LimitReached { get; private set; }

        public bool BudgetFull => _sequence >= Math.Max(1, options.MaxPages);

        public bool OnSite(Uri uri) => Origins.Contains(CrawlUrl.Origin(uri));

        /// <summary>Queues a page not seen before while the page limit allows; false when it was not queued.</summary>
        public bool Add(Uri uri, int depth)
        {
            if (_known.Contains(uri.AbsoluteUri))
            {
                return false;
            }

            if (BudgetFull)
            {
                LimitReached = true;
                return false;
            }

            _known.Add(uri.AbsoluteUri);
            Queue.Enqueue(new Queued(uri, depth, _sequence++));
            return true;
        }

        public (ScanPageReason, ScanProblem)? CheckFinalUrl(Queued page, Uri final)
        {
            if (!CrawlUrl.TryNormalize(final.AbsoluteUri, null, out var normalized) || normalized.AbsoluteUri == page.Uri.AbsoluteUri)
            {
                return null;
            }

            if (!OnSite(normalized))
            {
                // The start page may move, for example from http to https; the site is then crawled there too.
                if (page.Sequence == 0)
                {
                    Origins.Add(CrawlUrl.Origin(normalized));
                    _known.Add(normalized.AbsoluteUri);
                    return null;
                }

                return OffSite(normalized);
            }

            if (!_known.Add(normalized.AbsoluteUri))
            {
                return (ScanPageReason.Duplicate, ScanProblem.Of(ScanProblemCode.Duplicate, ("url", normalized.AbsoluteUri)));
            }

            return null;
        }

        public async Task<bool> RobotsAllowAsync(SiteFetcher fetcher, Uri uri, CancellationToken cancellationToken)
        {
            var origin = CrawlUrl.Origin(uri);
            if (!_robots.TryGetValue(origin, out var robots))
            {
                robots = (await fetcher.GetRobotsAsync(origin, cancellationToken)).Robots;
                _robots[origin] = robots;
            }

            return robots.IsAllowed(CrawlUrl.PathAndQuery(uri));
        }
    }
}
