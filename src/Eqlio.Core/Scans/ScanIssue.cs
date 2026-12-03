using Eqlio.Core.Rules;

namespace Eqlio.Core.Scans;

/// <summary>One element on a scanned page that failed a rule, or that the engine could not decide on.</summary>
public class ScanIssue
{
    public long Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The page the element is on.</summary>
    public long? PageId { get; set; }

    public ScanIssueKind Kind { get; set; } = ScanIssueKind.Violation;

    public required string RuleId { get; set; }

    /// <summary>The rule in the rule catalog; empty for issues stored before the catalog existed.</summary>
    public long? EngineRuleId { get; set; }

    public EngineRule? EngineRule { get; set; }

    /// <summary>critical, serious, moderate or minor.</summary>
    public required string Impact { get; set; }

    public required string Help { get; set; }

    public string? Description { get; set; }

    public string? HelpUrl { get; set; }

    /// <summary>
    /// The engine's rule tags, kept only for issues stored before the rule catalog existed; newer issues leave it
    /// empty and take their criteria from <see cref="EngineRule"/>.
    /// </summary>
    public string[] Tags { get; set; } = [];

    /// <summary>
    /// The viewports (<c>desktop</c>, <c>mobile</c>) the element failed the rule in. The same element failing the
    /// same rule in several viewports is stored once.
    /// </summary>
    public string[] Viewports { get; set; } = [];

    public string? Selector { get; set; }

    public string? Html { get; set; }
}
