using System.Diagnostics;
using System.Text.Json;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Issues;
using Eqlio.Core.Projects;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Keyboard;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner.Modes;

/// <summary>
/// The extra modes a scan checks its pages in, and the rules it runs in them.
/// </summary>
/// <param name="Modes">Extra modes in check order (<see cref="ProjectRules.ExtraModes"/>).</param>
/// <param name="ContrastRules">The rule engine's contrast rules the scan runs, checked again in the dark mode.</param>
/// <param name="Rules">
/// Eqlio's mode rules the scan runs (<see cref="ModeRules"/>), and <see cref="KeyboardRules.FocusVisible"/> when the
/// keyboard checks run, which the forced colours mode repeats.
/// </param>
public sealed record ModePlan(IReadOnlyList<string> Modes, IReadOnlyList<string> ContrastRules, IReadOnlySet<string> Rules)
{
    public bool IsEmpty => Modes.Count == 0;
}

/// <summary>
/// What the mode checks found: findings only seen in a mode, with a screenshot each taken while the mode held; the
/// modes skipped because the page looked the same in them; and how long each mode took.
/// </summary>
public sealed record ModeResult(
    IReadOnlyList<ScanIssue> Issues,
    IReadOnlyDictionary<ScanIssue, byte[]> Screenshots,
    IReadOnlyList<string> Skipped,
    IReadOnlyDictionary<string, int> DurationsMs);

/// <summary>
/// Checks a loaded page again with a dark colour scheme, with reduced motion and with forced colours, by emulating the
/// media features in the browser without loading the page again (<c>docs/display-modes.md</c>). A finding of the same
/// rule on the same element as one already found is not added again: the mode is added to that finding's list.
/// The page is left in the default mode.
/// </summary>
internal sealed class ModeChecker
{
    /// <summary>Most findings of one rule per page and mode.</summary>
    private const int FindingsPerRule = 50;

    private const int ElementLimit = 8000;

    /// <summary>Time a page gets after a media feature changed, for its scripts that listen to the change.</summary>
    private const int SettleMs = 150;

    /// <summary>Time between the two looks for content that moves by itself.</summary>
    private const int MotionWatchMs = 1500;

    /// <summary>Most small pictures screenshotted per page to see whether forced colours wipe them out.</summary>
    private const int IconLimit = 16;

    /// <summary>Most elements focused per page to see whether forced colours hide their focus.</summary>
    private const int FocusLimit = 40;

    /// <summary>Space around an element compared with and without focus, in CSS pixels.</summary>
    private const int FocusMargin = 8;

    private const string Settle = "() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyDictionary<string, EngineRuleInfo> Rules =
        ModeRules.Rules.ToDictionary(rule => rule.Id, StringComparer.Ordinal);

    private readonly IPage _page;
    private readonly ScanViewport _viewport;
    private readonly ScannerOptions _options;
    private readonly ModePlan _plan;
    private readonly ILogger _logger;
    private readonly string _key = "__eqlioModes" + Guid.NewGuid().ToString("N");
    private readonly List<ScanIssue> _added = [];
    private readonly Dictionary<ScanIssue, byte[]> _screenshots = new(ReferenceEqualityComparer.Instance);
    private readonly List<string> _skipped = [];
    private readonly Dictionary<string, int> _durations = new(StringComparer.Ordinal);

    public ModeChecker(IPage page, ScanViewport viewport, ScannerOptions options, ModePlan plan, ILogger logger)
    {
        _page = page;
        _viewport = viewport;
        _options = options;
        _plan = plan;
        _logger = logger;
    }

