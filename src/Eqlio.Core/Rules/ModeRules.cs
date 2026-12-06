using System.Collections.Frozen;

namespace Eqlio.Core.Rules;

/// <summary>
/// Eqlio's own rules of the extra modes (<c>docs/display-modes.md</c>): checks the scanner makes with reduced motion
/// and forced colours emulated. Read from <c>web/src/rules/locales/modes.json</c>, which also holds their names and
/// descriptions in the other interface languages. The dark mode runs the rule engine's contrast rules instead, and the
/// forced colours mode also repeats <see cref="KeyboardRules.FocusVisible"/>. See <see cref="OwnRules"/>.
/// </summary>
public static class ModeRules
{
    /// <summary>2.2.2 Pause, Stop, Hide and 2.3.3 Animation from Interactions: motion that ignores the preference.</summary>
    public const string ReducedMotion = "reduced-motion";

    /// <summary>1.4.11 Non-text Contrast: control edges and icons that forced colours wipe out.</summary>
    public const string ForcedColorsVisibility = "forced-colors-visibility";

    private static readonly OwnRuleFile File = new("Eqlio.RuleTexts.modes.json");

    /// <summary>The rules as a rule engine would describe them, with their English texts.</summary>
    public static IReadOnlyList<EngineRuleInfo> Rules { get; } = File.Rules;

    public static IReadOnlySet<string> Ids { get; } = File.Ids.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Whether the rule is one of these, which the scanner runs itself rather than the rule engine.</summary>
    public static bool IsModeRule(string ruleId) => Ids.Contains(ruleId);

    /// <summary>The rules' names and descriptions in <paramref name="language"/>, in the shape of the engine's locale files.</summary>
    internal static Dictionary<string, (string? Help, string? Description)> Texts(string language) => File.Texts(language);
}
