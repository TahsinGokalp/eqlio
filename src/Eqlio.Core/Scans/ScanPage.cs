namespace Eqlio.Core.Scans;

/// <summary>One page visited, or to be visited, during a scan.</summary>
public class ScanPage
{
    public long Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The normalised address; unique within a scan.</summary>
    public required string Url { get; set; }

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

    /// <summary>Details for a failed or skipped page, in English.</summary>
    public string? Error { get; set; }

    /// <summary>A screenshot of the whole page in the first viewport, when the project asks for one.</summary>
    public string? ScreenshotPath { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    public List<ScanIssue> Issues { get; set; } = [];
}
