using Eqlio.Core.Audits.Europe;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Conformance;

/// <summary>The standard a chapter of a conformance report belongs to; each is one report section.</summary>
public enum ConformanceStandard
{
    Wcag,
    Section508,
    En301549,
}

/// <summary>A criterion as a report lists it, with its name in the report's language.</summary>
/// <param name="Number">The criterion's number within its chapter: <c>1.1.1</c>, <c>302.1</c>, <c>5.2</c>.</param>
/// <param name="Name">Its short name: in the report's language when there is a translation, otherwise English.</param>
/// <param name="NameLanguage">The language of <paramref name="Name"/> when it differs from the report's; null otherwise.</param>
/// <param name="WcagLevel">For a WCAG success criterion, its level; null otherwise.</param>
/// <param name="WcagVersion">For a WCAG success criterion, the WCAG version that introduced it; null otherwise.</param>
public sealed record ConformanceCriterion(string Number, string Name, string? NameLanguage, string? WcagLevel = null, string? WcagVersion = null);

/// <summary>A chapter (a table) of a conformance report.</summary>
/// <param name="Id">The chapter's key in OpenACR, such as <c>success_criteria_level_a</c> or <c>hardware</c>.</param>
/// <param name="SeeWcag">
/// EN 301 549 clause 9 (Web): its requirements are the WCAG success criteria, reported in the WCAG tables; the chapter
/// has no criteria of its own.
/// </param>
/// <param name="UsuallyNotApplicable">
/// The chapter is about hardware or telephony, which a website does not have; the whole chapter is suggested as not
/// applicable. A person decides.
/// </param>
public sealed record ConformanceChapter(
    string Id,
    ConformanceStandard Standard,
    IReadOnlyList<ConformanceCriterion> Criteria,
    bool SeeWcag = false,
    bool UsuallyNotApplicable = false);

/// <summary>
/// The tables of a conformance report by edition: the WCAG success criteria of the audit's WCAG version (Levels A and
/// AA, and AAA when the audit is at Level AAA), and for the Section 508, EU and international editions the chapters of
/// the Revised Section 508 standards and the clauses of EN 301 549 V3.2.1 that are not WCAG success criteria.
/// </summary>
public static partial class ConformanceCatalog
{
    /// <summary>The languages a report is written in; the first is the default.</summary>
    public static readonly IReadOnlyList<string> Languages = ["en", "tr", "de"];

    public static readonly IReadOnlyList<string> WcagChapters = ["success_criteria_level_a", "success_criteria_level_aa", "success_criteria_level_aaa"];

    public static readonly IReadOnlyList<string> Section508Chapters =
        ["functional_performance_criteria", "hardware", "software", "support_documentation_and_services"];

    public static readonly IReadOnlyList<string> En301549Chapters =
    [
        "en_301_549_functional_performance",
        "en_301_549_generic_requirements",
        "en_301_549_ict_with_two-way_voice",
        "en_301_549_ict_with_video",
        "en_301_549_hardware",
        "en_301_549_web",
        "en_301_549_non-web-documents",
        "en_301_549_software",
        "en_301_549_documentation_and_support_services",
        "en_301_549_ict_providing_relay_or_emergency_service_access",
    ];

    /// <summary>The EN 301 549 version the clauses follow, as the report names it.</summary>
    public const string En301549Version = "V3.2.1 (2021-03)";

    private static readonly HashSet<string> UsuallyNotApplicable =
    [
        "hardware", "en_301_549_hardware", "en_301_549_ict_with_two-way_voice", "en_301_549_ict_providing_relay_or_emergency_service_access",
    ];

    /// <summary>Whether an edition includes a standard.</summary>
    public static bool Includes(ConformanceEdition edition, ConformanceStandard standard) => standard switch
    {
        ConformanceStandard.Section508 => edition is ConformanceEdition.Section508 or ConformanceEdition.International,
        ConformanceStandard.En301549 => edition is ConformanceEdition.Eu or ConformanceEdition.International,
        _ => true,
    };

    /// <summary>The chapters of a report, in order, with criterion names in <paramref name="language"/>.</summary>
    public static IReadOnlyList<ConformanceChapter> Chapters(ConformanceEdition edition, string wcagVersion, string wcagLevel, string language)
    {
        var chapters = new List<ConformanceChapter>();
        foreach (var (id, level) in WcagChapters.Zip(WcagCatalog.Levels))
        {
            if (WcagCatalog.LevelRank(level) > Math.Max(WcagCatalog.LevelRank(wcagLevel), WcagCatalog.LevelRank("AA")))
            {
                continue;
            }

            chapters.Add(new ConformanceChapter(
                id,
                ConformanceStandard.Wcag,
                [
                    .. WcagCatalog.For(wcagVersion, level)
                        .Where(c => c.Level == level)
                        .Select(c => new ConformanceCriterion(c.Number, c.Name(language), null, c.Level, c.Version)),
                ]));
        }

        if (Includes(edition, ConformanceStandard.Section508))
        {
            chapters.AddRange(Section508Chapters.Select(id => Chapter(id, ConformanceStandard.Section508, language)));
        }

        if (Includes(edition, ConformanceStandard.En301549))
        {
            chapters.AddRange(En301549Chapters.Select(id => Chapter(id, ConformanceStandard.En301549, language)));
        }

        return chapters;
    }

    /// <summary>The chapter's criteria in a fixed order, keyed for lookups.</summary>
    public static IEnumerable<(string Chapter, string Number)> Keys(IEnumerable<ConformanceChapter> chapters) =>
        chapters.SelectMany(c => c.Criteria.Select(r => (c.Id, r.Number)));

    private static ConformanceChapter Chapter(string id, ConformanceStandard standard, string language) => new(
        id,
        standard,
        [
            .. Rows[id].Select(r => standard == ConformanceStandard.En301549 && language != "en" && En301549.ManualClauseName(r.Number, language) is { } name
                ? new ConformanceCriterion(r.Number, name, null)
                : new ConformanceCriterion(r.Number, r.Title, language == "en" ? null : "en")),
        ],
        SeeWcag: id == "en_301_549_web",
        UsuallyNotApplicable: UsuallyNotApplicable.Contains(id));

    /// <summary>Every criterion of the non-WCAG chapters, for the tests that compare them with the OpenACR catalog.</summary>
    public static IReadOnlyDictionary<string, ConformanceCriterionData[]> Data => Rows;
}