    /// <summary>Runs the checks of every mode in the plan, one after the other.</summary>
    /// <param name="found">The page's findings in the default mode; a mode adds itself to those it finds again.</param>
    public async Task<ModeResult> CheckAsync(IReadOnlyList<ScanIssue> found, CancellationToken cancellationToken)
    {
        try
        {
            if (!await _page.EvaluateAsync<bool>(ModeScript.Install, new
                {
                    key = _key, selectorLimit = KeyboardWalk.SelectorLimit, elementLimit = ElementLimit,
                }))
            {
                return Result();
            }

            foreach (var mode in _plan.Modes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var clock = Stopwatch.StartNew();
                try
                {
                    var issues = mode switch
                    {
                        ProjectRules.DarkMode => await DarkAsync(),
                        ProjectRules.ReducedMotionMode => await ReducedMotionAsync(),
                        ProjectRules.ForcedColorsMode => await ForcedColorsAsync(cancellationToken),
                        _ => [],
                    };
                    await KeepAsync(found, mode, issues, cancellationToken);
                }
                catch (Exception exception) when (exception is PlaywrightException or JsonException && !_page.IsClosed)
                {
                    _logger.LogDebug(exception, "The {Mode} mode checks of {Url} failed", mode, _page.Url);
                }
                finally
                {
                    await ResetAsync();
                    _durations[mode] = (int)clock.ElapsedMilliseconds;
                }
            }
        }
        catch (PlaywrightException exception) when (!_page.IsClosed)
        {
            _logger.LogDebug(exception, "The mode checks of {Url} failed", _page.Url);
        }

        return Result();
    }

    private ModeResult Result() => new(_added, _screenshots, _skipped, _durations);

