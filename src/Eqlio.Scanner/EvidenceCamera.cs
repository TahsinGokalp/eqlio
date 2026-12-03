using System.Diagnostics;
using System.Text.Json;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>
/// Takes WebP screenshots of a checked page: each failing element framed and cropped with its surroundings, and
/// optionally the whole page. Runs after the rule engine, so the frame it draws does not affect the results.
/// </summary>
/// <remarks>
/// Screenshots are taken through the Chrome DevTools Protocol, which encodes WebP in the browser, so no image
/// library is needed. They are in CSS pixels, so a phone's pixel ratio does not double their size.
/// </remarks>
internal sealed class EvidenceCamera
{
    /// <summary>Space shown around an element, in CSS pixels.</summary>
    private const int Margin = 96;

    private const int LowerQuality = 40;

    /// <summary>Time all screenshots of one page and viewport may take; the remaining elements are skipped.</summary>
    private static readonly TimeSpan PageBudget = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Finds the element, scrolls it to the middle of the viewport and frames it with an overlay fixed to the
    /// viewport (so it stays on the element even if the element is fixed or sticky). Returns the area to capture in
    /// page coordinates, or why there is nothing to capture.
    /// </summary>
    private const string Frame = """
        ([selector, margin]) => {
          let element = null;
          try { element = document.querySelector(selector); } catch { }
          if (!element) return { state: 'notFound' };
          const visible = typeof element.checkVisibility !== 'function' ||
            element.checkVisibility({ opacityProperty: true, visibilityProperty: true });
          let rect = element.getBoundingClientRect();
          if (!visible) return { state: 'hidden' };
          if (rect.width < 1 || rect.height < 1) return { state: 'zeroSize' };
          element.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
          rect = element.getBoundingClientRect();
          const width = document.documentElement.clientWidth || window.innerWidth;
          const height = document.documentElement.clientHeight || window.innerHeight;
          const left = Math.max(0, rect.left), top = Math.max(0, rect.top);
          const right = Math.min(width, rect.right), bottom = Math.min(height, rect.bottom);
          if (right - left < 1 || bottom - top < 1) return { state: 'hidden' };
          const frame = document.createElement('div');
          frame.setAttribute('data-eqlio-frame', '');
          frame.setAttribute('aria-hidden', 'true');
          const style = {
            all: 'initial', position: 'fixed', display: 'block', 'box-sizing': 'border-box',
            left: (rect.left - 5) + 'px', top: (rect.top - 5) + 'px',
            width: (rect.width + 10) + 'px', height: (rect.height + 10) + 'px',
            border: '3px solid #d1006a', outline: '2px solid #ffffff', 'box-shadow': '0 0 0 4px #1a1a1a',
            'z-index': '2147483647', 'pointer-events': 'none', margin: '0', padding: '0', transform: 'none',
          };
          for (const [name, value] of Object.entries(style)) frame.style.setProperty(name, value, 'important');
          document.documentElement.appendChild(frame);
          const x = Math.max(0, Math.floor(rect.left - margin));
          const y = Math.max(0, Math.floor(rect.top - margin));
          const clipWidth = Math.min(width, Math.ceil(rect.right + margin)) - x;
          const clipHeight = Math.min(height, Math.ceil(rect.bottom + margin)) - y;
          return {
            state: 'ok',
            x: x + window.scrollX, y: y + window.scrollY, width: clipWidth, height: clipHeight,
          };
        }
        """;

    private const string RemoveFrames = "() => document.querySelectorAll('[data-eqlio-frame]').forEach(frame => frame.remove())";

    private const string PageSize = """
        () => {
          window.scrollTo(0, 0);
          const root = document.documentElement, body = document.body;
          return {
            width: root.clientWidth || window.innerWidth,
            height: Math.max(root.scrollHeight, body ? body.scrollHeight : 0, window.innerHeight),
          };
        }
        """;

    private readonly IPage _page;
    private readonly ScanViewport _viewport;
    private readonly ScannerOptions _options;
    private readonly ILogger _logger;

