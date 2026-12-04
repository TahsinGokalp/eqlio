using System.Text.Json.Serialization;

namespace Eqlio.Core.Scans;

/// <summary>
/// What happened when the scanner pressed Tab through a page (<c>docs/keyboard-checks.md</c>): the elements the focus
/// reached, in order, where they are on the page and what was seen at each one. Read in the first viewport only. The
/// findings themselves are stored as the page's issues, under the <c>keyboard-…</c> rules.
/// </summary>
public sealed record KeyboardWalk
{
    public const int TextLimit = 200;
    public const int SelectorLimit = 1000;

    /// <summary>The Tab stops in the order the focus reached them.</summary>
    public IReadOnlyList<KeyboardStop> Stops { get; init; } = [];

    /// <summary>Why the walk ended.</summary>
    public KeyboardWalkEnd End { get; init; }

    /// <summary>How long the walk took, in milliseconds, including the screenshots and the skip link check.</summary>
    public int DurationMs { get; init; }

    /// <summary>The viewport the page was walked in, in CSS pixels.</summary>
    public int ViewportWidth { get; init; }

    public int ViewportHeight { get; init; }

    /// <summary>The size of the page screenshot the stops' positions refer to, in CSS pixels; 0 without one.</summary>
    public int PageWidth { get; init; }

    public int PageHeight { get; init; }

    /// <summary>The number of elements in the page that Tab could reach, counted before the walk.</summary>
    public int Tabbable { get; init; }

    /// <summary>The skip link found among the first stops, if any.</summary>
    public KeyboardSkipLink? SkipLink { get; init; }

    /// <summary>The stop numbers (1-based) of the part of the page where focus stayed, when the walk ended in one.</summary>
    public IReadOnlyList<int> Trap { get; init; } = [];
}

/// <summary>Why a keyboard walk ended.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<KeyboardWalkEnd>))]
public enum KeyboardWalkEnd
{
    /// <summary>Focus left the last element and came back to the page: every stop was reached.</summary>
    Completed,

    /// <summary>The page had nothing Tab could reach.</summary>
    NoStops,

    /// <summary>The walk reached the most stops it takes per page.</summary>
    StopLimit,

    /// <summary>The walk ran out of the time it has per page.</summary>
    TimeLimit,

    /// <summary>Focus stayed in one part of the page (see <see cref="KeyboardWalk.Trap"/>).</summary>
    Trapped,

    /// <summary>The page went away or changed beyond reading during the walk, for example by navigating.</summary>
    Interrupted,
}

/// <summary>One element the focus reached.</summary>
/// <param name="Number">1-based position in the Tab order.</param>
/// <param name="Selector">A CSS selector of the element, unique on the page.</param>
/// <param name="Role">The element's role: its <c>role</c> attribute, or its tag (and input type).</param>
/// <param name="Name">The element's name or text, cut; empty when it has none.</param>
/// <param name="X">The element's position on the page screenshot, in CSS pixels.</param>
/// <param name="Fixed">The element is in a fixed or sticky part of the page; its position is where it sits on screen.</param>
/// <param name="TabIndex">The element's <c>tabindex</c> attribute, when it has one.</param>
/// <param name="FocusVisible">What comparing the element with and without focus showed.</param>
/// <param name="ChangedPixels">How many pixels around the element changed with focus; null when not compared.</param>
/// <param name="Obscured">How much of the element fixed or sticky content covered once focused.</param>
/// <param name="InFrame">The element is a frame: the stops inside it are counted as this one and not checked.</param>
public sealed record KeyboardStop(
    int Number,
    string Selector,
    string Role,
    string Name,
    int X,
    int Y,
    int Width,
    int Height,
    bool Fixed,
    int? TabIndex,
    KeyboardFocusVisibility FocusVisible,
    int? ChangedPixels,
    KeyboardObscured Obscured,
    bool InFrame = false);

/// <summary>Whether focus on a stop could be seen.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<KeyboardFocusVisibility>))]
public enum KeyboardFocusVisibility
{
    /// <summary>The screen changed around the element when it got focus.</summary>
    Visible,

    /// <summary>Very little changed; a person needs to look.</summary>
    Faint,

    /// <summary>Nothing changed on screen when the element got focus.</summary>
    None,

    /// <summary>The element was outside the screen or had no size when focused.</summary>
    Offscreen,

    /// <summary>Not compared: covered by other content, a frame, or the comparison failed.</summary>
    NotChecked,
}

/// <summary>How much of a focused element fixed or sticky content covered.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<KeyboardObscured>))]
public enum KeyboardObscured
{
    No,
    Partly,
    Entirely,
}

/// <summary>The skip link among the first stops and whether following it moved the focus to its target.</summary>
public sealed record KeyboardSkipLink(int Stop, string Text, string Target, bool TargetExists, bool Works);

/// <summary>The keyboard walk of one scanned page, kept apart from the page so lists of pages stay small.</summary>
public class ScanPageKeyboard
{
    public long PageId { get; set; }

    public required KeyboardWalk Data { get; set; }

    /// <summary>The page screenshot the stops are drawn on, relative to the evidence storage directory.</summary>
    public string? ScreenshotPath { get; set; }
}