    /// <summary>
    /// With a dark colour scheme: if the page's colours stay the same, it has no dark scheme and the mode is skipped;
    /// otherwise the rule engine's contrast rules run again.
    /// </summary>
    private async Task<List<ScanIssue>> DarkAsync()
    {
        var light = await CallAsync<string>("signature");
        await EmulateAsync(new PageEmulateMediaOptions { ColorScheme = ColorScheme.Dark });
        var dark = await CallAsync<string>("signature");
        if (light == dark)
        {
            _skipped.Add(ProjectRules.DarkMode);
            return [];
        }

        if (_plan.ContrastRules.Count == 0)
        {
            return [];
        }

        var result = await _page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "rule", Values = [.. _plan.ContrastRules] },
            Ancestry = true,
        });
        var issues = new List<ScanIssue>();
        BrowserSlot.AddIssues(issues, result.Violations, ScanIssueKind.Violation, _viewport);
        BrowserSlot.AddIssues(issues, result.Incomplete, ScanIssueKind.NeedsReview, _viewport);
        return issues;
    }

    /// <summary>
    /// With reduced motion asked for: animations that still run forever or for more than five seconds, and content
    /// that moves or fades by itself over a moment and a half. All of it is left for review: a pause control meets
    /// 2.2.2 even when the preference is ignored.
    /// </summary>
    private async Task<List<ScanIssue>> ReducedMotionAsync()
    {
        if (!_plan.Rules.Contains(ModeRules.ReducedMotion))
        {
            return [];
        }

        await EmulateAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        var running = await CallAsync<Found[]>("animations", FindingsPerRule);
        await CallAsync<int>("positions");
        await Task.Delay(MotionWatchMs);
        var moving = await CallAsync<Found[]>("moved", FindingsPerRule, running.Select(f => f.Selector).ToArray());
        return Issues(ModeRules.ReducedMotion, [.. running, .. moving]);
    }

    /// <summary>
    /// With forced colours: controls whose edge only a background or a shadow drew, small pictures that become one
    /// flat colour, and, with the keyboard checks, focus that can no longer be seen. All of it is left for review.
    /// </summary>
    private async Task<List<ScanIssue>> ForcedColorsAsync(CancellationToken cancellationToken)
    {
        var issues = new List<ScanIssue>();
        var visibility = _plan.Rules.Contains(ModeRules.ForcedColorsVisibility);
        var icons = visibility ? await CallAsync<Icon[]>("icons", IconLimit) : [];
        var shown = new List<Icon>();
        foreach (var icon in icons)
        {
            if (await IconPixelsAsync(icon) is { } pixels && !Flat(pixels))
            {
                shown.Add(icon);
            }
        }

        if (visibility)
        {
            await CallAsync<int>("controls", FindingsPerRule);
        }

        await EmulateAsync(new PageEmulateMediaOptions { ForcedColors = ForcedColors.Active });
        if (visibility)
        {
            var lost = new List<Found>(await CallAsync<Found[]>("boundaries", FindingsPerRule));
            foreach (var icon in shown)
            {
                if (await IconPixelsAsync(icon) is { } pixels && Flat(pixels))
                {
                    lost.Add(new Found(icon.Selector, icon.Path, icon.Html, "icon"));
                }
            }

            issues.AddRange(Issues(ModeRules.ForcedColorsVisibility, lost));
        }

        if (_plan.Rules.Contains(KeyboardRules.FocusVisible))
        {
            issues.AddRange(await HiddenFocusAsync(cancellationToken));
        }

        return issues;
    }

    /// <summary>
    /// Focus that cannot be seen with forced colours: each element reached with Tab is screenshotted with a margin
    /// around it, without and with focus, and the two are compared. Findings of
    /// <see cref="KeyboardRules.FocusVisible"/>, left for review.
    /// </summary>
    private async Task<List<ScanIssue>> HiddenFocusAsync(CancellationToken cancellationToken)
    {
        var hidden = new List<Found>();
        // A key press first, so the browser shows focus as it does for keyboard users (:focus-visible).
        await _page.Keyboard.PressAsync("Shift");
        foreach (var element in await CallAsync<Found[]>("focusables", FocusLimit))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var focused = await CallAsync<Box?>("place", element.Selector, true);
            if (focused is null)
            {
                continue;
            }

            await _page.EvaluateAsync(Settle);
            var with = await ShotAsync(focused, FocusMargin);
            var unfocused = await CallAsync<Box?>("place", element.Selector, false);
            await _page.EvaluateAsync(Settle);
            var without = unfocused is null ? null : await ShotAsync(unfocused, FocusMargin);
            if (with is not null && without is not null && PngPixels.ChangedPixels(with, without) == 0)
            {
                hidden.Add(element);
            }
        }

        await _page.EvaluateAsync("() => { document.activeElement?.blur?.(); window.scrollTo(0, 0); }");
        var rule = KeyboardRules.Rules.First(r => r.Id == KeyboardRules.FocusVisible);
        return
        [
            .. hidden.Take(FindingsPerRule).Select(item =>
            {
                var (fingerprint, signature) = IssueFingerprint.Compute(rule.Id, item.Path, item.Html);
                return new ScanIssue
                {
                    Fingerprint = fingerprint,
                    Signature = signature,
                    Kind = ScanIssueKind.NeedsReview,
                    RuleId = rule.Id,
                    Impact = rule.Impact ?? "serious",
                    Help = rule.Help,
                    Description = rule.Description,
                    Viewports = [_viewport.Name],
                    Selector = item.Selector,
                    Html = item.Html,
                };
            }),
        ];
    }

    /// <summary>
    /// Adds the mode to the findings already made for the same rule and element; the rest become findings of their
    /// own, screenshotted while the mode still holds.
    /// </summary>
    private async Task KeepAsync(IReadOnlyList<ScanIssue> found, string mode, List<ScanIssue> issues, CancellationToken cancellationToken)
    {
        var fresh = new List<ScanIssue>();
        foreach (var issue in issues)
        {
            var known = found.Concat(_added).FirstOrDefault(other => other.RuleId == issue.RuleId && other.Selector == issue.Selector);
            if (known is not null)
            {
                if (!known.Modes.Contains(mode))
                {
                    known.Modes = [.. ProjectRules.OrderModes([.. known.Modes, mode])];
                }

                continue;
            }

            issue.Modes = [mode];
            fresh.Add(issue);
        }

        if (fresh.Count == 0)
        {
            return;
        }

        _added.AddRange(fresh);
        var camera = new EvidenceCamera(_page, _viewport, _options, _logger);
        var (shots, _) = await camera.CaptureAsync(fresh, fullPage: false, cancellationToken);
        foreach (var (issue, image) in shots)
        {
            _screenshots[issue] = image;
        }

        await _page.EvaluateAsync("() => window.scrollTo(0, 0)");
    }

    private List<ScanIssue> Issues(string ruleId, IEnumerable<Found> found)
    {
        var rule = Rules[ruleId];
        var issues = new List<ScanIssue>();
        foreach (var item in found)
        {
            if (issues.Count >= FindingsPerRule || issues.Any(issue => issue.Selector == item.Selector))
            {
                continue;
            }

            var (fingerprint, signature) = IssueFingerprint.Compute(ruleId, item.Path, item.Html);
            issues.Add(new ScanIssue
            {
                Fingerprint = fingerprint,
                Signature = signature,
                Kind = ScanIssueKind.NeedsReview,
                RuleId = ruleId,
                Impact = rule.Impact ?? "moderate",
                Help = rule.Help,
                Description = rule.Description,
                Viewports = [_viewport.Name],
                Selector = item.Selector,
                Html = item.Html,
            });
            _logger.LogDebug("{Rule} {What} {Selector}", ruleId, item.What, item.Selector);
        }

        return issues;
    }

    private async Task<byte[]?> ShotAsync(Box box, int margin)
    {
        var size = _page.ViewportSize;
        var x = Math.Max(0, box.X - margin);
        var y = Math.Max(0, box.Y - margin);
        var right = Math.Min(size?.Width ?? _viewport.Width, box.X + box.Width + margin);
        var bottom = Math.Min(size?.Height ?? _viewport.Height, box.Y + box.Height + margin);
        if (right - x < 1 || bottom - y < 1)
        {
            return null;
        }

        try
        {
            return await _page.ScreenshotAsync(new PageScreenshotOptions
            {
                Type = ScreenshotType.Png,
                Clip = new Clip { X = (float)x, Y = (float)y, Width = (float)(right - x), Height = (float)(bottom - y) },
                Animations = ScreenshotAnimations.Disabled,
                Caret = ScreenshotCaret.Hide,
                Scale = ScreenshotScale.Css,
            });
        }
        catch (PlaywrightException)
        {
            return null;
        }
    }

    private async Task<byte[]?> IconPixelsAsync(Icon icon)
    {
        try
        {
            var box = await _page.EvaluateAsync<JsonElement>(
                """
                selector => {
                  const el = document.querySelector(selector);
                  if (!el) return null;
                  const r = el.getBoundingClientRect();
                  return { x: r.left, y: r.top, width: r.width, height: r.height };
                }
                """, icon.Selector);
            if (box.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var width = (float)box.GetProperty("width").GetDouble();
            var height = (float)box.GetProperty("height").GetDouble();
            if (width < 1 || height < 1)
            {
                return null;
            }

            return await _page.ScreenshotAsync(new PageScreenshotOptions
            {
                Type = ScreenshotType.Png,
                Clip = new Clip { X = (float)box.GetProperty("x").GetDouble(), Y = (float)box.GetProperty("y").GetDouble(), Width = width, Height = height },
                Animations = ScreenshotAnimations.Disabled,
                Scale = ScreenshotScale.Css,
            });
        }
        catch (PlaywrightException)
        {
            return null;
        }
    }

    /// <summary>Whether every pixel of the picture has nearly the same colour: nothing is drawn on it.</summary>
    internal static bool Flat(byte[] png)
    {
        var (_, _, rgba) = PngPixels.Decode(png);
        if (rgba.Length < 4)
        {
            return true;
        }

        for (var i = 4; i < rgba.Length; i += 4)
        {
            if (Math.Abs(rgba[i] - rgba[0]) > 24 || Math.Abs(rgba[i + 1] - rgba[1]) > 24 || Math.Abs(rgba[i + 2] - rgba[2]) > 24)
            {
                return false;
            }
        }

        return true;
    }

    private async Task EmulateAsync(PageEmulateMediaOptions options)
    {
        await _page.EmulateMediaAsync(options);
        await _page.EvaluateAsync(Settle);
        await Task.Delay(SettleMs);
        await _page.EvaluateAsync(Settle);
    }

    /// <summary>Puts the page back in the default mode.</summary>
    private async Task ResetAsync()
    {
        try
        {
            await _page.EmulateMediaAsync(new PageEmulateMediaOptions
            {
                ColorScheme = ColorScheme.Light,
                ReducedMotion = ReducedMotion.NoPreference,
                ForcedColors = ForcedColors.None,
            });
            await _page.EvaluateAsync(Settle);
        }
        catch (PlaywrightException)
        {
            // The page is gone or broken; the scan keeps what it got.
        }
    }

    private async Task<T> CallAsync<T>(string method, params object[] arguments)
    {
        var result = await _page.EvaluateAsync<JsonElement>(
            "([key, method, args]) => window[key][method](...args)",
            new object[] { _key, method, arguments });
        return result.Deserialize<T>(JsonOptions)!;
    }

    /// <summary>An element the page reported, and what was seen.</summary>
    private sealed record Found(string Selector, string Path, string Html, string What);

    private sealed record Box(double X, double Y, double Width, double Height);

    private sealed record Icon(string Selector, string Path, string Html, string What, double X, double Y, double Width, double Height);
}
