using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Issues;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Core.Network;
using Eqlio.Scanner.Keyboard;
using Eqlio.Scanner.Layout;
using Eqlio.Scanner.Modes;
using Eqlio.Scanner.Audiovisual;
using Eqlio.Scanner.Network;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>
/// One filtering proxy with a browser context per viewport behind it. It checks one page at a time, so a refusal by
/// the proxy belongs to the page being loaded.
/// </summary>
public sealed class BrowserSlot : IAsyncDisposable
{
    private const int HtmlSnippetLimit = 2000;
    private const int LoadTimeoutMs = 45_000;
    private const int LinkLimit = 5000;
    private const int DocumentLinkLimit = 500;
    private const int CheckedLinkLimit = 1000;
    private const int AnchorLimit = 10_000;

    private const string HasPasswordField = "() => document.querySelector('input[type=password]') !== null";

    private const string CollectLinks =
        "limit => Array.from(document.querySelectorAll('a[href], area[href]'), a => a.href).slice(0, limit)";

    /// <summary>
    /// Links to PDF and office files with the text a reader hears for them: <c>aria-labelledby</c>, <c>aria-label</c>,
    /// the link's text, its images' alternatives, its title. Must match <see cref="Eqlio.Core.Documents.ScanDocument.TypeOf"/>.
    /// </summary>
    private const string CollectDocumentLinks = """
        limit => {
          const pattern = /\.(pdf|docx?|docm|dotx?|rtf|odt|xlsx?|xlsm|xlsb|ods|pptx?|pptm|ppsx?|odp)$/i;
          const clean = text => (text || '').replace(/\s+/g, ' ').trim();
          const label = a => {
            const ids = (a.getAttribute('aria-labelledby') || '').split(/\s+/).filter(Boolean);
            const labelled = clean(ids.map(id => document.getElementById(id)?.textContent || '').join(' '));
            return labelled || clean(a.getAttribute('aria-label')) || clean(a.innerText ?? a.textContent) ||
              clean(Array.from(a.querySelectorAll('img[alt]'), img => img.alt).join(' ')) ||
              clean(a.getAttribute('alt')) || clean(a.getAttribute('title'));
          };
          const found = [];
          for (const a of document.querySelectorAll('a[href], area[href]')) {
            let path;
            try { path = new URL(a.href).pathname; } catch { continue; }
            if (!pattern.test(path)) continue;
            found.push({ href: a.href, text: label(a).slice(0, 300) });
            if (found.length >= limit) break;
          }
          return found;
        }
        """;

    /// <summary>
    /// The http and https links of a page for the broken-link check, with the text a reader hears for each and whether
    /// it is a skip link (one of the first three links, pointing at a place on the same page), and the ids and anchor
    /// names a fragment can point at.
    /// </summary>
    private const string CollectPageLinks = """
        ([limit, anchorLimit]) => {
          const clean = text => (text || '').replace(/\s+/g, ' ').trim();
          const label = a => {
            const ids = (a.getAttribute('aria-labelledby') || '').split(/\s+/).filter(Boolean);
            const labelled = clean(ids.map(id => document.getElementById(id)?.textContent || '').join(' '));
            return labelled || clean(a.getAttribute('aria-label')) || clean(a.innerText ?? a.textContent) ||
              clean(Array.from(a.querySelectorAll('img[alt]'), img => img.alt).join(' ')) ||
              clean(a.getAttribute('alt')) || clean(a.getAttribute('title'));
          };
          const links = [];
          const all = Array.from(document.querySelectorAll('a[href], area[href]'));
          all.forEach((a, index) => {
            if (links.length >= limit) return;
            let url;
            try { url = new URL(a.href); } catch { return; }
            if (url.protocol !== 'http:' && url.protocol !== 'https:') return;
            const raw = (a.getAttribute('href') || '').trim();
            const skip = index < 3 && raw.length > 1 && raw.startsWith('#');
            links.push({ href: a.href, text: label(a).slice(0, 300), skip });
          });
          const anchors = new Set();
          for (const element of document.querySelectorAll('[id]')) {
            if (anchors.size >= anchorLimit) break;
            anchors.add(element.id);
          }
          for (const element of document.querySelectorAll('a[name]')) {
            if (anchors.size >= anchorLimit) break;
            anchors.add(element.getAttribute('name'));
          }
          return { links, anchors: Array.from(anchors) };
        }
        """;

