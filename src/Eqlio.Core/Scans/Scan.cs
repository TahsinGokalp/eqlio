using Eqlio.Core.Projects;

namespace Eqlio.Core.Scans;

public class Scan
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    /// <summary>The address the scan starts at.</summary>
    public required string Url { get; set; }

    public ScanMode Mode { get; set; } = ScanMode.Page;

    /// <summary>The journey a <see cref="ScanMode.Flow"/> scan runs; empty for other scans, or once the flow is deleted.</summary>
    public Guid? FlowId { get; set; }

    /// <summary>The name of the flow a <see cref="ScanMode.Flow"/> scan ran, kept when the flow is deleted.</summary>
    public string? FlowName { get; set; }

    /// <summary>
    /// How each step of the flows the scan ran went: the project's sign-in flow, then for a <see cref="ScanMode.Flow"/>
    /// scan its journey. Null when the scan ran no flow.
    /// </summary>
    public List<Flows.FlowStepResult>? FlowSteps { get; set; }

    /// <summary>Whether someone started the scan or the project's schedule did.</summary>
    public ScanTrigger Trigger { get; set; } = ScanTrigger.Manual;

    /// <summary>The project's settings when the scan was queued, so a resumed scan keeps them.</summary>
    public ScanSettings Settings { get; set; } = new();

    public ScanStatus Status { get; set; } = ScanStatus.Pending;

    /// <summary>The start page's title.</summary>
    public string? PageTitle { get; set; }

    /// <summary>Why the scan failed or was interrupted, in English; see <see cref="Problem"/>.</summary>
    public string? Error { get; set; }

    /// <summary>Why the scan failed or was interrupted, as a code the interface translates.</summary>
    public ScanProblem? Problem { get; set; }

    public string? EngineVersion { get; set; }

    /// <summary>More pages were found than the page limit allows.</summary>
    public bool LimitReached { get; set; }

    public bool CancelRequested { get; set; }

    /// <summary>Last sign of life from the worker running the scan; a stale value means the worker stopped.</summary>
    public DateTimeOffset? HeartbeatAt { get; set; }

    /// <summary>How often a worker has started or resumed the scan.</summary>
    public int Attempts { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    /// <summary>
    /// The completed scan of the project before this one that it was compared with (see <see cref="ScanComparison"/>);
    /// empty when there was none, or once that scan is deleted.
    /// </summary>
    public Guid? ComparedScanId { get; set; }

    /// <summary>When the comparison with the scan before was stored; empty while the scan has not been compared.</summary>
    public DateTimeOffset? ComparedAt { get; set; }

    /// <summary>The pages both scans checked, which the comparison covers.</summary>
    public int? ComparedPageCount { get; set; }

    /// <summary>When the scan's alerts and webhook events were sent out; empty until it finished and they were.</summary>
    public DateTimeOffset? AlertedAt { get; set; }

    /// <summary>
    /// When the scan's results were removed under a retention rule (see <c>docs/retention.md</c>); empty while they
    /// are kept. The scan itself stays, with <see cref="Archive"/>, so lists and trends still show it.
    /// </summary>
    public DateTimeOffset? PrunedAt { get; set; }

    /// <summary>For a scan whose results were removed, the pages it checked, which its stored score was computed over.</summary>
    public int? ArchivedCheckedPages { get; set; }

    /// <summary>For a scan whose results were removed, its counts and score as they were.</summary>
    public Retention.ScanArchive? Archive { get; set; }

    public List<ScanPage> Pages { get; set; } = [];

    public List<ScanIssue> Issues { get; set; } = [];

    public bool IsFinished => Status is ScanStatus.Completed or ScanStatus.Failed or ScanStatus.Cancelled or ScanStatus.Interrupted;
}
