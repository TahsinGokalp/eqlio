using Eqlio.Core.Scans;

namespace Eqlio.Scanner;

/// <summary>What happened when one page was opened and checked.</summary>
public sealed record PageVisit(
    ScanPageStatus Status,
    ScanPageReason? Reason = null,
    string? Error = null,
    int? HttpStatus = null,
    string? FinalUrl = null,
    string? Title = null,
    string? EngineVersion = null,
    IReadOnlyList<ScanIssue>? Issues = null,
    IReadOnlyList<string>? Links = null)
{
    public static PageVisit Failed(ScanPageReason reason, string error, int? httpStatus = null, string? finalUrl = null) =>
        new(ScanPageStatus.Failed, reason, error, httpStatus, finalUrl);

    public static PageVisit Skipped(ScanPageReason reason, string error, int? httpStatus = null, string? finalUrl = null) =>
        new(ScanPageStatus.Skipped, reason, error, httpStatus, finalUrl);
}
