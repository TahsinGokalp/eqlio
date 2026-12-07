using System.Diagnostics;
using System.Text.Json;
using Eqlio.Core.Issues;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner.Layout;

/// <summary>
/// What the layout checks found: their findings as issues, and a framed screenshot of each one's element taken while
/// the page was changed (narrowed, zoomed or re-spaced), which is shown as the "after" screenshot.
/// </summary>
public sealed record LayoutResult(IReadOnlyList<ScanIssue> Issues, IReadOnlyDictionary<ScanIssue, byte[]> After, int DurationMs);

/// <summary>
/// Checks a loaded page the way people who zoom, narrow the window or widen the text spacing see it, and measures its
/// controls (<see cref="LayoutRules"/>). Each change is undone before the next one, and the page is left as it was.
/// What each finding means and how certain it is: <c>docs/layout-checks.md</c>.
/// </summary>
internal sealed class LayoutChecker
{
    /// <summary>The width of the reflow check, in CSS pixels (1.4.10).</summary>
    internal const int ReflowWidth = 320;

    /// <summary>Most findings of one rule per page.</summary>
    private const int FindingsPerRule = 50;

    /// <summary>Most elements looked at per page, and most pieces of text measured.</summary>
    private const int ElementLimit = 8000;

    private const int TextLimit = 5000;

    /// <summary>Time a page gets to lay itself out again after its viewport changed (resize handlers, transitions).</summary>
    private const int ResizeSettleMs = 400;

    private const string Settle = "() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyDictionary<string, EngineRuleInfo> Rules =
        LayoutRules.Rules.ToDictionary(rule => rule.Id, StringComparer.Ordinal);

    private readonly IPage _page;
    private readonly ScanViewport _viewport;
    private readonly ScannerOptions _options;
    private readonly IReadOnlySet<string> _rules;
    private readonly ILogger _logger;
    private readonly string _key = "__eqlioLayout" + Guid.NewGuid().ToString("N");
    private readonly List<ScanIssue> _issues = [];
    private readonly Dictionary<ScanIssue, byte[]> _after = new(ReferenceEqualityComparer.Instance);

    /// <param name="rules">The layout rules the scan runs; the others are not checked.</param>
    public LayoutChecker(IPage page, ScanViewport viewport, ScannerOptions options, IReadOnlySet<string> rules, ILogger logger)
    {
        _page = page;
        _viewport = viewport;
        _options = options;
        _rules = rules;
        _logger = logger;
    }

    /// <summary>
    /// Runs the checks; null when the page could not be checked at all, which leaves its scan as it is.
    /// </summary>
    /// <param name="judgedTargets">
    /// The elements the rule engine's <c>target-size</c> rule judged (as its selectors), failed, passed or undecided:
    /// they are left to it, so a target is never counted twice.
    /// </param>
    public async Task<LayoutResult?> CheckAsync(IReadOnlyList<string> judgedTargets, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        var size = _page.ViewportSize ?? new PageViewportSizeResult { Width = _viewport.Width, Height = _viewport.Height };
        try
        {
            if (!await _page.EvaluateAsync<bool>(LayoutScript.Install, new
                {
                    key = _key, selectorLimit = KeyboardWalk.SelectorLimit, elementLimit = ElementLimit, textLimit = TextLimit,
                }))
            {
                return null;
            }

            if (_rules.Contains(LayoutRules.TargetSize))
            {
                var targets = await CallAsync<Found[]>("targets", judgedTargets.ToArray(), FindingsPerRule, 24, true);
                Add(LayoutRules.TargetSize, targets);
            }

            // The rule engine has no rule for 2.5.5, so every target is measured.
            if (_rules.Contains(LayoutRules.TargetSizeEnhanced))
            {
                var targets = await CallAsync<Found[]>("targets", Array.Empty<string>(), FindingsPerRule, 44, false);
                Add(LayoutRules.TargetSizeEnhanced, targets);
            }

            if (_rules.Contains(LayoutRules.TextSpacing))
            {
                await ChangedAsync(
                    LayoutRules.TextSpacing,
                    () => CallAsync<bool>("spacing", true),
                    () => CallAsync<bool>("spacing", false),
                    settleMs: 0,
                    cancellationToken);
            }

            // 200 % zoom is half the viewport in CSS pixels. Below the reflow width that is the reflow check's job.
            if (_rules.Contains(LayoutRules.ResizeText) && size.Width / 2 >= ReflowWidth)
            {
                await ChangedAsync(
                    LayoutRules.ResizeText,
                    () => _page.SetViewportSizeAsync(size.Width / 2, Math.Max(size.Height / 2, 1)),
                    () => _page.SetViewportSizeAsync(size.Width, size.Height),
                    ResizeSettleMs,
                    cancellationToken);
            }

            if (_rules.Contains(LayoutRules.Reflow) && size.Width > ReflowWidth)
            {
                await ChangedAsync(
                    LayoutRules.Reflow,
                    () => _page.SetViewportSizeAsync(ReflowWidth, size.Height),
                    () => _page.SetViewportSizeAsync(size.Width, size.Height),
                    ResizeSettleMs,
                    cancellationToken,
                    async () =>
                    {
                        var reflow = await CallAsync<ReflowInfo>("reflow", FindingsPerRule);
                        _logger.LogDebug(
                            "Reflow of {Url} at {Width} px: {ScrollWidth} px wide, {Exempted} exempted",
                            _page.Url, reflow.Width, reflow.ScrollWidth, reflow.Exempted);
                        return reflow.Found;
                    });
            }

            return new LayoutResult(_issues, _after, (int)clock.ElapsedMilliseconds);
        }
        catch (Exception exception) when (exception is PlaywrightException or JsonException && !_page.IsClosed)
        {
            _logger.LogDebug(exception, "The layout checks of {Url} failed", _page.Url);
            await RestoreAsync(size);
            return _issues.Count > 0 ? new LayoutResult(_issues, _after, (int)clock.ElapsedMilliseconds) : null;
        }
    }

