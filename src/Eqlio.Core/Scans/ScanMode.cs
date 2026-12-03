namespace Eqlio.Core.Scans;

public enum ScanMode
{
    /// <summary>Only the given address.</summary>
    Page,

    /// <summary>The start address and the pages found from it, as the project's settings say.</summary>
    Site,
}
