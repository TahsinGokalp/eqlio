using System.Collections.Frozen;

namespace Eqlio.Core.Rules;

/// <summary>
/// Eqlio's own layout rules (<c>docs/layout-checks.md</c>): checks the scanner makes by narrowing, zooming and
/// re-spacing a page and by measuring its controls. Read from <c>web/src/rules/locales/layout.json</c>, which also
/// holds their names and descriptions in the other interface languages. See <see cref="OwnRules"/>.
/// </summary>
public static class LayoutRules
{
    public const string Prefix = "layout-";

    /// <summary>1.4.10 Reflow: sideways scrolling or cut-off content at 320 CSS pixels.</summary>
    public const string Reflow = "layout-reflow";

    /// <summary>1.4.12 Text Spacing: text cut off or overlapping with the criterion's spacing.</summary>
    public const string TextSpacing = "layout-text-spacing";

    /// <summary>1.4.4 Resize Text: text cut off or overlapping at 200 % zoom.</summary>
    public const string ResizeText = "layout-resize-text";

    /// <summary>2.5.8 Target Size (Minimum), for the elements the rule engine's <c>target-size</c> rule does not judge.</summary>
    public const string TargetSize = "layout-target-size";

    /// <summary>2.5.5 Target Size (Enhanced), level AAA: controls smaller than 44 by 44 CSS pixels.</summary>
    public const string TargetSizeEnhanced = "layout-target-size-enhanced";

    /// <summary>The rule engine's rule for the same criterion as <see cref="TargetSize"/>.</summary>
    public const string EngineTargetSize = "target-size";

    private static readonly OwnRuleFile File = new("Eqlio.RuleTexts.layout.json");

    /// <summary>The rules as a rule engine would describe them, with their English texts.</summary>
    public static IReadOnlyList<EngineRuleInfo> Rules { get; } = File.Rules;

    public static IReadOnlySet<string> Ids { get; } = File.Ids.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Whether the rule is one of these, which the scanner runs itself rather than the rule engine.</summary>
    public static bool IsLayoutRule(string ruleId) => Ids.Contains(ruleId);

    /// <summary>The rules' names and descriptions in <paramref name="language"/>, in the shape of the engine's locale files.</summary>
    internal static Dictionary<string, (string? Help, string? Description)> Texts(string language) => File.Texts(language);
}
