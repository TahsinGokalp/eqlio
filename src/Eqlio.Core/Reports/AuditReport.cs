namespace Eqlio.Core.Reports;

/// <summary>
/// A report of one audit in one language: the table of its success criteria with the scan's finding, a person's
/// result and the evidence, as a self-contained HTML file and the same report printed to a tagged PDF. Built by the
/// worker, which has the browser; the files are kept with the audit's evidence and removed with the audit.
/// </summary>
public class AuditReport
{
    /// <summary>The results by criterion, the review report of the Turkish checklist, or an accessibility statement.</summary>
    public AuditReportKind Kind { get; set; } = AuditReportKind.Results;

    public Guid Id { get; set; }

    public Guid AuditId { get; set; }

    /// <summary>For a statement's files, the statement; removed with it.</summary>
    public Guid? StatementId { get; set; }

    /// <summary>For a conformance report's files, the conformance report; removed with it.</summary>
    public Guid? ConformanceReportId { get; set; }

    /// <summary>The language the report is written in (<c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>), whatever the interface language.</summary>
    public required string Language { get; set; }

    public ScanReportStatus Status { get; set; } = ScanReportStatus.Pending;

    /// <summary>
    /// Whether the results report names the testers of the assistive technology and user test sessions as they were
    /// entered. Off by default: the report then calls them "Tester 1", "Tester 2" and so on.
    /// </summary>
    public bool NameTesters { get; set; }

    /// <summary>The installation's address when the report was asked for, for links to screenshots; null when unknown.</summary>
    public string? InstallationUrl { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    /// <summary>The HTML file, relative to the evidence storage directory.</summary>
    public string? HtmlPath { get; set; }

    /// <summary>The PDF file, relative to the evidence storage directory.</summary>
    public string? PdfPath { get; set; }

    public long? HtmlBytes { get; set; }

    public long? PdfBytes { get; set; }

    /// <summary>Why the report could not be built, in English.</summary>
    public string? Error { get; set; }
}

/// <summary>What an audit report shows.</summary>
public enum AuditReportKind
{
    /// <summary>Every success criterion with the automated and the manual result (any language).</summary>
    Results,

    /// <summary>The review report of the Turkish Level A checklist (Turkish only).</summary>
    Review,

    /// <summary>An accessibility statement drafted from the audit, in the statement's language.</summary>
    Statement,

    /// <summary>An accessibility conformance report drafted from the audit, in the report's language.</summary>
    Conformance,
}
