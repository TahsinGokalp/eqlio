namespace Eqlio.Core.Reports;

/// <summary>
/// A report of one scan in one language: a self-contained HTML file and the same report printed to a tagged PDF. Built
/// by the worker, which has the browser; the files are kept in the evidence storage with the scan's other files.
/// </summary>
public class ScanReport
{
    public Guid Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The language the report is written in (<c>en</c>, <c>tr</c> or <c>de</c>), whatever the interface language.</summary>
    public required string Language { get; set; }

    public ScanReportStatus Status { get; set; } = ScanReportStatus.Pending;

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

public enum ScanReportStatus
{
    /// <summary>Waiting for a worker.</summary>
    Pending,

    Running,

    /// <summary>Both files are there.</summary>
    Ready,

    Failed,
}