    private readonly ScanTargetPolicy _policy;
    private readonly FilteringProxy _proxy;
    private readonly Func<ScanViewport, Task<IBrowserContext>> _openContext;
    private readonly Dictionary<string, IBrowserContext> _contexts = new(StringComparer.Ordinal);
    private readonly ScannerOptions _options;
    private readonly ILogger _logger;
    private readonly SiteAccess? _access;

    internal BrowserSlot(
        ScanTargetPolicy policy,
        ScannerOptions options,
        FilteringProxy proxy,
        Func<ScanViewport, Task<IBrowserContext>> openContext,
        ILogger logger,
        SiteAccess? access = null)
    {
        _access = access;
        _policy = policy;
        _options = options;
        _proxy = proxy;
        _openContext = openContext;
        _logger = logger;
    }

    /// <summary>Pages loaded in this slot so far, in all viewports.</summary>
    public int PagesVisited { get; private set; }

    /// <summary>
    /// Opens the page in <paramref name="viewport"/>, runs the rule engine on it, collects its links and takes
    /// screenshots of the failing elements.
    /// </summary>
    /// <param name="checkFinalUrl">
    /// Called with the address the page ended on after redirects; a returned reason skips the page without checking it.
    /// </param>
    /// <param name="fullPage">Also take a screenshot of the whole page.</param>
    /// <param name="inventory">
    /// Also read what the page holds for the guided tests and the media list (<see cref="PageInventory"/>) and its
    /// links to documents.
    /// </param>
    /// <param name="keyboard">
    /// Also press Tab through the page and run these keyboard rules (<see cref="KeyboardRules"/>); null or empty for
    /// none. The rule engine never gets them, whether or not they are listed in <paramref name="ruleIds"/>.
    /// </param>
    /// <param name="layout">
    /// Also narrow, zoom and re-space the page and measure its controls with these layout rules
    /// (<see cref="LayoutRules"/>); null or empty for none. Like the keyboard rules, never given to the rule engine.
    /// </param>
    /// <param name="modes">
    /// Also check the page again in these extra modes (<see cref="ModeChecker"/>); null or empty for none.
    /// </param>
    public Task<PageVisit> VisitAsync(
        Uri url,
        ScanViewport viewport,
        IReadOnlyList<string> ruleIds,
        Func<Uri, (ScanPageReason Reason, ScanProblem Problem)?> checkFinalUrl,
        bool fullPage,
        CancellationToken cancellationToken,
        bool inventory = false,
        IReadOnlySet<string>? keyboard = null,
        IReadOnlySet<string>? layout = null,
        ModePlan? modes = null) =>
        OpenAsync(url, viewport, ruleIds, checkFinalUrl, fullPage, probe: false, cancellationToken, inventory, keyboard, layout, modes);

    /// <summary>How many connections the slot's proxy refused so far; a user flow compares it before and after each step.</summary>
    internal int BlockedCount => _proxy.Blocked.Count;

    /// <summary>The proxy's latest refusal, if any.</summary>
    internal ScanProblem? LastBlocked => _proxy.Blocked.LastOrDefault()?.Problem;

    /// <summary>The proxy's refusal of <paramref name="host"/>, if it refused it.</summary>
    internal ScanProblem? BlockedProblem(string host) => _proxy.FindBlocked(host)?.Problem;

    internal ScanTargetPolicy Policy => _policy;

    /// <summary>
    /// Opens a page that stays open for a user flow's steps, in the context of <paramref name="viewport"/>, with the
    /// scan's sign-in details. The caller closes it.
    /// </summary>
    internal async Task<IPage> OpenLivePageAsync(ScanViewport viewport)
    {
        var context = await ContextAsync(viewport);
        PagesVisited++;
        var page = await context.NewPageAsync();
        if (_access is not null)
        {
            await _access.AttachAsync(context, page);
        }

        return page;
    }

