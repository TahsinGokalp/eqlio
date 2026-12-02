using Eqlio.Core.Scans;

namespace Eqlio.Scanner;

public record PageScanResult(string? PageTitle, string? EngineVersion, IReadOnlyList<ScanIssue> Issues);
