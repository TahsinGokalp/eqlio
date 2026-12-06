namespace Eqlio.Core.Scans;

/// <summary>One page visited, or to be visited, during a scan.</summary>
public class ScanPage
{
    public long Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The normalised address; unique within a scan.</summary>
    public required string Url { get; set; }

    /// <summary>
    /// The name of the page state a journey's scan step recorded (such as "cart — error shown"); null for pages a
    /// scan opened by address. The address of such a page ends in <c>#state=</c> and the name, so states on one
    /// address stay apart and the same state is compared across runs of the journey.
    /// </summary>
    public string? State { get; set; }

    /// <summary>Links followed from the start page to reach this page (0 for the start page).</summary>
    public int Depth { get; set; }

    /// <summary>The order pages are visited in.</summary>
    public int Sequence { get; set; }

    public ScanPageStatus Status { get; set; } = ScanPageStatus.Queued;

    public ScanPageReason? Reason { get; set; }

    public int? HttpStatus { get; set; }

    /// <summary>Where the page ended up after redirects, when that differs from <see cref="Url"/>.</summary>
    public string? FinalUrl { get; set; }

    public string? Title { get; set; }

    /// <summary>The viewports the page was checked in; a page can miss one if it failed to load in it.</summary>
    public string[] Viewports { get; set; } = [];

    /// <summary>Details for a failed or skipped page, or for viewports a checked page missed, in English.</summary>
    public string? Error { get; set; }

    /// <summary>Why a page failed or was skipped, as a code the interface translates.</summary>
    public ScanProblem? Problem { get; set; }

    /// <summary>The viewports after the first that a checked page could not be checked in, and why.</summary>
    public List<ViewportProblem>? ViewportProblems { get; set; }

    /// <summary>
    /// The scan's extra modes that were not checked on this page because it looked the same in them (a site without a
    /// dark colour scheme); null when none was skipped.
    /// </summary>
    public string[]? SkippedModes { get; set; }

    /// <summary>A screenshot of the whole page in the first viewport, when the project asks for one.</summary>
    public string? ScreenshotPath { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    public List<ScanIssue> Issues { get; set; } = [];

    /// <summary>The keyboard walk of the page; null when keyboard checks did not run on it.</summary>
    public ScanPageKeyboard? Keyboard { get; set; }
}