    /// <summary>The browser context of <paramref name="viewport"/>, opened when first needed.</summary>
    internal async Task<IBrowserContext> ContextAsync(ScanViewport viewport)
    {
        if (!_contexts.TryGetValue(viewport.Name, out var context))
        {
            context = await _openContext(viewport);
            _contexts[viewport.Name] = context;
        }

        return context;
    }

    /// <summary>
    /// Checks a user flow's page as it is now, without loading it again: runs the rule engine and takes screenshots,
    /// with password fields and <paramref name="secrets"/> masked. Links and the page inventory are not read.
    /// </summary>
    internal async Task<PageVisit> CheckLiveAsync(
        IPage page, ScanViewport viewport, IReadOnlyList<string> ruleIds, IReadOnlyList<string> secrets, bool fullPage, CancellationToken cancellationToken)
    {
        try
        {
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 5_000 });
        }
        catch (TimeoutException)
        {
            // Checked as it is.
        }

        var title = await page.TitleAsync();
        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "rule", Values = EngineRules(ruleIds) },
            Ancestry = true,
        });

        var issues = new List<ScanIssue>();
        AddIssues(issues, result.Violations, ScanIssueKind.Violation, viewport);
        AddIssues(issues, result.Incomplete, ScanIssueKind.NeedsReview, viewport);

        var camera = new EvidenceCamera(page, viewport, _options, _logger, secrets);
        var (screenshots, wholePage) = await camera.CaptureAsync(issues, fullPage, cancellationToken);

        return new PageVisit(
            ScanPageStatus.Completed,
            FinalUrl: page.Url,
            Title: title,
            EngineVersion: result.TestEngine?.Version,
            Issues: issues,
            Links: [],
            Screenshots: screenshots,
            FullPageScreenshot: wholePage);
    }

    /// <summary>A screenshot of the viewport as it is now, with password fields and secrets masked.</summary>
    internal Task<byte[]?> CaptureFailureAsync(IPage page, ScanViewport viewport, IReadOnlyList<string> secrets) =>
        new EvidenceCamera(page, viewport, _options, _logger, secrets).CaptureViewportAsync();

    /// <summary>
    /// Only loads the page and tells whether it looks signed out, as <see cref="VisitAsync"/> would; null when it
    /// does not, or when it could not be loaded.
    /// </summary>
    public async Task<SignOutSign?> ProbeSignedOutAsync(Uri url, ScanViewport viewport, CancellationToken cancellationToken)
    {
        var visit = await OpenAsync(url, viewport, [], _ => null, fullPage: false, probe: true, cancellationToken, inventory: false, keyboard: null, layout: null, modes: null);
        return visit.SignedOut;
    }

    private async Task<PageVisit> OpenAsync(
        Uri url,
        ScanViewport viewport,
        IReadOnlyList<string> ruleIds,
        Func<Uri, (ScanPageReason Reason, ScanProblem Problem)?> checkFinalUrl,
        bool fullPage,
        bool probe,
        CancellationToken cancellationToken,
        bool inventory,
        IReadOnlySet<string>? keyboard,
        IReadOnlySet<string>? layout,
        ModePlan? modes)
    {
        // Checked here first for a clear message; the proxy repeats the check on every connection.
        var decision = await _policy.CheckUrlAsync(url.AbsoluteUri, cancellationToken);
        if (!decision.Allowed)
        {
            return PageVisit.Failed(ScanPageReason.Blocked, decision.Problem!);
        }

        var context = await ContextAsync(viewport);
        PagesVisited++;
        var page = await context.NewPageAsync();
        try
        {
            if (_access is not null)
            {
                await _access.AttachAsync(context, page);
            }

            await using var cancel = cancellationToken.Register(() => _ = page.CloseAsync());
            return await VisitAsync(page, url, viewport, ruleIds, checkFinalUrl, fullPage, probe, inventory, keyboard, layout, modes, cancellationToken);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        finally
        {
            try
            {
                await page.CloseAsync();
            }
            catch (PlaywrightException)
            {
                // Already closed.
            }
        }
    }

    private async Task<PageVisit> VisitAsync(
        IPage page,
        Uri url,
        ScanViewport viewport,
        IReadOnlyList<string> ruleIds,
        Func<Uri, (ScanPageReason Reason, ScanProblem Problem)?> checkFinalUrl,
        bool fullPage,
        bool probe,
        bool inventory,
        IReadOnlySet<string>? keyboard,
        IReadOnlySet<string>? layout,
        ModePlan? modes,
        CancellationToken cancellationToken)
    {
        var blockedBefore = _proxy.Blocked.Count;

        IResponse? response;
        try
        {
            response = await page.GotoAsync(url.AbsoluteUri, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = LoadTimeoutMs });
        }
        catch (PlaywrightException exception) when (!cancellationToken.IsCancellationRequested)
        {
            if (exception.Message.Contains("Download is starting", StringComparison.OrdinalIgnoreCase))
            {
                return PageVisit.Skipped(ScanPageReason.NotHtml, ScanProblem.Of(ScanProblemCode.Download));
            }

            // A refused https tunnel surfaces as a network error; report why instead.
            if (_proxy.Blocked.Count > blockedBefore)
            {
                return PageVisit.Failed(ScanPageReason.Blocked, _proxy.Blocked.Last().Problem!);
            }

            return PageVisit.Failed(ScanPageReason.LoadFailed, ScanProblem.Of(ScanProblemCode.NetworkError, ("detail", FirstLine(exception.Message))));
        }
        catch (TimeoutException) when (!cancellationToken.IsCancellationRequested)
        {
            return PageVisit.Failed(ScanPageReason.LoadFailed, ScanProblem.Of(ScanProblemCode.Timeout, ("seconds", LoadTimeoutMs / 1000)));
        }

        if (response is null)
        {
            return PageVisit.Failed(ScanPageReason.LoadFailed, ScanProblem.Of(ScanProblemCode.NoResponse));
        }

        var finalUrl = response.Url;
        var status = response.Status;

        // A redirect to a refused plain-http address ends on the proxy's refusal page.
        if (Uri.TryCreate(finalUrl, UriKind.Absolute, out var final) && status == 403 &&
            _proxy.FindBlocked(final.IdnHost) is { } refused)
        {
            return PageVisit.Failed(ScanPageReason.Blocked, refused.Problem!, status, finalUrl);
        }

        // With sign-in details, a page that ends on the sign-in page or is refused may mean the session ended.
        if (_access is not null && final is not null && _access.IsSignInPage(final))
        {
            return SignedOut(url, final, status, signInPage: true);
        }

        // A page sent elsewhere that asks for a password is taken for the sign-in page even without a pattern. Checked
        // before the duplicate check, so a sign-out link that ends there is recognised even if the page is known.
        if (_access is not null && final is not null && _access.IsOwnOrigin(final) && IsRedirected(url, final) &&
            await HasPasswordFieldAsync(page))
        {
            return SignedOut(url, final, status, signInPage: true);
        }

        if (final is not null && checkFinalUrl(final) is { } skip)
        {
            return PageVisit.Skipped(skip.Reason, skip.Problem, status, finalUrl);
        }

        if (_access is not null && final is not null && status is 401 or 403 && _access.IsOwnOrigin(final))
        {
            return SignedOut(url, final, status, signInPage: false);
        }

        if (status >= 400)
        {
            return PageVisit.Failed(ScanPageReason.HttpError, ScanProblem.Of(ScanProblemCode.HttpStatus, ("status", status)), status, finalUrl);
        }

        var contentType = await response.HeaderValueAsync("content-type") ?? string.Empty;
        if (!IsHtml(contentType))
        {
            var type = contentType.Split(';')[0].Trim();
            return PageVisit.Skipped(
                ScanPageReason.NotHtml,
                type.Length > 0
                    ? ScanProblem.Of(ScanProblemCode.NotHtmlType, ("type", type.Length > 100 ? type[..100] : type))
                    : ScanProblem.Of(ScanProblemCode.NotHtml),
                status,
                finalUrl);
        }

        try
        {
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 5_000 });
        }
        catch (TimeoutException)
        {
            // Pages that never go idle (polling, analytics) are scanned as they are.
        }

        if (probe)
        {
            return new PageVisit(ScanPageStatus.Completed, HttpStatus: status, FinalUrl: finalUrl);
        }

        var title = await page.TitleAsync();
        var links = await page.EvaluateAsync<string[]>(CollectLinks, LinkLimit) ?? [];
        var documents = inventory ? await ReadDocumentLinksAsync(page) : null;
        var pageLinks = inventory ? await ReadPageLinksAsync(page) : null;

        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "rule", Values = EngineRules(ruleIds) },
            // The full path of each element, which stays the same across pages; the selector is only unique on one.
            Ancestry = true,
        });

        // Read before the screenshots, which scroll the page.
        var contents = inventory ? await PageInventoryReader.ReadAsync(page, _logger) : null;
        if (contents is not null && await MediaReader.ReadAsync(page, _logger) is { } media)
        {
            contents = contents with { Media = media.Media, MediaTruncated = media.Truncated };
        }

        var issues = new List<ScanIssue>();
        AddIssues(issues, result.Violations, ScanIssueKind.Violation, viewport);
        AddIssues(issues, result.Incomplete, ScanIssueKind.NeedsReview, viewport);

        // The rule engine leaves every video without captions and all sound that plays by itself for review; what the
        // page shows for certain becomes a failure (docs/media.md).
        await MediaReader.ConfirmAsync(page, issues, _logger);

        // After the rule engine and the inventory, which read the page as it loaded; before the screenshots of the
        // findings, so the keyboard findings get theirs too. The walk leaves nothing focused and the page at its top.
        KeyboardResult? walk = null;
        if (keyboard is { Count: > 0 })
        {
            walk = await new KeyboardWalker(page, viewport, _options, keyboard, _logger).WalkAsync(cancellationToken);
            issues.AddRange(walk?.Issues ?? []);
        }

        // After the keyboard walk, which needs the page as it loaded; each layout check undoes its change.
        LayoutResult? checkedLayout = null;
        if (layout is { Count: > 0 })
        {
            checkedLayout = await new LayoutChecker(page, viewport, _options, layout, _logger)
                .CheckAsync(JudgedTargets(result), cancellationToken);
            issues.AddRange(checkedLayout?.Issues ?? []);
            _logger.LogDebug("Layout checks of {Url}: {Count} findings in {Ms} ms", url, checkedLayout?.Issues.Count, checkedLayout?.DurationMs);
        }

        // Last, as each mode changes how the page looks; the page is back in the default mode afterwards. Findings
        // made only in a mode were screenshotted in it.
        ModeResult? checkedModes = null;
        if (modes is { IsEmpty: false })
        {
            checkedModes = await new ModeChecker(page, viewport, _options, modes, _logger).CheckAsync(issues, cancellationToken);
            _logger.LogDebug("Mode checks of {Url}: {Count} findings, {Durations}", url, checkedModes.Issues.Count, checkedModes.DurationsMs);
        }

        var camera = new EvidenceCamera(page, viewport, _options, _logger);
        var (screenshots, wholePage) = await camera.CaptureAsync(issues, fullPage, cancellationToken);
        var before = BeforeAndAfter(screenshots, checkedLayout);
        if (checkedModes is not null)
        {
            issues.AddRange(checkedModes.Issues);
            foreach (var (issue, image) in checkedModes.Screenshots)
            {
                screenshots[issue] = image;
            }
        }

        return new PageVisit(
            ScanPageStatus.Completed,
            HttpStatus: status,
            FinalUrl: finalUrl,
            Title: title,
            EngineVersion: result.TestEngine?.Version,
            Issues: issues,
            Links: links,
            DocumentLinks: documents,
            PageLinks: pageLinks,
            Screenshots: screenshots,
            FullPageScreenshot: wholePage,
            Inventory: contents,
            Keyboard: walk?.Walk,
            KeyboardScreenshot: walk?.Screenshot,
            BeforeScreenshots: before,
            SkippedModes: checkedModes is { Skipped.Count: > 0 } ? checkedModes.Skipped : null);
    }

    private static async Task<PageLinks> ReadPageLinksAsync(IPage page)
    {
        var found = await page.EvaluateAsync<System.Text.Json.JsonElement>(CollectPageLinks, new[] { CheckedLinkLimit, AnchorLimit });
        var links = new List<PageLink>();
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        if (found.ValueKind != System.Text.Json.JsonValueKind.Object)
        {
            return new PageLinks(links, anchors);
        }

        if (found.TryGetProperty("links", out var list) && list.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var link in list.EnumerateArray())
            {
                var href = link.TryGetProperty("href", out var h) ? h.GetString() ?? string.Empty : string.Empty;
                if (href.Length == 0)
                {
                    continue;
                }

                links.Add(new PageLink(
                    href,
                    link.TryGetProperty("text", out var text) ? text.GetString() ?? string.Empty : string.Empty,
                    link.TryGetProperty("skip", out var skip) && skip.ValueKind == System.Text.Json.JsonValueKind.True));
            }
        }

        if (found.TryGetProperty("anchors", out var ids) && ids.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var id in ids.EnumerateArray())
            {
                if (id.GetString() is { Length: > 0 } value)
                {
                    anchors.Add(value);
                }
            }
        }

        return new PageLinks(links, anchors);
    }

    private static async Task<IReadOnlyList<DocumentLink>> ReadDocumentLinksAsync(IPage page)
    {
        var found = await page.EvaluateAsync<System.Text.Json.JsonElement>(CollectDocumentLinks, DocumentLinkLimit);
        if (found.ValueKind != System.Text.Json.JsonValueKind.Array)
        {
            return [];
        }

        return found.EnumerateArray()
            .Select(link => new DocumentLink(
                link.TryGetProperty("href", out var href) ? href.GetString() ?? string.Empty : string.Empty,
                link.TryGetProperty("text", out var text) ? text.GetString() ?? string.Empty : string.Empty))
            .Where(link => link.Href.Length > 0)
            .ToList();
    }

    /// <summary>
    /// The elements the rule engine's <c>target-size</c> rule judged on the page, failed, passed or undecided; the
    /// layout check of the same criterion leaves them to it.
    /// </summary>
    private static List<string> JudgedTargets(AxeResult result) =>
    [
        .. new[] { result.Violations, result.Incomplete, result.Passes }
            .SelectMany(items => items ?? [])
            .Where(item => item.Id == LayoutRules.EngineTargetSize)
            .SelectMany(item => item.Nodes ?? [])
            .Select(node => node.Target?.ToString())
            .OfType<string>(),
    ];

    /// <summary>
    /// For findings of the layout checks, the screenshot taken while the page was changed becomes the element's
    /// screenshot, and the one just taken of the page as it loaded becomes its "before"; returns the latter.
    /// </summary>
    private static Dictionary<ScanIssue, byte[]>? BeforeAndAfter(Dictionary<ScanIssue, byte[]> screenshots, LayoutResult? layout)
    {
        if (layout is null || layout.After.Count == 0)
        {
            return null;
        }

        var before = new Dictionary<ScanIssue, byte[]>(ReferenceEqualityComparer.Instance);
        foreach (var (issue, after) in layout.After)
        {
            if (screenshots.Remove(issue, out var image))
            {
                before[issue] = image;
            }

            screenshots[issue] = after;
            issue.ScreenshotSkip = null;
        }

        return before;
    }

    private static PageVisit SignedOut(Uri url, Uri final, int status, bool signInPage)
    {
        var sign = new SignOutSign(url.AbsoluteUri, signInPage ? null : status, signInPage ? final.AbsoluteUri : null);
        var visit = signInPage
            ? PageVisit.Skipped(ScanPageReason.SignInPage, ScanProblem.Of(ScanProblemCode.SignInPage, ("url", final.AbsoluteUri)), status, final.AbsoluteUri)
            : PageVisit.Failed(ScanPageReason.HttpError, ScanProblem.Of(ScanProblemCode.HttpStatus, ("status", status)), status, final.AbsoluteUri);
        return visit with { SignedOut = sign };
    }

    /// <summary>
    /// Whether a user flow's page looks signed out after it opened <paramref name="url"/>: refused with 401 or 403,
    /// on the sign-in page, or sent to another page that asks for a password.
    /// </summary>
    internal async Task<SignOutSign?> SignedOutAsync(IPage page, Uri url, int? status)
    {
        if (!Uri.TryCreate(page.Url, UriKind.Absolute, out var final))
        {
            return null;
        }

        var own = _access is null || _access.IsOwnOrigin(final);
        if (_access is not null && _access.IsSignInPage(final))
        {
            return new SignOutSign(url.AbsoluteUri, null, final.AbsoluteUri);
        }

        if (own && IsRedirected(url, final) && await HasPasswordFieldAsync(page))
        {
            return new SignOutSign(url.AbsoluteUri, null, final.AbsoluteUri);
        }

        return own && status is 401 or 403 ? new SignOutSign(url.AbsoluteUri, status, null) : null;
    }

    private static async Task<bool> HasPasswordFieldAsync(IPage page)
    {
        try
        {
            return await page.EvaluateAsync<bool>(HasPasswordField);
        }
        catch (PlaywrightException)
        {
            // The page moved on meanwhile; it is judged as it ends up.
            return false;
        }
    }

    /// <summary>Whether the page ended on another address than it was asked for, fragments aside.</summary>
    private static bool IsRedirected(Uri url, Uri final) =>
        !string.Equals(
            url.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped),
            final.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped),
            StringComparison.Ordinal);

    /// <summary>The rules the rule engine runs: all but Eqlio's own rules, which the scanner runs itself.</summary>
    private static List<string> EngineRules(IReadOnlyList<string> ruleIds) =>
        [.. ruleIds.Where(id => !OwnRules.IsOwnRule(id))];

    internal static void AddIssues(List<ScanIssue> issues, AxeResultItem[]? items, ScanIssueKind kind, ScanViewport viewport)
    {
        foreach (var item in items ?? [])
        {
            foreach (var node in item.Nodes ?? [])
            {
                var html = Truncate(node.Html);
                var (fingerprint, signature) = IssueFingerprint.Compute(
                    item.Id, node.Ancestry?.ToString() ?? node.Target?.ToString(), html);
                var (foreground, background) = ScanIssue.ContrastRules.Contains(item.Id) ? ContrastColors.Read(node) : (null, null);
                issues.Add(new ScanIssue
                {
                    Fingerprint = fingerprint,
                    Signature = signature,
                    Kind = kind,
                    RuleId = item.Id,
                    Impact = node.Impact ?? item.Impact ?? "minor",
                    Help = item.Help,
                    Description = item.Description,
                    HelpUrl = item.HelpUrl,
                    Viewports = [viewport.Name],
                    Selector = node.Target?.ToString(),
                    Html = html,
                    ForegroundColor = foreground,
                    BackgroundColor = background,
                });
            }
        }
    }

    private static bool IsHtml(string contentType)
    {
        var type = contentType.Split(';')[0].Trim();
        // Pages served without a type are treated as HTML, as browsers do when they sniff them.
        return type.Length == 0 ||
               type.Equals("text/html", StringComparison.OrdinalIgnoreCase) ||
               type.Equals("application/xhtml+xml", StringComparison.OrdinalIgnoreCase);
    }

    private static string FirstLine(string message)
    {
        var line = message.Split('\n', 2)[0].Trim();
        return line.Length > ScanProblem.DetailMaxLength ? line[..ScanProblem.DetailMaxLength] : line;
    }

    private static string? Truncate(string? value) =>
        value is { Length: > HtmlSnippetLimit } ? value[..HtmlSnippetLimit] : value;

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts.Values)
        {
            try
            {
                await context.CloseAsync();
            }
            catch (PlaywrightException exception)
            {
                _logger.LogDebug(exception, "Closing a browser context failed");
            }
        }

        _contexts.Clear();

        await _proxy.DisposeAsync();
    }
}
