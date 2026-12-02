namespace Eqlio.Core.Scans;

public enum ScanPageStatus
{
    Queued,
    Running,
    Completed,
    Failed,

    /// <summary>Not checked, see <see cref="ScanPage.Reason"/>.</summary>
    Skipped,

    /// <summary>The scan was cancelled or interrupted while the page was being checked.</summary>
    Cancelled,
}
