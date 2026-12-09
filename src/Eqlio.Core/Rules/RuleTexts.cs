using System.Collections.Frozen;
using System.Text.Json;

namespace Eqlio.Core.Rules;

/// <summary>A rule text to show, and the language it is in when that is not the language asked for.</summary>
/// <param name="Lang"><c>en</c> when no translation was found and the engine's English text is shown; otherwise null.</param>
public sealed record ShownRuleText(string Text, string? Lang);

/// <summary>
/// Rule names and descriptions in English, Turkish, German, French, Spanish, Italian, Dutch, Portuguese and Polish, read from the same files as the web interface
/// (<c>web/src/rules/locales</c>, embedded at build time): Turkish is Eqlio's translation of the rule engine, the others
/// are the engine's own translations with Eqlio's corrections over them. Scans keep the engine's English texts; a text without
/// a translation is shown in English. Eqlio's own rules take their texts from <see cref="OwnRules"/>. Also knows which rules have a help page in the interface.
/// </summary>
public static class RuleTexts
{
    private const string HelpPrefix = "Eqlio.RuleHelp.";

    private static readonly FrozenDictionary<string, FrozenDictionary<string, (string? Help, string? Description)>> Texts =
        new Dictionary<string, FrozenDictionary<string, (string? Help, string? Description)>>
        {
            ["tr"] = Merge(Read("Eqlio.RuleTexts.tr.json"), OwnRules.Texts("tr")),
            ["de"] = Merge(Read("Eqlio.RuleTexts.engine.de.json"), Read("Eqlio.RuleTexts.de.json"), OwnRules.Texts("de")),
            ["fr"] = Merge(Read("Eqlio.RuleTexts.engine.fr.json"), Read("Eqlio.RuleTexts.fr.json"), OwnRules.Texts("fr")),
            ["es"] = Merge(Read("Eqlio.RuleTexts.engine.es.json"), Read("Eqlio.RuleTexts.es.json"), OwnRules.Texts("es")),
            ["it"] = Merge(Read("Eqlio.RuleTexts.engine.it.json"), Read("Eqlio.RuleTexts.it.json"), OwnRules.Texts("it")),
            ["nl"] = Merge(Read("Eqlio.RuleTexts.engine.nl.json"), Read("Eqlio.RuleTexts.nl.json"), OwnRules.Texts("nl")),
            ["pt"] = Merge(Read("Eqlio.RuleTexts.engine.pt.json"), Read("Eqlio.RuleTexts.pt.json"), OwnRules.Texts("pt")),
            ["pl"] = Merge(Read("Eqlio.RuleTexts.engine.pl.json"), Read("Eqlio.RuleTexts.pl.json"), OwnRules.Texts("pl")),
        }.ToFrozenDictionary();

    private static readonly FrozenSet<string> HelpPages = typeof(RuleTexts).Assembly
        .GetManifestResourceNames()
        .Where(name => name.StartsWith(HelpPrefix, StringComparison.Ordinal))
        .Select(name => name[HelpPrefix.Length..])
        .ToFrozenSet(StringComparer.Ordinal);

    /// <summary>The ids of the rules that have a help page (<c>/rules/&lt;id&gt;/help</c>) in the interface.</summary>
    public static IReadOnlySet<string> RulesWithHelpPage => HelpPages;

    /// <summary>The rule's short name in <paramref name="language"/>, or <paramref name="english"/> marked as English.</summary>
    public static ShownRuleText Help(string language, string ruleId, string english) =>
        Find(language, ruleId, english, texts => texts.Help);

    /// <summary>What the rule checks in <paramref name="language"/>, or <paramref name="english"/> marked as English.</summary>
    public static ShownRuleText Description(string language, string ruleId, string english) =>
        Find(language, ruleId, english, texts => texts.Description);

    /// <summary>The number of rules with a name or description in <paramref name="language"/>, for tests.</summary>
    public static int Count(string language) => Texts.TryGetValue(language, out var texts) ? texts.Count : 0;

    /// <summary>The English help page of the rule as Markdown, without its front matter; null when it has none.</summary>
    public static string? HelpMarkdown(string ruleId)
    {
        if (!HelpPages.Contains(ruleId))
        {
            return null;
        }

        using var stream = typeof(RuleTexts).Assembly.GetManifestResourceStream(HelpPrefix + ruleId);
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        var text = reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
        if (text.StartsWith("---\n", StringComparison.Ordinal) && text.IndexOf("\n---\n", 4, StringComparison.Ordinal) is var end and > 0)
        {
            text = text[(end + 5)..];
        }

        return text.Trim();
    }

    /// <summary>The address of the rule's help page under the installation's address, or null when it has none.</summary>
    public static string? HelpPageUrl(string? installationUrl, string ruleId) =>
        installationUrl is { Length: > 0 } && HelpPages.Contains(ruleId)
            ? $"{installationUrl.TrimEnd('/')}/rules/{Uri.EscapeDataString(ruleId)}/help"
            : null;

    private static ShownRuleText Find(
        string language, string ruleId, string english, Func<(string? Help, string? Description), string?> field)
    {
        if (language == "en")
        {
            return new ShownRuleText(english, null);
        }

        return Texts.TryGetValue(language, out var texts) && texts.TryGetValue(ruleId, out var text) &&
               field(text) is { Length: > 0 } translated && !string.IsNullOrWhiteSpace(translated)
            ? new ShownRuleText(translated, null)
            : new ShownRuleText(english, "en");
    }

    /// <summary>The <c>rules</c> object of a file in the engine's locale format.</summary>
    private static Dictionary<string, (string? Help, string? Description)> Read(string resource)
    {
        using var stream = typeof(RuleTexts).Assembly.GetManifestResourceStream(resource)
                           ?? throw new InvalidOperationException($"The rule texts {resource} are not built in.");
        using var document = JsonDocument.Parse(stream);
        var rules = new Dictionary<string, (string?, string?)>(StringComparer.Ordinal);
        if (document.RootElement.TryGetProperty("rules", out var list))
        {
            foreach (var rule in list.EnumerateObject())
            {
                rules[rule.Name] = (String(rule.Value, "help"), String(rule.Value, "description"));
            }
        }

        return rules;

        static string? String(JsonElement rule, string name) =>
            rule.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    /// <summary>Later sources replace earlier ones field by field, as in the interface.</summary>
    private static FrozenDictionary<string, (string? Help, string? Description)> Merge(
        params Dictionary<string, (string? Help, string? Description)>[] sources)
    {
        var merged = new Dictionary<string, (string? Help, string? Description)>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            foreach (var (ruleId, text) in source)
            {
                var before = merged.GetValueOrDefault(ruleId);
                merged[ruleId] = (text.Help ?? before.Help, text.Description ?? before.Description);
            }
        }

        return merged.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
