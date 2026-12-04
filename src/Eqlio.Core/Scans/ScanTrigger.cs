namespace Eqlio.Core.Scans;

/// <summary>What started a scan.</summary>
public enum ScanTrigger
{
    /// <summary>Someone, in the interface or through the API.</summary>
    Manual,

    /// <summary>The project's scan schedule.</summary>
    Scheduled,
}
