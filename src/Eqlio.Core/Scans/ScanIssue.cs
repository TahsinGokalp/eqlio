namespace Eqlio.Core.Scans;

/// <summary>One failing element for one rule on a scanned page.</summary>
public class ScanIssue
{
    public long Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The page the element is on.</summary>
    public long? PageId { get; set; }

    public required string RuleId { get; set; }

    /// <summary>critical, serious, moderate or minor.</summary>
    public required string Impact { get; set; }

    public required string Help { get; set; }

    public string? Description { get; set; }

    public string? HelpUrl { get; set; }

    /// <summary>Rule tags, including the WCAG success criteria (for example wcag143).</summary>
    public string[] Tags { get; set; } = [];

    public string? Selector { get; set; }

    public string? Html { get; set; }
}
