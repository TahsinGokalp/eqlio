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

    /// <summary>
    /// Covers password fields, and fields holding one of the given secret values, with opaque boxes, so a screenshot
    /// never shows them. The boxes are placed in page coordinates and removed with the frames.
    /// </summary>
    private const string Mask = """
        secrets => {
          let count = 0;
          for (const field of document.querySelectorAll('input, textarea')) {
            const value = typeof field.value === 'string' ? field.value : '';
            const secret = (field.type || '').toLowerCase() === 'password' ||
              secrets.some(s => s && value.includes(s));
            if (!secret) continue;
            const rect = field.getBoundingClientRect();
            if (rect.width < 1 || rect.height < 1) continue;
            const box = document.createElement('div');
            box.setAttribute('data-eqlio-frame', '');
            box.setAttribute('aria-hidden', 'true');
            const style = {
              all: 'initial', position: 'absolute', display: 'block', 'box-sizing': 'border-box',
              left: (rect.left + window.scrollX - 2) + 'px', top: (rect.top + window.scrollY - 2) + 'px',
              width: (rect.width + 4) + 'px', height: (rect.height + 4) + 'px', background: '#000000',
              'z-index': '2147483647', 'pointer-events': 'none', margin: '0', padding: '0', transform: 'none',
            };
            for (const [name, v] of Object.entries(style)) box.style.setProperty(name, v, 'important');
            document.documentElement.appendChild(box);
            count++;
          }
          return count;
        }
        """;

    private const string ViewportArea = """
        () => ({
          x: window.scrollX, y: window.scrollY,
          width: document.documentElement.clientWidth || window.innerWidth,
          height: document.documentElement.clientHeight || window.innerHeight,
        })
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
    private readonly IReadOnlyList<string>? _secrets;

    /// <param name="secrets">
    /// In a user flow, the secret values typed so far: password fields and fields holding one of them are masked in
    /// every screenshot. Null for pages opened by address, where nothing was typed.
    /// </param>
    public EvidenceCamera(IPage page, ScanViewport viewport, ScannerOptions options, ILogger logger, IReadOnlyList<string>? secrets = null)
    {
        _secrets = secrets;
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
                await MaskAsync();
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

    /// <summary>
    /// A screenshot of the whole page, cut at <see cref="ScannerOptions.FullPageMaxHeight"/>, with its size in CSS
    /// pixels; null when it cannot be taken. The keyboard walk draws its stops on it.
    /// </summary>
    internal async Task<Keyboard.KeyboardWalker.ScreenshotInfo?> CaptureWholePageAsync()
    {
        var session = await _page.Context.NewCDPSessionAsync(_page);
        try
        {
            var image = await CaptureFullPageAsync(session);
            return image is null || _lastPageSize is not { } size ? null : new(image, size.Width, size.Height);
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
    }

    private (int Width, int Height)? _lastPageSize;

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
            _lastPageSize = ((int)Math.Round(clip.Width), (int)Math.Round(clip.Height));
            await MaskAsync();
            try
            {
                return await CaptureLimitedAsync(session, clip, beyondViewport: true);
            }
            finally
            {
                await _page.EvaluateAsync(RemoveFrames);
            }
        }
        catch (PlaywrightException exception) when (!_page.IsClosed)
        {
            _logger.LogDebug(exception, "Full-page screenshot failed");
            return null;
        }
    }

    /// <summary>
    /// A screenshot of what the viewport shows now, with password fields and secrets masked; null when it cannot be
    /// taken. Used when a step of a user flow fails.
    /// </summary>
    public async Task<byte[]?> CaptureViewportAsync()
    {
        try
        {
            var session = await _page.Context.NewCDPSessionAsync(_page);
            try
            {
                var area = await _page.EvaluateAsync<JsonElement>(ViewportArea);
                var clip = new Clip(
                    area.GetProperty("x").GetDouble(),
                    area.GetProperty("y").GetDouble(),
                    area.GetProperty("width").GetDouble(),
                    area.GetProperty("height").GetDouble());
                await MaskAsync();
                try
                {
                    return await CaptureLimitedAsync(session, clip, beyondViewport: false);
                }
                finally
                {
                    await _page.EvaluateAsync(RemoveFrames);
                }
            }
            finally
            {
                await session.DetachAsync();
            }
        }
        catch (PlaywrightException exception) when (!_page.IsClosed)
        {
            _logger.LogDebug(exception, "Screenshot of the viewport failed");
            return null;
        }
    }

    /// <summary>Masks password fields and secrets before a screenshot of a user flow's page.</summary>
    private async Task MaskAsync()
    {
        if (_secrets is not null)
        {
            await _page.EvaluateAsync<int>(Mask, _secrets.ToArray());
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
