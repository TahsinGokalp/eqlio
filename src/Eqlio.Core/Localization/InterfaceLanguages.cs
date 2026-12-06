using System.Globalization;

namespace Eqlio.Core.Localization;

/// <summary>
/// The languages of the interface, the reports, the e-mails and the command line: one list, so that a new language is
/// added in one place. Accessibility statements have their own languages (<see cref="Statements.StatementRules.Languages"/>).
/// </summary>
public static class InterfaceLanguages
{
    public const string Default = "en";

    /// <summary>The language codes, English (the source) first.</summary>
    public static readonly IReadOnlyList<string> All = ["en", "tr", "de", "fr", "es", "it", "nl", "pt", "pl"];

    private static readonly IReadOnlyDictionary<string, CultureInfo> Cultures = new Dictionary<string, CultureInfo>
    {
        ["en"] = CultureOrInvariant("en-GB"),
        ["tr"] = CultureOrInvariant("tr-TR"),
        ["de"] = CultureOrInvariant("de-DE"),
        ["fr"] = CultureOrInvariant("fr-FR"),
        ["es"] = CultureOrInvariant("es-ES"),
        ["it"] = CultureOrInvariant("it-IT"),
        ["nl"] = CultureOrInvariant("nl-NL"),
        ["pt"] = CultureOrInvariant("pt-PT"),
        ["pl"] = CultureOrInvariant("pl-PL"),
    };

    /// <summary>
    /// What goes between a label and its value ("Pages: 3"): French puts a no-break space before the colon.
    /// </summary>
    public static string Colon(string? language) => language == "fr" ? "\u00a0: " : ": ";

    public static bool IsSupported(string? language) => language is not null && Cultures.ContainsKey(language);

    /// <summary><paramref name="language"/> when it is supported, English otherwise.</summary>
    public static string OrDefault(string? language) => IsSupported(language) ? language! : Default;

    /// <summary>
    /// The culture dates and numbers are written in; British English for an unknown language. The invariant culture
    /// when the process has no culture data (the command-line tool).
    /// </summary>
    public static CultureInfo Culture(string? language) => Cultures[OrDefault(language)];

    /// <summary>
    /// The named culture, or the invariant culture where the process has no culture data: the command-line tool runs
    /// with invariant globalization, where asking for a named culture throws.
    /// </summary>
    private static CultureInfo CultureOrInvariant(string name)
    {
        try
        {
            return CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
