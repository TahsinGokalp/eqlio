using System.Collections.Frozen;

namespace Eqlio.Core.Rules;

/// <summary>
/// Eqlio's own keyboard rules (<c>docs/keyboard-checks.md</c>): checks the scanner makes by pressing Tab through a
/// page, which the rule engine cannot make. Read from <c>web/src/rules/locales/keyboard.json</c>, which also holds
/// their names and descriptions in the other interface languages. See <see cref="OwnRules"/>.
/// </summary>
public static class KeyboardRules
{
    public const string Prefix = "keyboard-";

    public const string FocusVisible = "keyboard-focus-visible";
    public const string FocusObscured = "keyboard-focus-obscured";
    public const string Trap = "keyboard-trap";
    public const string SkipLink = "keyboard-skip-link";
    public const string FocusOrder = "keyboard-focus-order";
    public const string Unreachable = "keyboard-unreachable";

    private static readonly OwnRuleFile File = new("Eqlio.RuleTexts.keyboard.json");

    /// <summary>The rules as a rule engine would describe them, with their English texts.</summary>
    public static IReadOnlyList<EngineRuleInfo> Rules { get; } = File.Rules;

    public static IReadOnlySet<string> Ids { get; } = File.Ids.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Whether the rule is one of these, which the scanner runs itself rather than the rule engine.</summary>
    public static bool IsKeyboardRule(string ruleId) => Ids.Contains(ruleId);

    /// <summary>The rules' names and descriptions in <paramref name="language"/>, in the shape of the engine's locale files.</summary>
    internal static Dictionary<string, (string? Help, string? Description)> Texts(string language) => File.Texts(language);
}
