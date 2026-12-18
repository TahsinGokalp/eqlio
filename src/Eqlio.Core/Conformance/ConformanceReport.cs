namespace Eqlio.Core.Conformance;

/// <summary>
/// Which standards an accessibility conformance report covers, and so which tables it has (see
/// <c>docs/conformance-reports.md</c>).
/// </summary>
public enum ConformanceEdition
{
    /// <summary>The WCAG success criteria only.</summary>
    Wcag,

    /// <summary>The WCAG success criteria and the chapters of the Revised Section 508 standards.</summary>
    Section508,

    /// <summary>The WCAG success criteria and the clauses of EN 301 549.</summary>
    Eu,

    /// <summary>The WCAG success criteria, the Revised Section 508 chapters and the EN 301 549 clauses.</summary>
    International,
}

/// <summary>How far the product meets a criterion; the terms commonly used in accessibility conformance reports.</summary>
public enum ConformanceLevel
{
    /// <summary>The product has at least one method that meets the criterion without known defects.</summary>
    Supports,

    /// <summary>Some functionality of the product does not meet the criterion.</summary>
    PartiallySupports,

    /// <summary>The majority of the product's functionality does not meet the criterion.</summary>
    DoesNotSupport,

    /// <summary>The criterion is not relevant to the product.</summary>
    NotApplicable,

    /// <summary>The product has not been evaluated against the criterion.</summary>
    NotEvaluated,
}

/// <summary>
/// An accessibility conformance report drafted from a completed audit: product details, and for every criterion of
/// its edition a conformance level and remarks. The level the audit points to is only suggested; a person chooses it.
/// Its HTML and PDF are built by the worker as audit reports of kind <c>Conformance</c>; the editable document and the
/// OpenACR file are written when they are downloaded.
/// </summary>
public class ConformanceReport
{
    public const int MaxPerAudit = 20;

    public Guid Id { get; set; }

    public Guid AuditId { get; set; }

    public ConformanceEdition Edition { get; set; }

    /// <summary>The language the report is written in: <c>en</c>, <c>tr</c> or <c>de</c>.</summary>
    public required string Language { get; set; }

    public ConformanceContent Content { get; set; } = new();

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }
}

/// <summary>The level and remarks a person gave one criterion of a chapter.</summary>
/// <param name="Chapter">The chapter's id, as in OpenACR (<c>success_criteria_level_a</c>, <c>hardware</c> …).</param>
/// <param name="Number">The criterion's number within the chapter (<c>1.1.1</c>, <c>302.1</c>, <c>5.2</c>).</param>
/// <param name="Level">The level chosen; null while no one has chosen one.</param>
/// <param name="Remarks">Remarks and explanations, written by a person.</param>
public sealed record ConformanceEntry(string Chapter, string Number, ConformanceLevel? Level, string? Remarks);

/// <summary>A chapter as a whole: left out as not applicable to the product, with a note.</summary>
/// <param name="NotApplicable">
/// The whole chapter does not apply to the product (for a website, usually hardware); its criteria need no level.
/// </param>
public sealed record ConformanceChapterEntry(string Chapter, bool NotApplicable, string? Notes);

/// <summary>What a conformance report says, as entered; stored as JSON.</summary>
public sealed record ConformanceContent
{
    public const int ShortMaxLength = 300;
    public const int TextMaxLength = 4000;
    public const int RemarksMaxLength = 2000;
    public const int UrlMaxLength = 2000;

    public string? ProductName { get; init; }

    public string? ProductVersion { get; init; }

    public string? ProductDescription { get; init; }

    public DateOnly? ReportDate { get; init; }

    /// <summary>The company the report is for; its title reads "[company] Accessibility Conformance Report".</summary>
    public string? VendorName { get; init; }

    public string? ContactName { get; init; }

    /// <summary>The contact's e-mail address; a report needs at least this to be contacted.</summary>
    public string? ContactEmail { get; init; }

    public string? ContactPhone { get; init; }

    public string? ContactUrl { get; init; }

    /// <summary>Who prepared the report, when not the vendor's contact (for example a third party).</summary>
    public string? AuthorName { get; init; }

    public string? AuthorCompany { get; init; }

    public string? AuthorEmail { get; init; }

    public string? Notes { get; init; }

    public string? EvaluationMethods { get; init; }

    public string? LegalDisclaimer { get; init; }

    public List<ConformanceChapterEntry> Chapters { get; init; } = [];

    public List<ConformanceEntry> Entries { get; init; } = [];
}