    /// <summary>
    /// Measures the text, changes the page, finds what the change broke (and what <paramref name="more"/> finds),
    /// screenshots it while the change holds, and undoes the change.
    /// </summary>
    private async Task ChangedAsync(
        string ruleId,
        Func<Task> change,
        Func<Task> undo,
        int settleMs,
        CancellationToken cancellationToken,
        Func<Task<Found[]>>? more = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await CallAsync<int>("snapshot");
        await change();
        var added = new List<ScanIssue>();
        try
        {
            await SettleAsync(settleMs);
            if (more is not null)
            {
                added.AddRange(Add(ruleId, await more()));
            }

            added.AddRange(Add(ruleId, await CallAsync<Found[]>("compare", FindingsPerRule)));
            if (added.Count > 0)
            {
                var camera = new EvidenceCamera(_page, _viewport, _options, _logger);
                var (shots, _) = await camera.CaptureAsync(added, fullPage: false, cancellationToken);
                foreach (var (issue, image) in shots)
                {
                    _after[issue] = image;
                }

                await _page.EvaluateAsync("() => window.scrollTo(0, 0)");
            }
        }
        finally
        {
            await undo();
            await SettleAsync(settleMs);
        }
    }

    private async Task SettleAsync(int ms)
    {
        await _page.EvaluateAsync(Settle);
        if (ms > 0)
        {
            await Task.Delay(ms);
            await _page.EvaluateAsync(Settle);
        }
    }

    private async Task RestoreAsync(PageViewportSizeResult size)
    {
        try
        {
            await _page.SetViewportSizeAsync(size.Width, size.Height);
            await _page.EvaluateAsync($"() => window['{_key}'] && window['{_key}'].spacing(false)");
        }
        catch (PlaywrightException)
        {
            // The page is gone or broken; the scan reads what it got.
        }
    }

    /// <summary>Turns what the page reported into findings of <paramref name="ruleId"/>, at most one per element.</summary>
    private List<ScanIssue> Add(string ruleId, IEnumerable<Found> found)
    {
        var added = new List<ScanIssue>();
        var rule = Rules[ruleId];
        foreach (var item in found)
        {
            if (_issues.Count(issue => issue.RuleId == ruleId) >= FindingsPerRule ||
                _issues.Any(issue => issue.RuleId == ruleId && issue.Selector == item.Selector))
            {
                continue;
            }

            var (fingerprint, signature) = IssueFingerprint.Compute(ruleId, item.Path, item.Html);
            var issue = new ScanIssue
            {
                Fingerprint = fingerprint,
                Signature = signature,
                Kind = item.Kind == "fail" ? ScanIssueKind.Violation : ScanIssueKind.NeedsReview,
                RuleId = ruleId,
                Impact = rule.Impact ?? "serious",
                Help = rule.Help,
                Description = rule.Description,
                Viewports = [_viewport.Name],
                Selector = item.Selector,
                Html = item.Html,
            };
            _issues.Add(issue);
            added.Add(issue);
            _logger.LogDebug("{Rule} {Kind} {What} {Selector}", ruleId, item.Kind, item.What, item.Selector);
        }

        return added;
    }

    private async Task<T> CallAsync<T>(string method, params object[] arguments)
    {
        var result = await _page.EvaluateAsync<JsonElement>(
            "([key, method, args]) => window[key][method](...args)",
            new object[] { _key, method, arguments });
        return result.Deserialize<T>(JsonOptions)!;
    }

    /// <summary>An element the page reported: <c>fail</c> or <c>review</c>, and what was seen.</summary>
    private sealed record Found(string Selector, string Path, string Html, string Kind, string What);

    private sealed record ReflowInfo(int Width, int ScrollWidth, int Exempted, Found[] Found);
}
