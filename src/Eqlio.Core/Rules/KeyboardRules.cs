using System.Collections.Frozen;
using System.Text.Json;

namespace Eqlio.Core.Rules;

/// <summary>
/// Eqlio's own keyboard rules (<c>docs/keyboard-checks.md</c>): checks the scanner makes by pressing Tab through a
/// page, which the rule engine cannot make. They are added to every rule catalog next to the engine's rules, so their
/// findings are issues like any other. Read from <c>web/src/rules/locales/keyboard.json</c>, which also holds their
/// names and descriptions in the other interface languages.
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

    private static readonly Definition[] Definitions = Read();

    /// <summary>The rules as a rule engine would describe them, with their English texts.</summary>
    public static IReadOnlyList<EngineRuleInfo> Rules { get; } = [.. Definitions.Select(d => new EngineRuleInfo(
        d.Id, d.Impact, true, d.Tags, d.Help.GetValueOrDefault("en") ?? d.Id, d.Description.GetValueOrDefault("en"), null))];

    public static IReadOnlySet<string> Ids { get; } = Definitions.Select(d => d.Id).ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Whether the rule is one of these, which the scanner runs itself rather than the rule engine.</summary>
    public static bool IsKeyboardRule(string ruleId) => Ids.Contains(ruleId);

    /// <summary>The rules' names and descriptions in <paramref name="language"/>, in the shape of the engine's locale files.</summary>
    internal static Dictionary<string, (string? Help, string? Description)> Texts(string language) =>
        Definitions.ToDictionary(
            d => d.Id,
            d => (d.Help.GetValueOrDefault(language), d.Description.GetValueOrDefault(language)),
            StringComparer.Ordinal);

    private static Definition[] Read()
    {
        using var stream = typeof(KeyboardRules).Assembly.GetManifestResourceStream("Eqlio.RuleTexts.keyboard.json")
                           ?? throw new InvalidOperationException("The keyboard rules are not built in.");
        using var document = JsonDocument.Parse(stream);
        return
        [
            .. document.RootElement.GetProperty("rules").EnumerateObject().Select(rule => new Definition(
                rule.Name,
                rule.Value.GetProperty("impact").GetString()!,
                [.. rule.Value.GetProperty("tags").EnumerateArray().Select(tag => tag.GetString()!)],
                Strings(rule.Value.GetProperty("help")),
                Strings(rule.Value.GetProperty("description")))),
        ];

        static Dictionary<string, string> Strings(JsonElement value) =>
            value.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!, StringComparer.Ordinal);
    }

    private sealed record Definition(
        string Id, string Impact, string[] Tags, Dictionary<string, string> Help, Dictionary<string, string> Description);
}
