using System.Globalization;
using System.Text.RegularExpressions;

namespace Eqlio.Core.Ai.Summary;

/// <param name="UnknownNumbers">Numbers in the summary that are not in the facts, as written.</param>
/// <param name="ConformanceClaims">Phrases that state or deny conformance, as written.</param>
public sealed record SummaryCheckResult(IReadOnlyList<string> UnknownNumbers, IReadOnlyList<string> ConformanceClaims, bool Empty)
{
    public bool Passed => !Empty && UnknownNumbers.Count == 0 && ConformanceClaims.Count == 0;
}

/// <summary>
/// Checks a model's summary before it is shown: every number in it must appear in the facts it was given, and it may
/// not state or deny conformance in any of the interface languages. Numbers written as words are not checked.
/// </summary>
public static partial class SummaryCheck
{
    public static SummaryCheckResult Check(string text, SummaryFacts facts) => Check(text, facts.Numbers());

    public static SummaryCheckResult Check(string text, IReadOnlySet<string> allowed)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new SummaryCheckResult([], [], true);
        }

        // A list's numbering at the start of a line ("1. ", "2) ") is not a figure.
        var body = Numbering().Replace(text, string.Empty);
        var unknown = Number().Matches(body)
            .Select(m => m.Value)
            .Where(value => !Allowed(value, allowed))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var claims = Conformance().Matches(text)
            .Select(m => m.Value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new SummaryCheckResult(unknown, claims, false);
    }

    /// <summary>
    /// Every number in <paramref name="text"/> in the forms <see cref="Check(string, IReadOnlySet{string})"/> accepts:
    /// as written, with a decimal comma as a point, without leading zeros and without thousands separators.
    /// </summary>
    public static HashSet<string> NumbersIn(string text)
    {
        var numbers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in Number().Matches(text).Select(m => m.Value))
        {
            numbers.Add(value);
            numbers.Add(value.Replace(',', '.'));
            var digits = new string([.. value.Where(char.IsAsciiDigit)]);
            if (value.All(char.IsAsciiDigit) || Thousands().IsMatch(value))
            {
                numbers.Add(digits.TrimStart('0') is { Length: > 0 } trimmed ? trimmed : "0");
            }
        }

        return numbers;
    }

    /// <summary>The phrases in <paramref name="text"/> that state or deny conformance, as written.</summary>
    public static IReadOnlyList<string> ConformanceClaims(string text) =>
        [.. Conformance().Matches(text).Select(m => m.Value.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)];

    private static bool Allowed(string value, IReadOnlySet<string> allowed)
    {
        if (allowed.Contains(value) || allowed.Contains(value.Replace(',', '.')))
        {
            return true;
        }

        // 1,234 or 1.234 or 1 234: a whole number with thousands separators.
        if (Thousands().IsMatch(value))
        {
            var digits = new string([.. value.Where(char.IsAsciiDigit)]);
            return allowed.Contains(digits.TrimStart('0') is { Length: > 0 } trimmed ? trimmed : "0");
        }

        // 007 is 7.
        return value.All(char.IsAsciiDigit)
               && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
               && allowed.Contains(number.ToString(CultureInfo.InvariantCulture));
    }

    // A no-break space (U+00A0) or narrow no-break space (U+202F) before three digits separates thousands, as French
    // and Polish write them ("1 234").
    [GeneratedRegex(@"\d+(?:[.,]\d+|[\u00A0\u202F]\d{3}(?!\d))*", RegexOptions.CultureInvariant)]
    private static partial Regex Number();

    [GeneratedRegex(@"^\d{1,3}(?:[.,   ]\d{3})+$", RegexOptions.CultureInvariant)]
    private static partial Regex Thousands();

    [GeneratedRegex(@"^[ \t]*\d{1,2}[.)][ \t]+", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Numbering();

    /// <summary>
    /// Words that state or deny conformance: compliant, conform(s/ance), meets/fails WCAG or a standard, fully
    /// accessible; uyumlu, uyum, standardı karşılıyor; konform, Konformität, erfüllt/entspricht WCAG or a norm,
    /// vollständig barrierefrei; conforme, conformité, respecte/satisfait aux WCAG, au RGAA, à une norme or à des
    /// exigences, entièrement/totalement/pleinement accessible; conforme, conformidad, cumple/satisface las WCAG, una
    /// norma or los requisitos, (in)cumplimiento, totalmente/plenamente accesible; conforme, conformità, rispetta/soddisfa le WCAG, una norma or i requisiti, (in)ottemperanza, pienamente/totalmente accessibile; voldoet/voldoen aan WCAG, een norm, de
    /// eisen or de wet, naleving, volledig toegankelijk; cumpre/satisfaz/respeita as WCAG, uma norma or os requisitos,
    /// (in)cumprimento, totalmente/plenamente acessível.
    /// Polish: zgodny, zgodność, niezgodność (not "zgodnie"), spełnia WCAG, normy, wymagania or przepisy, w pełni/całkowicie
    /// dostępny.
    /// </summary>
    [GeneratedRegex(
        @"\b(?:non-?)?complian\w*|\bconform\w*|\b(?:meets?|meeting|satisf(?:y|ies)|fails?|passes)\s+(?:all\s+)?(?:the\s+)?(?:wcag|standards?|requirements?|law|regulations?|legal)\w*|\bfully\s+accessible\b|\buyum\w*|\b\w*standart\w*\s+(?:\w+\s+)?karşıl\w*|\bgereklilik\w*\s+(?:\w+\s+)?karşıl\w*|\btamamen\s+erişilebilir\w*|\bkonform\w*|\bkonformität\w*|\b(?:erfüllt|erfüllen|entspricht|entsprechen)\s+(?:\w+\s+)?(?:wcag|norm|standard|anforderung|gesetz|richtlinie)\w*|\bvollständig\s+barrierefrei\w*|\b(?:respecte|respectent|respecter|satisfait|satisfont|satisfaire|remplit|remplissent|remplir)\s+(?:\w+\s+){0,3}?(?:wcag|rgaa|normes?|standards?|exigences?|loi|lois|réglementations?|référentiels?)\b|\b(?:entièrement|totalement|pleinement|parfaitement)\s+accessibles?\b|\b(?:cumple|cumplen|cumplir|satisface|satisfacen|satisfacer)\s+(?:\w+\s+){0,3}?(?:wcag|normas?|normativas?|estándar|estándares|requisitos?|ley|leyes|reglamentos?)\b|\b(?:in)?cumplimiento\b|\b(?:totalmente|completamente|plenamente|perfectamente)\s+accesibles?\b|\b(?:rispetta|rispettano|rispettare|soddisfa|soddisfano|soddisfare|ottempera|ottemperano)\s+(?:\w+\s+){0,3}?(?:wcag|norme|norma|standard|requisiti|requisito|legge|leggi|normativa|normative|regolamenti|regolamento)\b|\b(?:in)?ottemperanza\b|\b(?:pienamente|completamente|totalmente|perfettamente|interamente)\s+accessibil[ei]\b|\b(?:voldoet|voldoen|voldeed|voldeden|voldaan)\s+(?:\w+\s+){0,4}?(?:wcag|normen|norm|standaarden|standaard|eisen|eis|wet|wetten|wetgeving|richtlijnen|richtlijn|regelgeving)\b|\bnaleving\w*|\b(?:volledig|geheel|helemaal|volkomen)\s+toegankelijke?\b|\b(?:cumpre|cumprem|cumprir|satisfaz|satisfazem|satisfazer|respeita|respeitam|respeitar|atende|atendem|atender)\s+(?:\w+\s+){0,3}?(?:wcag|normas?|padr(?:ão|ões)|requisitos?|lei|leis|legislação|regulamentos?)\b|\b(?:in)?cumprimento\b|\b(?:totalmente|completamente|plenamente|perfeitamente|inteiramente)\s+acess[ií]ve(?:l|is)\b|\b(?:nie)?zgodn(?!ie\b)\w*|\b(?:nie\s+)?spełni\w*\s+(?:\w+\s+){0,3}?(?:wcag|norm\w*|standard\w*|wymaga\w*|wymog\w*|wymóg|przepis\w*|ustaw\w*)\b|\b(?:w\s+pełni|całkowicie|całkiem|zupełnie|w\s+całości)\s+dostępn\w*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Conformance();
}
