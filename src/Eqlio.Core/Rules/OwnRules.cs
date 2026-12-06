using System.Text.Json;

namespace Eqlio.Core.Rules;

/// <summary>
/// Eqlio's own rules: checks the scanner makes itself, which the rule engine cannot make, by pressing Tab through a
/// page (<see cref="KeyboardRules"/>), by changing its layout (<see cref="LayoutRules"/>) or by emulating a
/// preference such as reduced motion (<see cref="ModeRules"/>). They are added to every
/// rule catalog next to the engine's rules, so their findings are issues like any other.
/// </summary>
public static class OwnRules
{
    /// <summary>The rules as a rule engine would describe them, with their English texts.</summary>
    public static IReadOnlyList<EngineRuleInfo> Rules { get; } = [.. KeyboardRules.Rules, .. LayoutRules.Rules, .. ModeRules.Rules];

    /// <summary>Whether the rule is one of Eqlio's own, which the scanner runs itself rather than the rule engine.</summary>
    public static bool IsOwnRule(string ruleId) => KeyboardRules.IsKeyboardRule(ruleId) || LayoutRules.IsLayoutRule(ruleId) || ModeRules.IsModeRule(ruleId);

    /// <summary>The rules' names and descriptions in <paramref name="language"/>, in the shape of the engine's locale files.</summary>
    internal static Dictionary<string, (string? Help, string? Description)> Texts(string language) =>
        KeyboardRules.Texts(language).Concat(LayoutRules.Texts(language)).Concat(ModeRules.Texts(language)).ToDictionary(StringComparer.Ordinal);
}

/// <summary>
/// A file of Eqlio's own rules (<c>web/src/rules/locales/*.json</c>, embedded at build time): each rule's severity,
/// tags, and name and description in every interface language. The interface reads the same file.
/// </summary>
internal sealed class OwnRuleFile
{
    private readonly Definition[] _definitions;

    public OwnRuleFile(string resource)
    {
        using var stream = typeof(OwnRuleFile).Assembly.GetManifestResourceStream(resource)
                           ?? throw new InvalidOperationException($"The rules {resource} are not built in.");
        using var document = JsonDocument.Parse(stream);
        _definitions =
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

    public IReadOnlyList<EngineRuleInfo> Rules => [.. _definitions.Select(d => new EngineRuleInfo(
        d.Id, d.Impact, true, d.Tags, d.Help.GetValueOrDefault("en") ?? d.Id, d.Description.GetValueOrDefault("en"), null))];

    public IEnumerable<string> Ids => _definitions.Select(d => d.Id);

    public Dictionary<string, (string? Help, string? Description)> Texts(string language) =>
        _definitions.ToDictionary(
            d => d.Id,
            d => (d.Help.GetValueOrDefault(language), d.Description.GetValueOrDefault(language)),
            StringComparer.Ordinal);

    private sealed record Definition(
        string Id, string Impact, string[] Tags, Dictionary<string, string> Help, Dictionary<string, string> Description);
}
