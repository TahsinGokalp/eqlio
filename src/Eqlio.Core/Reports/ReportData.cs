using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Reports;

/// <summary>Everything a scan report shows, read from the database once (see <see cref="ReportQuery"/>).</summary>
public sealed record ReportData
{
    public required string Language { get; init; }

    public ReportDetail Detail { get; init; } = ReportDetail.Full;

    /// <summary>The installation's address, for links to the rules' help pages; null to link the engine's pages.</summary>
    public string? InstallationUrl { get; init; }

    public required string ProjectName { get; init; }

    public required string StartUrl { get; init; }

    public required ScanMode Mode { get; init; }

    public required ScanStatus Status { get; init; }

    public required string WcagVersion { get; init; }

    public required string WcagLevel { get; init; }

    public required IReadOnlyList<string> Viewports { get; init; }

    public string? EngineVersion { get; init; }

    public bool LimitReached { get; init; }

    public required DateTimeOffset ScanStartedAt { get; init; }

    public DateTimeOffset? ScanFinishedAt { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public required ScanScore Score { get; init; }

    /// <summary>The pages the scan found and visited, in visiting order; pages left out by robots.txt are not listed.</summary>
    public required IReadOnlyList<ReportPage> Pages { get; init; }

    /// <summary>Failures of rules that check a success criterion, most severe first.</summary>
    public required IReadOnlyList<ReportIssue> Issues { get; init; }

    /// <summary>Failures of best-practice rules, which no success criterion requires; not part of the score.</summary>
    public required IReadOnlyList<ReportIssue> BestPractices { get; init; }

    /// <summary>Issues the engine could not decide on that no person has called a problem.</summary>
    public int NeedsReviewCount { get; init; }

    /// <summary>Issues found by the scan that a person marked as ignored or a false positive; not listed.</summary>
    public int LeftOutCount { get; init; }

    /// <summary>The success criteria of the scan's WCAG version and level that no rule checks.</summary>
    public required IReadOnlyList<WcagCriterion> ManualCriteria { get; init; }

    /// <summary>How many criteria of the version and level the rules check only in part.</summary>
    public int PartialCriteriaCount { get; init; }

    /// <summary>What changed since the completed scan before; empty for a scan that is not completed.</summary>
    public ReportChanges? Changes { get; init; }

    /// <summary>The scan's AI summary, when the report was asked to start with it and one is stored.</summary>
    public ReportSummary? AiSummary { get; init; }

    /// <summary>The organisation's name, logo and colour at the top of the report.</summary>
    public ReportBrand Brand { get; init; } = ReportBrand.None;

    public int CheckedPageCount => Pages.Count(page => page.Status == ScanPageStatus.Completed);
}

/// <summary>An AI summary as a report shows it.</summary>
/// <param name="Model">The model that wrote it.</param>
public sealed record ReportSummary(string Text, string Model, DateTimeOffset CreatedAt);

/// <summary>The issues that changed since the project's completed scan before (see <see cref="ScanComparison"/>).</summary>
/// <param name="Compared">Whether there was a scan to compare with.</param>
/// <param name="EarlierScanAt">When the earlier scan was made; empty once it is deleted.</param>
/// <param name="CommonPageCount">The pages both scans checked.</param>
public sealed record ReportChanges(
    bool Compared, DateTimeOffset? EarlierScanAt, int CommonPageCount, int New, int Reopened, int Fixed, int Recurring)
{
    public static readonly ReportChanges None = new(false, null, 0, 0, 0, 0, 0);

    public static ReportChanges From(DateTimeOffset? earlierScanAt, int commonPageCount, IEnumerable<ScanChangeKind> kinds)
    {
        var counts = kinds.GroupBy(kind => kind).ToDictionary(group => group.Key, group => group.Count());
        return new ReportChanges(
            true,
            earlierScanAt,
            commonPageCount,
            counts.GetValueOrDefault(ScanChangeKind.New),
            counts.GetValueOrDefault(ScanChangeKind.Reopened),
            counts.GetValueOrDefault(ScanChangeKind.Fixed),
            counts.GetValueOrDefault(ScanChangeKind.Recurring));
    }
}

/// <param name="IssueCount">Listed issues found on the page.</param>
/// <param name="Reason">Why the page was not checked, for scans stored before <paramref name="Problem"/>.</param>
/// <param name="Error">Why the page was not checked, in English, for results stored before problem codes.</param>
/// <param name="Problem">Why the page failed or was skipped, as a code shown in the report's language.</param>
/// <param name="Viewports">The screen sizes the page was checked at.</param>
/// <param name="ViewportProblems">For a checked page, the screen sizes it could not be checked at, and why.</param>
public sealed record ReportPage(
    string Url,
    ScanPageStatus Status,
    ScanPageReason? Reason,
    int? HttpStatus,
    string? Title,
    int IssueCount,
    string? Error = null,
    ScanProblem? Problem = null,
    IReadOnlyList<string>? Viewports = null,
    IReadOnlyList<ViewportProblem>? ViewportProblems = null);

/// <summary>One issue as the scan found it.</summary>
/// <param name="Id">The project's issue; a negative number for findings stored before issues were grouped.</param>
/// <param name="Impact">The most severe impact of its occurrences in the scan.</param>
/// <param name="Help">The rule's summary, in English as the rule engine words it; the report shows it translated.</param>
/// <param name="Criteria">The numbers of the success criteria the rule checks, in order.</param>
/// <param name="PageUrls">The checked pages it was found on, in visiting order.</param>
/// <param name="Occurrences">Elements found, counted once per page.</param>
/// <param name="Samples">A few of its elements; none in a summary report.</param>
public sealed record ReportIssue(
    long Id,
    string RuleId,
    Severity Impact,
    string Help,
    string? Description,
    string? HelpUrl,
    IReadOnlyList<string> Criteria,
    IReadOnlyList<string> PageUrls,
    int Occurrences,
    IReadOnlyList<string> Viewports,
    IReadOnlyList<ReportElement> Samples);

/// <param name="Html">The element's markup as the rule engine reported it, cut to <see cref="ReportQuery.SampleHtmlLength"/>.</param>
public sealed record ReportElement(string PageUrl, string? Selector, string? Html, IReadOnlyList<string> Viewports);
