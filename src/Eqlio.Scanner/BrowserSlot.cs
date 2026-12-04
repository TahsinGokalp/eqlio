using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Network;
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

    private const string CollectLinks =
        "limit => Array.from(document.querySelectorAll('a[href], area[href]'), a => a.href).slice(0, limit)";

    private readonly ScanTargetPolicy _policy;
    private readonly FilteringProxy _proxy;
    private readonly Func<ScanViewport, Task<IBrowserContext>> _openContext;
    private readonly Dictionary<string, IBrowserContext> _contexts = new(StringComparer.Ordinal);
    private readonly ScannerOptions _options;
    private readonly ILogger _logger;

    internal BrowserSlot(
        ScanTargetPolicy policy,
        ScannerOptions options,
        FilteringProxy proxy,
        Func<ScanViewport, Task<IBrowserContext>> openContext,
        ILogger logger)
    {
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
    public async Task<PageVisit> VisitAsync(
        Uri url,
        ScanViewport viewport,
        IReadOnlyList<string> ruleIds,
        Func<Uri, (ScanPageReason Reason, ScanProblem Problem)?> checkFinalUrl,
        bool fullPage,
        CancellationToken cancellationToken)
    {
        // Checked here first for a clear message; the proxy repeats the check on every connection.
        var decision = await _policy.CheckUrlAsync(url.AbsoluteUri, cancellationToken);
        if (!decision.Allowed)
        {
            return PageVisit.Failed(ScanPageReason.Blocked, decision.Problem!);
        }

        if (!_contexts.TryGetValue(viewport.Name, out var context))
        {
            context = await _openContext(viewport);
            _contexts[viewport.Name] = context;
        }

        PagesVisited++;
        var page = await context.NewPageAsync();
        try
        {
            await using var cancel = cancellationToken.Register(() => _ = page.CloseAsync());
            return await VisitAsync(page, url, viewport, ruleIds, checkFinalUrl, fullPage, cancellationToken);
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

        if (final is not null && checkFinalUrl(final) is { } skip)
        {
            return PageVisit.Skipped(skip.Reason, skip.Problem, status, finalUrl);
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

        var title = await page.TitleAsync();
        var links = await page.EvaluateAsync<string[]>(CollectLinks, LinkLimit) ?? [];

        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "rule", Values = [.. ruleIds] },
            // The full path of each element, which stays the same across pages; the selector is only unique on one.
            Ancestry = true,
        });

        var issues = new List<ScanIssue>();
        AddIssues(issues, result.Violations, ScanIssueKind.Violation, viewport);
        AddIssues(issues, result.Incomplete, ScanIssueKind.NeedsReview, viewport);

        var camera = new EvidenceCamera(page, viewport, _options, _logger);
        var (screenshots, wholePage) = await camera.CaptureAsync(issues, fullPage, cancellationToken);

        return new PageVisit(
            ScanPageStatus.Completed,
            HttpStatus: status,
            FinalUrl: finalUrl,
            Title: title,
            EngineVersion: result.TestEngine?.Version,
            Issues: issues,
            Links: links,
            Screenshots: screenshots,
            FullPageScreenshot: wholePage);
    }

    private static void AddIssues(List<ScanIssue> issues, AxeResultItem[]? items, ScanIssueKind kind, ScanViewport viewport)
    {
        foreach (var item in items ?? [])
        {
            foreach (var node in item.Nodes ?? [])
            {
                var html = Truncate(node.Html);
                var (fingerprint, signature) = IssueFingerprint.Compute(
                    item.Id, node.Ancestry?.ToString() ?? node.Target?.ToString(), html);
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
