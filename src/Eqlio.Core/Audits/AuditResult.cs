namespace Eqlio.Core.Audits;

/// <summary>What a person found when checking a success criterion.</summary>
public enum AuditOutcome
{
    /// <summary>Not checked yet.</summary>
    NotChecked,

    Pass,

    Fail,

    /// <summary>The content the criterion is about is not there, for example no video for the media criteria.</summary>
    NotApplicable,
}

/// <summary>
/// A person's result for one success criterion of an audit: for the whole audit, or for one page of the sample. The
/// criterion's overall result is derived from both (<see cref="AuditOutcomes.Overall"/>).
/// </summary>
public class AuditResult
{
    public const int NoteMaxLength = 4000;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    /// <summary>The criterion's number, for example <c>1.4.3</c>.</summary>
    public required string Criterion { get; set; }

    /// <summary>The sample page's address; empty for the result of the whole criterion.</summary>
    public string? PageUrl { get; set; }

    public AuditOutcome Outcome { get; set; }

    public string? Note { get; set; }

    /// <summary>Rises with every change, so a change made from an older copy is refused instead of overwriting another.</summary>
    public int Version { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>A change of a result or its note: what it became, who made it and when.</summary>
public class AuditResultChange
{
    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public required string Criterion { get; set; }

    public string? PageUrl { get; set; }

    public AuditOutcome Outcome { get; set; }

    public bool NoteChanged { get; set; }

    public Guid? UserId { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
}

/// <summary>What a piece of evidence is.</summary>
public enum AuditEvidenceKind
{
    /// <summary>An uploaded image.</summary>
    Screenshot,

    /// <summary>An address, for example of the page or of a recording.</summary>
    Url,

    /// <summary>A CSS selector of the element concerned.</summary>
    Selector,
}

/// <summary>Evidence for a result: a screenshot, an address or an element selector, with an optional note.</summary>
public class AuditEvidence
{
    public const int ValueMaxLength = 2000;
    public const int NoteMaxLength = 1000;
    public const int MaxPerResult = 50;

    public long Id { get; set; }

    public Guid AuditId { get; set; }

    public required string Criterion { get; set; }

    /// <summary>The sample page it belongs to; empty for evidence of the whole criterion.</summary>
    public string? PageUrl { get; set; }

    /// <summary>The test step it belongs to (<see cref="AuditStepResult.Step"/>); empty for evidence of the result.</summary>
    public string? Step { get; set; }

    public AuditEvidenceKind Kind { get; set; }

    /// <summary>The address or selector; for a screenshot, the uploaded file's name.</summary>
    public required string Value { get; set; }

    public string? Note { get; set; }

    /// <summary>A screenshot's path relative to the storage directory.</summary>
    public string? FilePath { get; set; }

    public string? ContentType { get; set; }

    public long? FileSize { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>How the results of a criterion add up.</summary>
public static class AuditOutcomes
{
    /// <summary>
    /// The criterion's overall result from its own result and those of the sample's pages: a failure anywhere fails it;
    /// otherwise its own result counts when there is one; otherwise it passes when every page is checked and one passed,
    /// is not applicable when every page is, and is not checked while a page is still open.
    /// </summary>
    /// <param name="own">The result given for the whole criterion.</param>
    /// <param name="pages">The results of the sample's pages, one per page (<see cref="AuditOutcome.NotChecked"/> for a page without one).</param>
    public static AuditOutcome Overall(AuditOutcome own, IReadOnlyCollection<AuditOutcome> pages)
    {
        if (own == AuditOutcome.Fail || pages.Contains(AuditOutcome.Fail))
        {
            return AuditOutcome.Fail;
        }

        if (own != AuditOutcome.NotChecked)
        {
            return own;
        }

        if (pages.Count == 0 || pages.Contains(AuditOutcome.NotChecked))
        {
            return AuditOutcome.NotChecked;
        }

        return pages.Contains(AuditOutcome.Pass) ? AuditOutcome.Pass : AuditOutcome.NotApplicable;
    }
}
