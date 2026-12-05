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
    public static readonly IReadOnlyList<string> All = ["en", "tr", "de", "fr", "es"];

    private static readonly IReadOnlyDictionary<string, CultureInfo> Cultures = new Dictionary<string, CultureInfo>
    {
        ["en"] = CultureInfo.GetCultureInfo("en-GB"),
        ["tr"] = CultureInfo.GetCultureInfo("tr-TR"),
        ["de"] = CultureInfo.GetCultureInfo("de-DE"),
        ["fr"] = CultureInfo.GetCultureInfo("fr-FR"),
        ["es"] = CultureInfo.GetCultureInfo("es-ES"),
    };

    /// <summary>
    /// What goes between a label and its value ("Pages: 3"): French puts a no-break space before the colon.
    /// </summary>
    public static string Colon(string? language) => language == "fr" ? "\u00a0: " : ": ";

    public static bool IsSupported(string? language) => language is not null && Cultures.ContainsKey(language);

    /// <summary><paramref name="language"/> when it is supported, English otherwise.</summary>
    public static string OrDefault(string? language) => IsSupported(language) ? language! : Default;

    /// <summary>The culture dates and numbers are written in; British English for an unknown language.</summary>
    public static CultureInfo Culture(string? language) => Cultures[OrDefault(language)];
}
