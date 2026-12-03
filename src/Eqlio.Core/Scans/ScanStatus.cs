namespace Eqlio.Core.Scans;

public enum ScanStatus
{
    Pending,
    Running,
    Completed,
    Failed,

    /// <summary>Stopped on request; the pages scanned until then are kept.</summary>
    Cancelled,

    /// <summary>The worker stopped too often while running it; the pages scanned until then are kept.</summary>
    Interrupted,
}
