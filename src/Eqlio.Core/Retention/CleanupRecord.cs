namespace Eqlio.Core.Retention;

/// <summary>Why scan data was removed.</summary>
public enum CleanupKind
{
    /// <summary>The nightly clean-up applied the retention rules.</summary>
    Retention,

    /// <summary>Someone deleted one scan.</summary>
    Scan,

    /// <summary>Someone deleted all scan data of a project.</summary>
    Project,
}

/// <summary>A record of how much scan data was removed at once, kept so the storage page can show it.</summary>
public class CleanupRecord
{
    public long Id { get; set; }

    public CleanupKind Kind { get; set; }

    /// <summary>The project the data belonged to; empty for a nightly clean-up across projects, or once the project is gone.</summary>
    public Guid? ProjectId { get; set; }

    /// <summary>Who asked for the removal; empty for the nightly clean-up.</summary>
    public Guid? UserId { get; set; }

    public DateTimeOffset At { get; set; }

    /// <summary>Scans deleted or whose results were removed.</summary>
    public int Scans { get; set; }

    public int Pages { get; set; }

    /// <summary>Findings (one per element and page) removed.</summary>
    public int Findings { get; set; }

    public int Reports { get; set; }

    /// <summary>Files removed from the storage directory: screenshots and report files.</summary>
    public int Files { get; set; }

    /// <summary>Bytes of those files.</summary>
    public long Bytes { get; set; }

    public void Add(CleanupCounts counts)
    {
        Scans += counts.Scans;
        Pages += counts.Pages;
        Findings += counts.Findings;
        Reports += counts.Reports;
        Files += counts.Files;
        Bytes += counts.Bytes;
    }
}

/// <summary>How much was removed.</summary>
public record CleanupCounts(int Scans, int Pages, int Findings, int Reports, int Files, long Bytes)
{
    public static readonly CleanupCounts None = new(0, 0, 0, 0, 0, 0);

    public CleanupCounts Plus(CleanupCounts other) => new(
        Scans + other.Scans, Pages + other.Pages, Findings + other.Findings, Reports + other.Reports, Files + other.Files, Bytes + other.Bytes);
}
