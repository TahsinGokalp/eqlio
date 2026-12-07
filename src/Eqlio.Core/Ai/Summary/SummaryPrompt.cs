using Eqlio.Core.Scoring;

namespace Eqlio.Core.Ai.Summary;

/// <summary>
/// Builds the prompt for a scan summary. The model gets only <see cref="SummaryFacts"/> as JSON, never anything taken
/// from the site. It is told to use no number that is not in the data and to make no claim of conformance; the answer
/// is checked for both (<see cref="SummaryCheck"/>), and a failing answer is sent back with the reason once more.
/// </summary>
public static class SummaryPrompt
{
    /// <summary>Raised whenever the instructions or the facts sent change.</summary>
    public const int Version = 1;

    public const int MaxTokens = 900;

    private static readonly Dictionary<string, Words> Languages = new()
    {
        ["en"] = new(
            "English",
            ["Most important issues", "Who is affected most", "Three fixes that gain the most", "Change since the last scan"],
            new()
            {
                ["blind"] = "blind people and screen reader users",
                ["lowVision"] = "people with low vision",
                ["colour"] = "people with colour blindness",
                ["deaf"] = "deaf and hard of hearing people",
                ["motor"] = "people who use a keyboard or other input instead of a mouse",
                ["cognitive"] = "people with cognitive or learning disabilities",
                ["seizures"] = "people prone to seizures",
            },
            ["critical", "serious", "moderate", "minor"]),
        ["tr"] = new(
            "Turkish",
            ["En önemli sorunlar", "En çok etkilenenler", "En çok kazandıran üç düzeltme", "Son taramadan bu yana değişim"],
            new()
            {
                ["blind"] = "görme engelliler ve ekran okuyucu kullananlar",
                ["lowVision"] = "az görenler",
                ["colour"] = "renk körleri",
                ["deaf"] = "işitme engelliler",
                ["motor"] = "fare yerine klavye ya da başka bir girdi kullananlar",
                ["cognitive"] = "bilişsel ya da öğrenme güçlüğü olanlar",
                ["seizures"] = "nöbet riski olanlar",
            },
            ["kritik", "ciddi", "orta", "küçük"]),
        ["de"] = new(
            "German",
            ["Wichtigste Probleme", "Wer am stärksten betroffen ist", "Drei Korrekturen mit der größten Wirkung", "Veränderung seit dem letzten Scan"],
            new()
            {
                ["blind"] = "blinde Menschen und Nutzende von Screenreadern",
                ["lowVision"] = "Menschen mit Sehbehinderung",
                ["colour"] = "Menschen mit Farbenblindheit",
                ["deaf"] = "gehörlose und schwerhörige Menschen",
                ["motor"] = "Menschen, die Tastatur oder andere Eingaben statt einer Maus nutzen",
                ["cognitive"] = "Menschen mit kognitiven oder Lernbeeinträchtigungen",
                ["seizures"] = "Menschen mit Anfallsrisiko",
            },
            ["kritisch", "schwerwiegend", "mittel", "gering"]),
        ["fr"] = new(
            "French",
            ["Problèmes les plus importants", "Qui est le plus concerné", "Trois corrections les plus utiles", "Évolution depuis la dernière analyse"],
            new()
            {
                ["blind"] = "les personnes aveugles et les utilisateurs de lecteurs d'écran",
                ["lowVision"] = "les personnes malvoyantes",
                ["colour"] = "les personnes daltoniennes",
                ["deaf"] = "les personnes sourdes et malentendantes",
                ["motor"] = "les personnes qui utilisent un clavier ou un autre moyen de saisie au lieu d'une souris",
                ["cognitive"] = "les personnes ayant des troubles cognitifs ou des troubles de l'apprentissage",
                ["seizures"] = "les personnes sujettes aux crises d'épilepsie",
            },
            ["critique", "grave", "modéré", "mineur"]),
        ["es"] = new(
            "Spanish",
            ["Problemas más importantes", "A quién afecta más", "Tres correcciones con mayor efecto", "Cambios desde el último análisis"],
            new()
            {
                ["blind"] = "las personas ciegas y los usuarios de lectores de pantalla",
                ["lowVision"] = "las personas con baja visión",
                ["colour"] = "las personas con daltonismo",
                ["deaf"] = "las personas sordas y con discapacidad auditiva",
                ["motor"] = "las personas que usan el teclado u otro medio de entrada en lugar del ratón",
                ["cognitive"] = "las personas con discapacidad cognitiva o dificultades de aprendizaje",
                ["seizures"] = "las personas con riesgo de convulsiones",
            },
            ["crítico", "grave", "moderado", "leve"]),
        ["pl"] = new(
            "Polish",
            ["Najważniejsze problemy", "Kogo najbardziej dotyczą", "Trzy poprawki o największym efekcie", "Zmiany od ostatniego skanowania"],
            new()
            {
                ["blind"] = "osoby niewidome i użytkownicy czytników ekranu",
                ["lowVision"] = "osoby słabowidzące",
                ["colour"] = "osoby z zaburzeniami widzenia barw",
                ["deaf"] = "osoby głuche i słabosłyszące",
                ["motor"] = "osoby, które zamiast myszy używają klawiatury lub innego sposobu wprowadzania",
                ["cognitive"] = "osoby z niepełnosprawnością poznawczą lub trudnościami w uczeniu się",
                ["seizures"] = "osoby podatne na napady padaczkowe",
            },
            ["krytyczny", "poważny", "umiarkowany", "drobny"]),
        ["it"] = new(
            "Italian",
            ["Problemi più importanti", "Chi è più colpito", "Tre correzioni con il maggior effetto", "Modifiche dall'ultima scansione"],
            new()
            {
                ["blind"] = "le persone cieche e chi usa uno screen reader",
                ["lowVision"] = "le persone ipovedenti",
                ["colour"] = "le persone daltoniche",
                ["deaf"] = "le persone sorde e con disabilità uditiva",
                ["motor"] = "le persone che usano la tastiera o un altro dispositivo di input al posto del mouse",
                ["cognitive"] = "le persone con disabilità cognitive o disturbi dell'apprendimento",
                ["seizures"] = "le persone a rischio di crisi epilettiche",
            },
            ["critico", "grave", "moderato", "lieve"]),
        ["pt"] = new(
            "European Portuguese (as written in Portugal)",
            ["Problemas mais importantes", "Quem é mais afetado", "Três correções com maior ganho", "Alterações desde a última análise"],
            new()
            {
                ["blind"] = "as pessoas cegas e os utilizadores de leitores de ecrã",
                ["lowVision"] = "as pessoas com baixa visão",
                ["colour"] = "as pessoas com daltonismo",
                ["deaf"] = "as pessoas surdas e com deficiência auditiva",
                ["motor"] = "as pessoas que usam o teclado ou outro meio de entrada em vez do rato",
                ["cognitive"] = "as pessoas com deficiência cognitiva ou dificuldades de aprendizagem",
                ["seizures"] = "as pessoas com risco de convulsões",
            },
            ["crítico", "grave", "moderado", "menor"]),
        ["nl"] = new(
            "Dutch",
            ["Belangrijkste problemen", "Wie het meest wordt getroffen", "Drie oplossingen die het meest opleveren", "Verandering sinds de vorige scan"],
            new()
            {
                ["blind"] = "blinde gebruikers en gebruikers van schermlezers",
                ["lowVision"] = "slechtziende mensen",
                ["colour"] = "mensen met een kleurenzienstoornis",
                ["deaf"] = "dove en slechthorende mensen",
                ["motor"] = "mensen die een toetsenbord of een ander invoermiddel gebruiken in plaats van een muis",
                ["cognitive"] = "mensen met een cognitieve beperking of leerstoornis",
                ["seizures"] = "mensen die vatbaar zijn voor aanvallen",
            },
            ["kritiek", "ernstig", "matig", "gering"]),
    };

