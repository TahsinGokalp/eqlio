using Eqlio.Core.Evidence;
using Eqlio.Core.Issues;
using Eqlio.Core.Rules;

namespace Eqlio.Core.Scans;

/// <summary>
/// One element on a scanned page that failed a rule, or that the engine could not decide on: an occurrence of a
/// project's <see cref="Issues.Issue"/>.
/// </summary>
public class ScanIssue
{
    public long Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The page the element is on.</summary>
    public long? PageId { get; set; }

    /// <summary>The project's issue this is an occurrence of; empty for findings stored before issues were grouped.</summary>
    public long? IssueId { get; set; }

    public Issue? Issue { get; set; }

    /// <summary>The fingerprint of the rule and element (see <see cref="IssueFingerprint"/>).</summary>
    public string? Fingerprint { get; set; }

    /// <summary>The text the fingerprint was computed from; not stored here, but on the issue.</summary>
    public string? Signature { get; set; }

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

    /// <summary>
    /// The modes (<c>default</c>, <c>dark</c>, <c>reduced-motion</c>, <c>forced-colors</c>) the element failed the rule
    /// in. Like <see cref="Viewports"/>, the same element failing the same rule in several modes is stored once.
    /// </summary>
    public string[] Modes { get; set; } = [Projects.ProjectRules.DefaultMode];

    public string? Selector { get; set; }

    public string? Html { get; set; }

    /// <summary>A framed screenshot of the element, relative to the evidence storage directory.</summary>
    public string? ScreenshotPath { get; set; }

    /// <summary>
    /// For findings of the layout rules, a framed screenshot of the element before the page was changed (narrowed,
    /// zoomed or re-spaced); <see cref="ScreenshotPath"/> then shows it after the change.
    /// </summary>
    public string? BeforeScreenshotPath { get; set; }

    /// <summary>Why there is no screenshot; empty when there is one, or for issues stored before screenshots.</summary>
    public ScreenshotSkip? ScreenshotSkip { get; set; }

    /// <summary>
    /// For contrast findings, the text colour the engine measured as <c>#rrggbb</c>; empty for other rules, when the
    /// engine could not tell, or for findings stored before colours were kept.
    /// </summary>
    public string? ForegroundColor { get; set; }

    /// <summary>For contrast findings, the background colour the engine measured as <c>#rrggbb</c>.</summary>
    public string? BackgroundColor { get; set; }

    /// <summary>Longest stored colour value.</summary>
    public const int ColorMaxLength = 16;

    /// <summary>The rules whose findings carry the measured colours.</summary>
    public static readonly IReadOnlyList<string> ContrastRules = ["color-contrast", "color-contrast-enhanced"];
}
