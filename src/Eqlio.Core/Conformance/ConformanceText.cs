using System.Globalization;

namespace Eqlio.Core.Conformance;

/// <summary>
/// The wording of a conformance report in English, Turkish and German: headings, field labels, the conformance
/// levels with their meaning, and the chapter titles. The criterion titles of the Section 508 chapters and of most
/// EN 301 549 clauses stay in English (see <see cref="ConformanceCatalog"/>).
/// </summary>
public sealed record ConformanceText(
    string Language,
    CultureInfo Culture,
    string Title,
    Func<string, string> VendorTitle,
    IReadOnlyDictionary<ConformanceEdition, string> Editions,
    string ProductName,
    string ReportDate,
    string ProductDescription,
    string Contact,
    string PreparedBy,
    string Notes,
    string EvaluationMethods,
    string Basis,
    Func<string, string, string, string, int, string> BasisText,
    string ApplicableStandards,
    string StandardColumn,
    string IncludedColumn,
    string Yes,
    string No,
    Func<string, string> LevelName,
    string Terms,
    IReadOnlyDictionary<ConformanceLevel, (string Label, string Meaning)> Levels,
    Func<string, string> WcagReport,
    string Section508Report,
    string Section508Name,
    string En301549Report,
    Func<string, string> En301549Name,
    IReadOnlyDictionary<string, string> ChapterTitles,
    string CriterionColumn,
    string LevelColumn,
    string RemarksColumn,
    string ChapterNotApplicable,
    string SeeWcag,
    Func<int, string> Incomplete,
    string LegalDisclaimer,
    Func<string, string> Responsibility,
    string NotChosen)
{
    public static ConformanceText For(string language) => language switch
    {
        "tr" => Turkish,
        "de" => German,
        _ => English,
    };

    public string Day(DateOnly date) => date.ToString(Language == "de" ? "d. MMMM yyyy" : "d MMMM yyyy", Culture);

    public string Edition(ConformanceEdition edition) => Editions[edition];

    public string Chapter(string id) => ChapterTitles[id];

    private static readonly ConformanceText English = new(
        "en",
        CultureInfo.GetCultureInfo("en-GB"),
        "Accessibility Conformance Report",
        vendor => $"{vendor} Accessibility Conformance Report",
        new Dictionary<ConformanceEdition, string>
        {
            [ConformanceEdition.Wcag] = "WCAG edition",
            [ConformanceEdition.Section508] = "Section 508 edition",
            [ConformanceEdition.Eu] = "EU edition (EN 301 549)",
            [ConformanceEdition.International] = "International edition",
        },
        "Name of product and version",
        "Report date",
        "Product description",
        "Contact information",
        "Prepared by",
        "Notes",
        "Evaluation methods used",
        "Basis of this report",
        (audit, date, standard, level, pages) =>
            $"This report is based on the audit “{audit}” dated {date}, against {standard}{level}, on a sample of {pages} {(pages == 1 ? "page" : "pages")}. The conformance levels and remarks were chosen and written by people; the audit's results only suggested them.",
        "Applicable standards and guidelines",
        "Standard or guideline",
        "Included in this report",
        "Yes",
        "No",
        level => $"Level {level}",
        "Terms",
        new Dictionary<ConformanceLevel, (string, string)>
        {
            [ConformanceLevel.Supports] = ("Supports", "The product has at least one way of meeting the criterion without known defects, or meets it with an equivalent alternative."),
            [ConformanceLevel.PartiallySupports] = ("Partially supports", "Some functionality of the product does not meet the criterion."),
            [ConformanceLevel.DoesNotSupport] = ("Does not support", "Most of the product's functionality does not meet the criterion."),
            [ConformanceLevel.NotApplicable] = ("Not applicable", "The criterion is not relevant to the product."),
            [ConformanceLevel.NotEvaluated] = ("Not evaluated", "The product has not been evaluated against the criterion."),
        },
        version => $"WCAG {version} report",
        "Revised Section 508 report",
        "Revised Section 508 standards published January 18, 2017 and corrected January 22, 2018",
        "EN 301 549 report",
        version => $"EN 301 549 Accessibility requirements for ICT products and services, {version}",
        new Dictionary<string, string>
        {
            ["success_criteria_level_a"] = "Success criteria, Level A",
            ["success_criteria_level_aa"] = "Success criteria, Level AA",
            ["success_criteria_level_aaa"] = "Success criteria, Level AAA",
            ["functional_performance_criteria"] = "Chapter 3: Functional performance criteria",
            ["hardware"] = "Chapter 4: Hardware",
            ["software"] = "Chapter 5: Software",
            ["support_documentation_and_services"] = "Chapter 6: Support documentation and services",
            ["en_301_549_functional_performance"] = "Clause 4: Functional performance statements",
            ["en_301_549_generic_requirements"] = "Clause 5: Generic requirements",
            ["en_301_549_ict_with_two-way_voice"] = "Clause 6: ICT with two-way voice communication",
            ["en_301_549_ict_with_video"] = "Clause 7: ICT with video capabilities",
            ["en_301_549_hardware"] = "Clause 8: Hardware",
            ["en_301_549_web"] = "Clause 9: Web",
            ["en_301_549_non-web-documents"] = "Clause 10: Non-web documents",
            ["en_301_549_software"] = "Clause 11: Software",
            ["en_301_549_documentation_and_support_services"] = "Clause 12: Documentation and support services",
            ["en_301_549_ict_providing_relay_or_emergency_service_access"] = "Clause 13: ICT providing relay or emergency service access",
        },
        "Criterion",
        "Conformance level",
        "Remarks and explanations",
        "This chapter does not apply to the product.",
        "The requirements of clause 9 are the WCAG success criteria of Levels A and AA; see the WCAG tables of this report.",
        count => count == 1
            ? "This report is not complete: 1 criterion was not evaluated."
            : $"This report is not complete: {count} criteria were not evaluated.",
        "Legal disclaimer",
        vendor => $"{vendor} is responsible for this report and the accuracy of what it says.",
        "No level chosen");

    private static readonly ConformanceText Turkish = new(
        "tr",
        CultureInfo.GetCultureInfo("tr-TR"),
        "Erişilebilirlik Uygunluk Raporu",
        vendor => $"{vendor} Erişilebilirlik Uygunluk Raporu",
        new Dictionary<ConformanceEdition, string>
        {
            [ConformanceEdition.Wcag] = "WCAG kapsamı",
            [ConformanceEdition.Section508] = "Section 508 kapsamı",
            [ConformanceEdition.Eu] = "AB kapsamı (EN 301 549)",
            [ConformanceEdition.International] = "Uluslararası kapsam",
        },
        "Ürün adı ve sürümü",
        "Rapor tarihi",
        "Ürün açıklaması",
        "İletişim bilgileri",
        "Hazırlayan",
        "Notlar",
        "Kullanılan değerlendirme yöntemleri",
        "Raporun dayanağı",
        (audit, date, standard, level, pages) =>
            $"Bu rapor, {date} tarihli “{audit}” denetimine dayanır: {standard}{level}, {pages} sayfalık bir örneklem. Uygunluk düzeylerini ve açıklamaları kişiler seçti ve yazdı; denetim sonuçları yalnızca öneri olarak kullanıldı.",
        "Uygulanan standartlar ve yönergeler",
        "Standart ya da yönerge",
        "Bu raporda",
        "Evet",
        "Hayır",
        level => $"{level} düzeyi",
        "Terimler",
        new Dictionary<ConformanceLevel, (string, string)>
        {
            [ConformanceLevel.Supports] = ("Destekliyor", "Ürün, ölçütü bilinen bir kusur olmadan ya da eşdeğer bir seçenekle karşılayan en az bir yol sunuyor."),
            [ConformanceLevel.PartiallySupports] = ("Kısmen destekliyor", "Ürünün bazı işlevleri ölçütü karşılamıyor."),
            [ConformanceLevel.DoesNotSupport] = ("Desteklemiyor", "Ürünün işlevlerinin çoğu ölçütü karşılamıyor."),
            [ConformanceLevel.NotApplicable] = ("Uygulanamaz", "Ölçüt ürünle ilgili değil."),
            [ConformanceLevel.NotEvaluated] = ("Değerlendirilmedi", "Ürün bu ölçüte göre değerlendirilmedi."),
        },
        version => $"WCAG {version} raporu",
        "Revised Section 508 raporu",
        "Revised Section 508 standartları (18 Ocak 2017'de yayımlandı, 22 Ocak 2018'de düzeltildi)",
        "EN 301 549 raporu",
        version => $"EN 301 549 BİT ürün ve hizmetleri için erişilebilirlik gereklilikleri, {version}",
        new Dictionary<string, string>
        {
            ["success_criteria_level_a"] = "Başarı ölçütleri, A düzeyi",
            ["success_criteria_level_aa"] = "Başarı ölçütleri, AA düzeyi",
            ["success_criteria_level_aaa"] = "Başarı ölçütleri, AAA düzeyi",
            ["functional_performance_criteria"] = "Bölüm 3: İşlevsel performans ölçütleri",
            ["hardware"] = "Bölüm 4: Donanım",
            ["software"] = "Bölüm 5: Yazılım",
            ["support_documentation_and_services"] = "Bölüm 6: Destek belgeleri ve hizmetleri",
            ["en_301_549_functional_performance"] = "Madde 4: İşlevsel performans beyanları",
            ["en_301_549_generic_requirements"] = "Madde 5: Genel gereklilikler",
            ["en_301_549_ict_with_two-way_voice"] = "Madde 6: Çift yönlü sesli iletişim sağlayan BİT",
            ["en_301_549_ict_with_video"] = "Madde 7: Video özellikli BİT",
            ["en_301_549_hardware"] = "Madde 8: Donanım",
            ["en_301_549_web"] = "Madde 9: Web",
            ["en_301_549_non-web-documents"] = "Madde 10: Web dışı belgeler",
            ["en_301_549_software"] = "Madde 11: Yazılım",
            ["en_301_549_documentation_and_support_services"] = "Madde 12: Belgeler ve destek hizmetleri",
            ["en_301_549_ict_providing_relay_or_emergency_service_access"] = "Madde 13: Aktarma ya da acil durum hizmetlerine erişim sağlayan BİT",
        },
        "Ölçüt",
        "Uygunluk düzeyi",
        "Açıklamalar",
        "Bu bölüm ürün için geçerli değil.",
        "Madde 9'un gereklilikleri A ve AA düzeyindeki WCAG başarı ölçütleridir; bu raporun WCAG tablolarına bakın.",
        count => $"Bu rapor tamamlanmamıştır: {count} ölçüt değerlendirilmedi.",
        "Yasal uyarı",
        vendor => $"Bu raporun içeriğinden ve doğruluğundan {vendor} sorumludur.",
        "Düzey seçilmedi");

    private static readonly ConformanceText German = new(
        "de",
        CultureInfo.GetCultureInfo("de-DE"),
        "Konformitätsbericht zur Barrierefreiheit",
        vendor => $"Konformitätsbericht zur Barrierefreiheit: {vendor}",
        new Dictionary<ConformanceEdition, string>
        {
            [ConformanceEdition.Wcag] = "WCAG-Ausgabe",
            [ConformanceEdition.Section508] = "Section-508-Ausgabe",
            [ConformanceEdition.Eu] = "EU-Ausgabe (EN 301 549)",
            [ConformanceEdition.International] = "Internationale Ausgabe",
        },
        "Produktname und Version",
        "Berichtsdatum",
        "Produktbeschreibung",
        "Kontakt",
        "Erstellt von",
        "Anmerkungen",
        "Verwendete Bewertungsmethoden",
        "Grundlage dieses Berichts",
        (audit, date, standard, level, pages) =>
            $"Dieser Bericht beruht auf der Prüfung „{audit}“ vom {date} nach {standard}{level} an einer Stichprobe von {pages} {(pages == 1 ? "Seite" : "Seiten")}. Die Konformitätsstufen und Bemerkungen wurden von Menschen gewählt und geschrieben; die Ergebnisse der Prüfung haben sie nur vorgeschlagen.",
        "Anwendbare Normen und Richtlinien",
        "Norm oder Richtlinie",
        "In diesem Bericht enthalten",
        "Ja",
        "Nein",
        level => $"Stufe {level}",
        "Begriffe",
        new Dictionary<ConformanceLevel, (string, string)>
        {
            [ConformanceLevel.Supports] = ("Unterstützt", "Das Produkt erfüllt das Kriterium auf mindestens einem Weg ohne bekannte Mängel oder mit einer gleichwertigen Alternative."),
            [ConformanceLevel.PartiallySupports] = ("Unterstützt teilweise", "Einige Funktionen des Produkts erfüllen das Kriterium nicht."),
            [ConformanceLevel.DoesNotSupport] = ("Unterstützt nicht", "Der Großteil der Funktionen des Produkts erfüllt das Kriterium nicht."),
            [ConformanceLevel.NotApplicable] = ("Nicht anwendbar", "Das Kriterium ist für das Produkt nicht relevant."),
            [ConformanceLevel.NotEvaluated] = ("Nicht bewertet", "Das Produkt wurde nicht anhand des Kriteriums bewertet."),
        },
        version => $"Bericht zu WCAG {version}",
        "Bericht zu Revised Section 508",
        "Revised Section 508 Standards, veröffentlicht am 18. Januar 2017, berichtigt am 22. Januar 2018",
        "Bericht zu EN 301 549",
        version => $"EN 301 549 Barrierefreiheitsanforderungen für IKT-Produkte und -Dienstleistungen, {version}",
        new Dictionary<string, string>
        {
            ["success_criteria_level_a"] = "Erfolgskriterien, Stufe A",
            ["success_criteria_level_aa"] = "Erfolgskriterien, Stufe AA",
            ["success_criteria_level_aaa"] = "Erfolgskriterien, Stufe AAA",
            ["functional_performance_criteria"] = "Kapitel 3: Funktionale Leistungskriterien",
            ["hardware"] = "Kapitel 4: Hardware",
            ["software"] = "Kapitel 5: Software",
            ["support_documentation_and_services"] = "Kapitel 6: Supportdokumentation und -dienste",
            ["en_301_549_functional_performance"] = "Abschnitt 4: Funktionale Leistungsmerkmale",
            ["en_301_549_generic_requirements"] = "Abschnitt 5: Allgemeine Anforderungen",
            ["en_301_549_ict_with_two-way_voice"] = "Abschnitt 6: IKT mit Zwei-Wege-Sprachkommunikation",
            ["en_301_549_ict_with_video"] = "Abschnitt 7: IKT mit Videofunktionen",
            ["en_301_549_hardware"] = "Abschnitt 8: Hardware",
            ["en_301_549_web"] = "Abschnitt 9: Web",
            ["en_301_549_non-web-documents"] = "Abschnitt 10: Nicht-Web-Dokumente",
            ["en_301_549_software"] = "Abschnitt 11: Software",
            ["en_301_549_documentation_and_support_services"] = "Abschnitt 12: Dokumentation und Unterstützungsdienste",
            ["en_301_549_ict_providing_relay_or_emergency_service_access"] = "Abschnitt 13: IKT mit Zugang zu Vermittlungs- oder Notdiensten",
        },
        "Kriterium",
        "Konformitätsstufe",
        "Bemerkungen und Erläuterungen",
        "Dieses Kapitel ist für das Produkt nicht anwendbar.",
        "Die Anforderungen von Abschnitt 9 sind die WCAG-Erfolgskriterien der Stufen A und AA; siehe die WCAG-Tabellen dieses Berichts.",
        count => count == 1
            ? "Dieser Bericht ist nicht vollständig: 1 Kriterium wurde nicht bewertet."
            : $"Dieser Bericht ist nicht vollständig: {count} Kriterien wurden nicht bewertet.",
        "Rechtlicher Hinweis",
        vendor => $"Für den Inhalt dieses Berichts und seine Richtigkeit ist {vendor} verantwortlich.",
        "Keine Stufe gewählt");
}