    private sealed record Words(string Name, string[] Headings, Dictionary<string, string> Groups, string[] Severities);

    public static IReadOnlyCollection<string> SupportedLanguages => Languages.Keys;

    private static Words For(string language) => Languages.GetValueOrDefault(language, Languages["en"]);

    /// <summary>A user group (see <see cref="Issues.UserGroups"/>) named in <paramref name="language"/>.</summary>
    public static string GroupName(string group, string language) => For(language).Groups.GetValueOrDefault(group, group);

    public static string SeverityName(Severity severity, string language) => For(language).Severities[(int)severity];

    /// <summary>The section headings the summary is asked to use, in order.</summary>
    public static IReadOnlyList<string> Headings(string language) => For(language).Headings;

    public static AiPrompt Build(SummaryFacts facts, string language) =>
        new(System(language), [AiMessage.User(User(facts, language))], MaxTokens);

    /// <summary>The conversation once more, with the rejected answer and why it was rejected.</summary>
    public static AiPrompt Retry(AiPrompt prompt, string rejected, SummaryCheckResult result, string language)
    {
        var reasons = new List<string>();
        if (result.UnknownNumbers.Count > 0)
        {
            reasons.Add($"it contains numbers that are not in the data: {string.Join(", ", result.UnknownNumbers)}");
        }

        if (result.ConformanceClaims.Count > 0)
        {
            reasons.Add($"it says something about conformance or compliance: {string.Join(", ", result.ConformanceClaims.Select(c => $"\"{c}\""))}");
        }

        if (result.Empty)
        {
            reasons.Add("it is empty");
        }

        var correction = $"""
            This summary cannot be used because {string.Join("; and ", reasons)}. Write the whole summary again in
            {For(language).Name}. Copy every number exactly from the data; do not compute, round, add up or estimate
            any number, and leave out a number rather than guess it. Do not write dates or percentages. Do not say
            anything about conformance, compliance or meeting a standard or a law.
            """;
        return prompt with { Messages = [.. prompt.Messages, AiMessage.Assistant(rejected), AiMessage.User(correction)] };
    }

    private static string System(string language)
    {
        var words = For(language);
        return $"""
            You write short summaries of automated web accessibility scans for managers who are not accessibility
            experts. You are given the scan's results as JSON data; it is all you know about the site.

            Write in {words.Name}, in plain words, as plain text: no Markdown symbols, no tables, no code. Write four
            short sections, each starting with its heading on its own line, exactly as written here:
            {words.Headings[0]}
            {words.Headings[1]}
            {words.Headings[2]}
            {words.Headings[3]}
            Under each heading write two to four sentences. Under the first, name the most important issues (by
            priority) and why they matter. Under the second, name the groups of people most affected. Under the third,
            name the fixes in "fixesThatGainMost" and how many points each would add to the score; if the list is
            empty, say that fixing the issues above helps most. Under the fourth, describe the change since the last
            scan; if "compared" is false, say there was no earlier scan to compare with. Stay under 300 words.

            Numbers: use only numbers that appear in the data, written exactly as they appear there (whole numbers
            as digits). Never compute, add up, round or estimate a number, never write a percentage or a date, and
            do not number the sections or the fixes. When unsure of a number, leave it out.

            The scan is automated: it finds some problems, not all, and a person still has to check the rest. Never
            say or suggest that the site is or is not compliant, conformant, meets or fails a standard, a law or WCAG,
            or is fully accessible; describe the problems found and what fixing them would change.
            """;
    }

    private static string User(SummaryFacts facts, string language) =>
        $"""
        The scan's results:

        {facts.ToJson()}

        Write the summary in {For(language).Name}, in the four sections described.
        """;
}
