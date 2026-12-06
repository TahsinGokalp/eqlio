using Eqlio.Core.Scans;

namespace Eqlio.Scanner;

/// <summary>What happened when one page was opened and checked.</summary>
/// <param name="Screenshots">WebP screenshots of issues' elements, not yet stored.</param>
/// <param name="FullPageScreenshot">A WebP screenshot of the whole page, when asked for.</param>
/// <param name="SignedOut">
/// With sign-in details: the page looked signed out. Whether the session ended or only this page is closed to the
/// user is decided by checking the start page again (see <see cref="SiteCrawl"/>).
/// </param>
/// <param name="DocumentLinks">Links to PDF and office files with their text, read in the first viewport.</param>
/// <param name="PageLinks">The page's links and the ids they can point at, for the broken-link check; read in the first viewport.</param>
/// <param name="Inventory">What the page holds for the guided tests, read in the first viewport.</param>
/// <param name="Keyboard">The keyboard walk of the page, made in the first viewport; its findings are in <paramref name="Issues"/>.</param>
/// <param name="BeforeScreenshots">
/// For findings of the layout checks, the element before the page was changed; <paramref name="Screenshots"/> holds
/// it after the change.
/// </param>
/// <param name="KeyboardScreenshot">A WebP screenshot of the page the walk's stops refer to, not yet stored.</param>
/// <param name="SkippedModes">The extra modes not checked because the page looked the same in them; checked in the first viewport.</param>
public sealed record PageVisit(
    ScanPageStatus Status,
    ScanPageReason? Reason = null,
    ScanProblem? Problem = null,
    int? HttpStatus = null,
    string? FinalUrl = null,
    string? Title = null,
    string? EngineVersion = null,
    IReadOnlyList<ScanIssue>? Issues = null,
    IReadOnlyList<string>? Links = null,
    IReadOnlyList<DocumentLink>? DocumentLinks = null,
    PageLinks? PageLinks = null,
    IReadOnlyDictionary<ScanIssue, byte[]>? Screenshots = null,
    byte[]? FullPageScreenshot = null,
    IReadOnlyList<ViewportProblem>? ViewportProblems = null,
    SignOutSign? SignedOut = null,
    PageInventory? Inventory = null,
    KeyboardWalk? Keyboard = null,
    byte[]? KeyboardScreenshot = null,
    IReadOnlyDictionary<ScanIssue, byte[]>? BeforeScreenshots = null,
    IReadOnlyList<string>? SkippedModes = null)
{
    /// <summary>The problem in English, or for a checked page the viewports it missed.</summary>
    public string? Error => Problem?.Message ??
        (ViewportProblems is { Count: > 0 } missed
            ? string.Join(" ", missed.Select(m => $"Not checked in the {m.Viewport} viewport: {m.Problem.Message}"))
            : null);

    public static PageVisit Failed(ScanPageReason reason, ScanProblem problem, int? httpStatus = null, string? finalUrl = null) =>
        new(ScanPageStatus.Failed, reason, problem, httpStatus, finalUrl);

    public static PageVisit Skipped(ScanPageReason reason, ScanProblem problem, int? httpStatus = null, string? finalUrl = null) =>
        new(ScanPageStatus.Skipped, reason, problem, httpStatus, finalUrl);
}

/// <summary>Why a page looked signed out: an HTTP status (401 or 403), or the sign-in page it ended on.</summary>
public sealed record SignOutSign(string Url, int? Status, string? SignInUrl);

/// <summary>A link to a document on a page, with the text a reader hears for it (empty when it has none).</summary>
public sealed record DocumentLink(string Href, string Text);

/// <summary>A link on a page with the text a reader hears for it, and whether it is a skip link.</summary>
public sealed record PageLink(string Href, string Text, bool SkipLink);

/// <summary>The links of a page and the ids and anchor names on it that a fragment can point at.</summary>
public sealed record PageLinks(IReadOnlyList<PageLink> Links, IReadOnlySet<string> Anchors);