    public EvidenceCamera(IPage page, ScanViewport viewport, ScannerOptions options, ILogger logger)
    {
        _page = page;
        _viewport = viewport;
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// Screenshots the elements of <paramref name="issues"/>, at most <see cref="ScannerOptions.ScreenshotsPerRule"/>
    /// per rule. Issues left without one get <see cref="ScanIssue.ScreenshotSkip"/> set.
    /// </summary>
    public async Task<(Dictionary<ScanIssue, byte[]> Elements, byte[]? FullPage)> CaptureAsync(
        IReadOnlyList<ScanIssue> issues, bool fullPage, CancellationToken cancellationToken)
    {
        var shots = new Dictionary<ScanIssue, byte[]>();
        byte[]? whole = null;
        if (issues.Count == 0 && !fullPage)
        {
            return (shots, whole);
        }

        var session = await _page.Context.NewCDPSessionAsync(_page);
        try
        {
            var perRule = new Dictionary<string, int>(StringComparer.Ordinal);
            var clock = Stopwatch.StartNew();

            // Failures first, so the limit spends screenshots on them before undecided results.
            foreach (var issue in issues.OrderBy(issue => issue.Kind == ScanIssueKind.Violation ? 0 : 1))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var taken = perRule.GetValueOrDefault(issue.RuleId);
                if (taken >= _options.ScreenshotsPerRule || clock.Elapsed > PageBudget || issue.Selector is null)
                {
                    issue.ScreenshotSkip = issue.Selector is null ? ScreenshotSkip.NotFound : ScreenshotSkip.Limit;
                    continue;
                }

                var (image, skip) = await CaptureElementAsync(session, issue.Selector);
                if (image is null)
                {
                    issue.ScreenshotSkip = skip;
                    continue;
                }

                shots[issue] = image;
                perRule[issue.RuleId] = taken + 1;
            }

            if (fullPage)
            {
                whole = await CaptureFullPageAsync(session);
            }
        }
        finally
        {
            try
            {
                await session.DetachAsync();
            }
            catch (PlaywrightException)
            {
                // The page is gone already.
            }
        }

        return (shots, whole);
    }

    private async Task<(byte[]? Image, ScreenshotSkip? Skip)> CaptureElementAsync(ICDPSession session, string selector)
    {
        try
        {
            var frame = await _page.EvaluateAsync<JsonElement>(Frame, new object[] { selector, Margin });
            switch (frame.GetProperty("state").GetString())
            {
                case "notFound":
                    return (null, ScreenshotSkip.NotFound);
                case "hidden":
                    return (null, ScreenshotSkip.Hidden);
                case "zeroSize":
                    return (null, ScreenshotSkip.ZeroSize);
            }

            try
            {
                var clip = new Clip(
                    frame.GetProperty("x").GetDouble(),
                    frame.GetProperty("y").GetDouble(),
                    frame.GetProperty("width").GetDouble(),
                    frame.GetProperty("height").GetDouble());
                var image = await CaptureLimitedAsync(session, clip, beyondViewport: false);
                return image is null ? (null, ScreenshotSkip.TooLarge) : (image, null);
            }
            finally
            {
                await _page.EvaluateAsync(RemoveFrames);
            }
        }
        catch (PlaywrightException exception) when (!_page.IsClosed)
        {
            _logger.LogDebug(exception, "Screenshot of {Selector} failed", selector);
            return (null, ScreenshotSkip.Failed);
        }
    }

    private async Task<byte[]?> CaptureFullPageAsync(ICDPSession session)
    {
        try
        {
            var size = await _page.EvaluateAsync<JsonElement>(PageSize);
            var clip = new Clip(
                0,
                0,
                size.GetProperty("width").GetDouble(),
                Math.Min(size.GetProperty("height").GetDouble(), _options.FullPageMaxHeight));
            return await CaptureLimitedAsync(session, clip, beyondViewport: true);
        }
        catch (PlaywrightException exception) when (!_page.IsClosed)
        {
            _logger.LogDebug(exception, "Full-page screenshot failed");
            return null;
        }
    }

    /// <summary>Captures at the configured quality, then once at a lower one; null if the file is still too large.</summary>
    private async Task<byte[]?> CaptureLimitedAsync(ICDPSession session, Clip clip, bool beyondViewport)
    {
        foreach (var quality in new[] { _options.ScreenshotQuality, Math.Min(_options.ScreenshotQuality, LowerQuality) }.Distinct())
        {
            var image = await CaptureAsync(session, clip, quality, beyondViewport);
            if (image.Length <= _options.ScreenshotMaxBytes)
            {
                return image;
            }
        }

        return null;
    }

    private async Task<byte[]> CaptureAsync(ICDPSession session, Clip clip, int quality, bool beyondViewport)
    {
        var result = await session.SendAsync("Page.captureScreenshot", new Dictionary<string, object>
        {
            ["format"] = "webp",
            ["quality"] = quality,
            ["captureBeyondViewport"] = beyondViewport,
            ["clip"] = new Dictionary<string, object>
            {
                ["x"] = clip.X,
                ["y"] = clip.Y,
                ["width"] = clip.Width,
                ["height"] = clip.Height,
                // A clip is captured in CSS pixels at this scale, whatever the device's pixel ratio.
                ["scale"] = 1,
            },
        });

        var data = result?.GetProperty("data").GetString() ?? throw new PlaywrightException("No screenshot data.");
        return Convert.FromBase64String(data);
    }

    private readonly record struct Clip(double X, double Y, double Width, double Height);
}
