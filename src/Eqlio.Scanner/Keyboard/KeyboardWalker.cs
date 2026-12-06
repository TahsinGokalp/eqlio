using System.Diagnostics;
using System.Text.Json;
using Eqlio.Core.Issues;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner.Keyboard;

/// <summary>What a keyboard walk found: the walk, its findings as issues and the page screenshot the stops refer to.</summary>
public sealed record KeyboardResult(KeyboardWalk Walk, IReadOnlyList<ScanIssue> Issues, byte[]? Screenshot);

/// <summary>
/// Presses Tab through a loaded page as a keyboard user would and records every element the focus reaches, then turns
/// what it saw into findings of the keyboard rules (<see cref="KeyboardRules"/>). What each finding means and how
/// certain it is: <c>docs/keyboard-checks.md</c>.
/// </summary>
internal sealed class KeyboardWalker
{
    /// <summary>Space around an element that is compared with and without focus, in CSS pixels.</summary>
    private const int FocusMargin = 8;

    /// <summary>Fewer changed pixels than this is a change a person needs to look at.</summary>
    internal const int FaintPixels = 10;

    /// <summary>Tabs that may stay inside one frame before the walk gives up on the rest of the page.</summary>
    private const int FrameTabLimit = 50;

    /// <summary>Stops among the first ones where a skip link is looked for.</summary>
    internal const int SkipLinkStops = 3;

    /// <summary>Stops before the main content (or on a page without one, stops at all) that ask for a skip link.</summary>
    internal const int StopsBeforeMain = 5;

    internal const int StopsWithoutMain = 10;

    /// <summary>Most findings of one rule per page; the walk data keeps every stop.</summary>
    private const int FindingsPerRule = 50;

    private const int UnreachableLimit = 20;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPage _page;
    private readonly ScanViewport _viewport;
    private readonly ScannerOptions _options;
    private readonly IReadOnlySet<string> _rules;
    private readonly ILogger _logger;
    private readonly string _key = "__eqlioKeyboard" + Guid.NewGuid().ToString("N");

    /// <param name="rules">The keyboard rules the scan runs; findings of other rules are left out.</param>
    public KeyboardWalker(IPage page, ScanViewport viewport, ScannerOptions options, IReadOnlySet<string> rules, ILogger logger)
    {
        _page = page;
        _viewport = viewport;
        _options = options;
        _rules = rules;
        _logger = logger;
    }

    /// <summary>Walks the page; null when the page could not be walked at all, which leaves its scan as it is.</summary>
    public async Task<KeyboardResult?> WalkAsync(CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();
        try
        {
            if (!await _page.EvaluateAsync<bool>(KeyboardScript.Install, new
                {
                    key = _key, textLimit = KeyboardWalk.TextLimit, selectorLimit = KeyboardWalk.SelectorLimit,
                }))
            {
                return null;
            }

            var start = await CallAsync<StartInfo>("start");
            var screenshot = await new EvidenceCamera(_page, _viewport, _options, _logger).CaptureWholePageAsync();
            await CallAsync("reset");

            var session = await _page.Context.NewCDPSessionAsync(_page);
            try
            {
                return await WalkAsync(session, start, screenshot, clock, cancellationToken);
            }
            finally
            {
                try
                {
                    await CallAsync("reset");
                    await session.DetachAsync();
                }
                catch (PlaywrightException)
                {
                    // The page is gone already.
                }
            }
        }
        catch (Exception exception) when (exception is PlaywrightException or JsonException && !_page.IsClosed)
        {
            _logger.LogDebug(exception, "Walking {Url} with the keyboard failed", _page.Url);
            return null;
        }
    }

