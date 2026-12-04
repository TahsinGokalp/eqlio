namespace Eqlio.Core.Scans;

/// <summary>How an issue changed between a scan and the scan it is compared with.</summary>
public enum ScanChangeKind
{
    /// <summary>Found now on a page both scans checked, and never found before.</summary>
    New,

    /// <summary>Found before, not found now on any page it was on, which this scan checked at the same screen sizes.</summary>
    Fixed,

    /// <summary>Found by both scans.</summary>
    Recurring,

    /// <summary>Found now and by a scan before the one compared with, but not by that one: it came back.</summary>
    Reopened,
}

/// <summary>One issue that a completed scan found new, fixed, again or back, compared with the scan before it.</summary>
public class ScanChange
{
    public Guid ScanId { get; set; }

    public long IssueId { get; set; }

    public ScanChangeKind Kind { get; set; }
}
