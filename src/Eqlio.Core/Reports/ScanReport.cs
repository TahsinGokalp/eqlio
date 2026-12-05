namespace Eqlio.Core.Reports;

/// <summary>
/// A report of one scan in one language: a self-contained HTML file and the same report printed to a tagged PDF. Built
/// by the worker, which has the browser; the files are kept in the evidence storage with the scan's other files.
/// </summary>
public class ScanReport
{
    public Guid Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The language the report is written in (<c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>), whatever the interface language.</summary>
    public required string Language { get; set; }

    public ScanReportStatus Status { get; set; } = ScanReportStatus.Pending;

    /// <summary>Whether the report lists element examples, or only a summary of each issue for large scans.</summary>
    public ReportDetail Detail { get; set; } = ReportDetail.Full;

    /// <summary>
    /// The report starts with the scan's AI summary in its language (see <see cref="Ai.Summary.ScanSummary"/>), marked
    /// as written by AI; the summary stored when the report is built is used.
    /// </summary>
    public bool IncludeSummary { get; set; }

    /// <summary>
    /// The installation's address when the report was asked for (the <c>PublicUrl</c> setting, or the address the
    /// request came to), for links to the rules' help pages; null when unknown, and the engine's pages are linked.
    /// </summary>
    public string? InstallationUrl { get; set; }

    public const int InstallationUrlMaxLength = 256;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    /// <summary>The HTML file, relative to the evidence storage directory.</summary>
    public string? HtmlPath { get; set; }

    /// <summary>The PDF file, relative to the evidence storage directory.</summary>
    public string? PdfPath { get; set; }

    public long? HtmlBytes { get; set; }

    public long? PdfBytes { get; set; }

    /// <summary>How long reading the results and writing the HTML took.</summary>
    public int? HtmlMilliseconds { get; set; }

    /// <summary>How long printing the PDF took.</summary>
    public int? PdfMilliseconds { get; set; }

    /// <summary>The issues the report lists.</summary>
    public int? IssueCount { get; set; }

    /// <summary>Why the report could not be built, in English.</summary>
    public string? Error { get; set; }

    public const int ErrorMaxLength = 1000;
}

/// <summary>How much of each issue a report shows.</summary>
public enum ReportDetail
{
    /// <summary>Up to <see cref="ReportQuery.SamplesPerIssue"/> elements with their markup, and up to <see cref="ReportHtml.PagesPerIssue"/> pages.</summary>
    Full,

    /// <summary>
    /// One table row per issue (name, severity, counts, help link), without description, pages or element examples:
    /// for scans with many issues, whose full report runs to hundreds of pages.
    /// </summary>
    Summary,
}

public enum ScanReportStatus
{
    /// <summary>Waiting for a worker.</summary>
    Pending,

    Running,

    /// <summary>Both files are there.</summary>
    Ready,

    Failed,
}