    private async Task<KeyboardResult> WalkAsync(
        ICDPSession session, StartInfo start, ScreenshotInfo? screenshot, Stopwatch clock, CancellationToken cancellationToken)
    {
        var limit = TimeSpan.FromSeconds(_options.KeyboardSeconds);
        var stops = new List<Stop>();
        var end = KeyboardWalkEnd.Completed;
        int[] trap = [];
        int? previous = null;
        var stuck = 0;
        var frameTabs = 0;
        var emptyTabs = 0;
        var trapChecked = false;
        var interrupted = false;

        // A field focused on load (autofocus) is the first stop; Tab would move past it.
        Described? next = start.Active ? await DescribeAsync() : null;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (stops.Count >= _options.KeyboardMaxStops)
            {
                end = KeyboardWalkEnd.StopLimit;
                break;
            }

            if (clock.Elapsed > limit)
            {
                end = KeyboardWalkEnd.TimeLimit;
                break;
            }

            Described? current;
            if (next is not null)
            {
                current = next;
                next = null;
            }
            else
            {
                current = await TabAsync();
            }

            if (current is null)
            {
                end = KeyboardWalkEnd.Interrupted;
                interrupted = true;
                break;
            }

            if (current.Body)
            {
                if (stops.Count == 0)
                {
                    if (++emptyTabs >= 2)
                    {
                        end = KeyboardWalkEnd.NoStops;
                        break;
                    }

                    continue;
                }

                // After the last element focus leaves the page; the next Tab comes back to the first stop. Focus that
                // fell back to the page in the middle (an element removed on blur) carries on from where it was.
                var after = await TabAsync();
                if (after is null || after.Body || after.Id == stops[0].Id)
                {
                    end = KeyboardWalkEnd.Completed;
                    break;
                }

                current = after;
            }

            if (current.Id == previous)
            {
                if (current.Frame)
                {
                    if (++frameTabs > FrameTabLimit)
                    {
                        end = KeyboardWalkEnd.StopLimit;
                        break;
                    }

                    continue;
                }

                if (++stuck < 2)
                {
                    continue;
                }
            }
            else
            {
                stuck = 0;
                frameTabs = 0;
            }

            var seen = stops.FindIndex(stop => stop.Id == current.Id);
            if (stuck >= 2 || seen >= 0)
            {
                if (trapChecked)
                {
                    // Focus came back to a stop already recorded after an earlier escape; it is not recorded twice.
                    previous = current.Id;
                    continue;
                }

                trapChecked = true;
                var cycle = stuck >= 2 ? [stops.Count - 1] : Enumerable.Range(seen, stops.Count - seen).ToArray();
                var escape = await EscapeAsync([.. cycle.Select(index => stops[index].Id)]);
                if (escape.Trapped)
                {
                    trap = cycle;
                    end = KeyboardWalkEnd.Trapped;
                    break;
                }

                stuck = 0;
                previous = null;
                next = escape.Reached;
                continue;
            }

            stops.Add(await CheckStopAsync(session, current, stops.Count + 1));
            previous = current.Id;
        }

        var skipLink = interrupted ? null : await CheckSkipLinkAsync(stops);
        var unreachable = _rules.Contains(KeyboardRules.Unreachable) && !interrupted
            ? await CallAsync<List<Element>>("unreachable", UnreachableLimit)
            : [];

        var walk = new KeyboardWalk
        {
            Stops = [.. stops.Select(stop => stop.Public)],
            End = end,
            DurationMs = (int)clock.ElapsedMilliseconds,
            ViewportWidth = _viewport.Width,
            ViewportHeight = _viewport.Height,
            PageWidth = screenshot?.Width ?? 0,
            PageHeight = screenshot?.Height ?? 0,
            Tabbable = start.Tabbable,
            SkipLink = skipLink?.Public,
            Trap = [.. trap.Select(index => index + 1)],
        };

        var area = trap.Length > 0 ? await CallAsync<Element?>("areaOf", trap.Select(index => stops[index].Id).ToArray()) : null;
        var trapHasExit = trap.Length > 0 && await CallAsync<bool>("exitIn", trap.Select(index => stops[index].Id).ToArray());
        var issues = KeyboardFindings.From(
            stops, walk, start.HasMain, skipLink, area, trapHasExit, unreachable, _viewport.Name, _rules, FindingsPerRule);
        return new KeyboardResult(walk, issues, screenshot?.Image);
    }

    /// <summary>Records a stop: where it is, whether focus on it can be seen and whether fixed content covers it.</summary>
    private async Task<Stop> CheckStopAsync(ICDPSession session, Described element, int number)
    {
        var visibility = KeyboardFocusVisibility.NotChecked;
        int? changed = null;
        var obscured = element.Obscured switch
        {
            "entirely" => KeyboardObscured.Entirely,
            "partly" => KeyboardObscured.Partly,
            _ => KeyboardObscured.No,
        };

        if (element.Frame)
        {
            visibility = KeyboardFocusVisibility.NotChecked;
        }
        else if (element.Offscreen)
        {
            visibility = KeyboardFocusVisibility.Offscreen;
        }
        else if (obscured != KeyboardObscured.Entirely)
        {
            (visibility, changed) = await CompareFocusAsync(session, element);
        }

        var stop = new KeyboardStop(
            number,
            element.Selector,
            element.Role,
            element.Name,
            (int)Math.Round(element.DocX),
            (int)Math.Round(element.DocY),
            (int)Math.Round(element.Width),
            (int)Math.Round(element.Height),
            element.Fixed,
            element.TabIndex,
            visibility,
            changed,
            obscured,
            element.Frame);
        return new Stop(element.Id, stop, element);
    }

    /// <summary>
    /// Compares the element with and without focus: a change in its style (or its parent's) is taken as a visible
    /// indicator; otherwise the screen around it is compared pixel by pixel.
    /// </summary>
    private async Task<(KeyboardFocusVisibility, int?)> CompareFocusAsync(ICDPSession session, Described element)
    {
        try
        {
            if (await CallAsync<bool>("blur"))
            {
                await CallAsync("refocus");
                return (KeyboardFocusVisibility.Visible, null);
            }

            await CallAsync("refocus");
            var clip = Clip(element);
            if (clip is null)
            {
                return (KeyboardFocusVisibility.Offscreen, null);
            }

            var focused = await CaptureAsync(session, clip.Value);
            await CallAsync<bool>("blur");
            var unfocused = await CaptureAsync(session, clip.Value);
            await CallAsync("refocus");

            var changed = PngPixels.ChangedPixels(focused, unfocused);
            return changed switch
            {
                0 => (KeyboardFocusVisibility.None, 0),
                < FaintPixels => (KeyboardFocusVisibility.Faint, changed),
                _ => (KeyboardFocusVisibility.Visible, changed),
            };
        }
        catch (InvalidDataException exception)
        {
            _logger.LogDebug(exception, "Comparing focus on {Selector} failed", element.Selector);
            return (KeyboardFocusVisibility.NotChecked, null);
        }
    }

    /// <summary>The area around the element inside the viewport, in viewport coordinates; null when none of it is on screen.</summary>
    private static (double X, double Y, double Width, double Height)? Clip(Described element)
    {
        var left = Math.Max(0, Math.Floor(element.X - FocusMargin));
        var top = Math.Max(0, Math.Floor(element.Y - FocusMargin));
        var right = Math.Min(element.ViewWidth, Math.Ceiling(element.X + element.Width + FocusMargin));
        var bottom = Math.Min(element.ViewHeight, Math.Ceiling(element.Y + element.Height + FocusMargin));
        return right - left < 1 || bottom - top < 1 ? null : (left, top, right - left, bottom - top);
    }

    private async Task<byte[]> CaptureAsync(ICDPSession session, (double X, double Y, double Width, double Height) clip)
    {
        var result = await session.SendAsync("Page.captureScreenshot", new Dictionary<string, object>
        {
            ["format"] = "png",
            ["clip"] = new Dictionary<string, object>
            {
                // The clip of this command is in page coordinates.
                ["x"] = clip.X + await _page.EvaluateAsync<double>("() => window.scrollX"),
                ["y"] = clip.Y + await _page.EvaluateAsync<double>("() => window.scrollY"),
                ["width"] = clip.Width,
                ["height"] = clip.Height,
                ["scale"] = 1,
            },
        });

        var data = result?.GetProperty("data").GetString() ?? throw new PlaywrightException("No screenshot data.");
        return Convert.FromBase64String(data);
    }

    /// <summary>
    /// Focus came back to a stop without leaving a part of the page. Escape is pressed, then Tab as many times as the
    /// part has stops: focus that reaches anything else got out.
    /// </summary>
    private async Task<(bool Trapped, Described? Reached)> EscapeAsync(int[] cycle)
    {
        await _page.Keyboard.PressAsync("Escape");
        for (var i = 0; i < cycle.Length + 2; i++)
        {
            var reached = await TabAsync();
            if (reached is null)
            {
                // The page went away: nothing can be said, so it is not taken for a trap.
                return (false, null);
            }

            if (reached.Body || !cycle.Contains(reached.Id))
            {
                return (false, reached.Body ? null : reached);
            }
        }

        return (true, null);
    }

    /// <summary>Follows the first in-page link among the first stops and checks that focus moved to its target.</summary>
    private async Task<SkipLink?> CheckSkipLinkAsync(List<Stop> stops)
    {
        var candidate = stops.Take(SkipLinkStops).FirstOrDefault(stop => stop.Element.Fragment is not null);
        if (candidate is null || !_rules.Contains(KeyboardRules.SkipLink))
        {
            return candidate is null ? null : new SkipLink(candidate, candidate.Element.Fragment!, true, true);
        }

        var fragment = candidate.Element.Fragment!;
        var exists = await CallAsync<bool>("skipTarget", fragment);
        var works = false;
        if (exists && await CallAsync<bool>("focusStop", candidate.Id))
        {
            var before = _page.Url;
            await _page.Keyboard.PressAsync("Enter");
            await _page.WaitForTimeoutAsync(50);
            if (!SameDocument(before, _page.Url))
            {
                // Following it loaded another page; nothing can be said about it.
                return null;
            }

            await _page.Keyboard.PressAsync("Tab");
            works = await CallAsync<bool>("skipWorks", fragment);
        }

        return new SkipLink(candidate, fragment, exists, works);
    }

    private static bool SameDocument(string before, string after) =>
        string.Equals(before.Split('#', 2)[0], after.Split('#', 2)[0], StringComparison.Ordinal);

    /// <summary>Presses Tab and describes where focus went; null when the page could not be read.</summary>
    private async Task<Described?> TabAsync()
    {
        await _page.Keyboard.PressAsync("Tab");
        return await DescribeAsync();
    }

    private async Task<Described?> DescribeAsync()
    {
        try
        {
            return await CallAsync<Described>("describe");
        }
        catch (PlaywrightException exception) when (!_page.IsClosed)
        {
            // A navigation destroys the helpers along with the document.
            _logger.LogDebug(exception, "Reading the focus on {Url} failed", _page.Url);
            return null;
        }
    }

    private Task CallAsync(string name, object? argument = null) =>
        _page.EvaluateAsync($"([key, arg]) => window[key].{name}(arg)", new[] { _key, argument });

    private async Task<T> CallAsync<T>(string name, object? argument = null)
    {
        var result = await _page.EvaluateAsync<JsonElement>($"([key, arg]) => window[key].{name}(arg)", new[] { _key, argument });
        return result.Deserialize<T>(JsonOptions)!;
    }

    private sealed record StartInfo(int Tabbable, bool HasMain, bool Active);

    /// <summary>The element focus is on, as the page helper describes it.</summary>
    internal sealed record Described
    {
        public bool Body { get; init; }

        public int Id { get; init; }

        public bool Frame { get; init; }

        public bool Fixed { get; init; }

        public bool Offscreen { get; init; }

        public string Selector { get; init; } = "";

        public string Path { get; init; } = "";

        public string Html { get; init; } = "";

        public string Role { get; init; } = "";

        public string Name { get; init; } = "";

        public int? TabIndex { get; init; }

        public double X { get; init; }

        public double Y { get; init; }

        public double Width { get; init; }

        public double Height { get; init; }

        public double DocX { get; init; }

        public double DocY { get; init; }

        public double ViewWidth { get; init; }

        public double ViewHeight { get; init; }

        public string Obscured { get; init; } = "no";

        public bool Opaque { get; init; }

        public bool InMain { get; init; }

        public string? Fragment { get; init; }

        public bool Exit { get; init; }
    }

    /// <summary>An element named in a finding that is not a stop.</summary>
    internal sealed record Element(string Selector, string Path, string Html);

    internal sealed record Stop(int Id, KeyboardStop Public, Described Element);

    internal sealed record SkipLink(Stop Stop, string Fragment, bool TargetExists, bool Works)
    {
        public KeyboardSkipLink Public => new(Stop.Public.Number, Stop.Element.Name, Fragment, TargetExists, Works);
    }

    internal sealed record ScreenshotInfo(byte[] Image, int Width, int Height);
}
