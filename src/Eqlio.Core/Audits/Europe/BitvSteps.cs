using System.Collections.Frozen;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Audits.Europe;

/// <summary>
/// One test step of an audit under Germany's BITV 2.0: a clause of EN 301 549, a part of one, or a check BITV 2.0 adds.
/// </summary>
/// <param name="Number">
/// How the audit addresses the step: the WCAG criterion's number for a step that is a whole clause of chapter 9
/// (<c>1.4.3</c>), the step's own number for a part of a clause (<c>9.1.1.1a</c>), the clause number for a clause outside
/// chapter 9 (<c>12.1.1</c>) and <c>BITV-…</c> for a check of BITV 2.0.
/// </param>
/// <param name="Step">The step number shown: the clause number, with a letter for a part of a clause.</param>
/// <param name="Clause">The EN 301 549 clause the step belongs to; null for a check of BITV 2.0.</param>
/// <param name="Wcag">The WCAG success criterion the step checks (part of); null for other steps.</param>
/// <param name="Names">
/// The short name by language: Eqlio's own for a part of a clause or a check of BITV 2.0, the clause's for a clause outside
/// chapter 9; null for a whole clause of chapter 9, which takes the criterion's name.
/// </param>
/// <param name="Law">For a check of BITV 2.0, the paragraph it comes from, as in <c>§ 4 BITV 2.0</c>.</param>
public sealed record BitvStep(
    string Number,
    string Step,
    string? Clause,
    string? Wcag,
    IReadOnlyDictionary<string, string>? Names = null,
    string? Law = null)
{
    /// <summary>Whether the step is Eqlio's own: a part of a clause or a check of BITV 2.0.</summary>
    public bool Own => Number != Clause && Number != Wcag;
}

/// <summary>
/// The test steps Eqlio offers for an audit under BITV 2.0, the German regulation for accessible information technology
/// of public bodies (see <c>docs/bitv.md</c>). The steps follow the clauses of an EN 301 549 version that apply to web
/// content, as an audit against that standard does (<see cref="En301549"/>), and split the two broadest clauses into
/// parts: 9.1.1.1 (non-text content) into four and 9.1.3.1 (info and relationships) into eight. Four checks BITV 2.0
/// adds for websites of public bodies follow: explanations in German Sign Language and in Easy Language on the home page
/// (§ 4), the accessibility statement reachable from every page (§ 7 (1)) and the feedback mechanism (§ 7 (2)).
/// </summary>
/// <remarks>
/// The step list, names and summaries are Eqlio's own. Test procedures used in Germany publish their steps without an
/// open licence; Eqlio takes none of their text. Nothing here is an official test procedure, a test mark or a
/// certificate.
/// </remarks>
public static class BitvSteps
{
    /// <summary>The version of Eqlio's step list; it changes when steps are added, removed or split differently.</summary>
    public const string ListVersion = "1";

    /// <summary>The date Eqlio's step list and its sources were last checked.</summary>
    public const string Checked = "2026-12-05";

    /// <summary>BITV 2.0 at the federal law portal.</summary>
    public const string LawUrl = "https://www.gesetze-im-internet.de/bitv_2_0/";

    /// <summary>The prefix of the numbers of the checks BITV 2.0 adds.</summary>
    public const string LawPrefix = "BITV-";

    /// <summary>The parts of the clauses Eqlio splits, in order, with their names (en, tr, de, fr, es).</summary>
    private static readonly (string Clause, char Part, string En, string Tr, string De, string Fr, string Es)[] Parts =
    [
        ("9.1.1.1", 'a', "Image controls have a text alternative", "Görsel denetimlerin metin alternatifi var", "Grafische Bedienelemente haben eine Textalternative", "Les commandes graphiques ont une alternative textuelle", "Los controles gráficos tienen una alternativa textual"),
        ("9.1.1.1", 'b', "Informative images and objects have a text alternative", "Bilgi veren görsel ve nesnelerin metin alternatifi var", "Informative Grafiken und Objekte haben eine Textalternative", "Les images et objets informatifs ont une alternative textuelle", "Las imágenes y objetos informativos tienen una alternativa textual"),
        ("9.1.1.1", 'c', "Decorative images are hidden from assistive technology", "Süs görselleri yardımcı teknolojilerden gizli", "Schmuckgrafiken sind für Hilfsmittel ausgeblendet", "Les images décoratives sont ignorées par les technologies d'assistance", "Las imágenes decorativas están ocultas para la tecnología de apoyo"),
        ("9.1.1.1", 'd', "CAPTCHAs are described and have an alternative", "CAPTCHA'lar tanımlı ve bir alternatifi var", "CAPTCHAs sind beschrieben und haben eine Alternative", "Les CAPTCHA sont décrits et ont une alternative", "Los CAPTCHA están descritos y tienen una alternativa"),
        ("9.1.3.1", 'a', "Headings are marked up as headings", "Başlıklar başlık olarak işaretli", "Überschriften sind als Überschriften ausgezeichnet", "Les titres sont balisés comme titres", "Los encabezados están marcados como encabezados"),
        ("9.1.3.1", 'b', "Lists are marked up as lists", "Listeler liste olarak işaretli", "Listen sind als Listen ausgezeichnet", "Les listes sont balisées comme listes", "Las listas están marcadas como listas"),
        ("9.1.3.1", 'c', "Quotations are marked up as quotations", "Alıntılar alıntı olarak işaretli", "Zitate sind als Zitate ausgezeichnet", "Les citations sont balisées comme citations", "Las citas están marcadas como citas"),
        ("9.1.3.1", 'd', "Page regions and groups can be told apart", "Sayfa bölgeleri ve gruplar ayırt edilebiliyor", "Seitenbereiche und Gruppen sind unterscheidbar ausgezeichnet", "Les régions et groupes de la page sont distinguables", "Las regiones y grupos de la página se pueden distinguir"),
        ("9.1.3.1", 'e', "Data tables have header cells", "Veri tablolarının başlık hücreleri var", "Datentabellen haben Kopfzellen", "Les tableaux de données ont des cellules d'en-tête", "Las tablas de datos tienen celdas de encabezado"),
        ("9.1.3.1", 'f', "Data cells are tied to their header cells", "Veri hücreleri başlık hücrelerine bağlı", "Datenzellen sind ihren Kopfzellen zugeordnet", "Les cellules de données sont reliées à leurs en-têtes", "Las celdas de datos están asociadas a sus celdas de encabezado"),
        ("9.1.3.1", 'g', "Layout tables carry no table semantics", "Düzen tablolarında tablo anlamı yok", "Layouttabellen tragen keine Tabellensemantik", "Les tableaux de mise en forme n'ont pas de sémantique de tableau", "Las tablas de maquetación no tienen semántica de tabla"),
        ("9.1.3.1", 'h', "Form fields have programmatically associated labels", "Form alanlarının programla bağlı etiketleri var", "Formularfelder haben programmatisch verknüpfte Beschriftungen", "Les champs de formulaire ont des étiquettes associées par programme", "Los campos de formulario tienen etiquetas asociadas mediante software"),
    ];

    /// <summary>The checks BITV 2.0 adds for websites of public bodies, with their names (en, tr, de, fr, es).</summary>
    private static readonly (string Number, string Law, string En, string Tr, string De, string Fr, string Es)[] LawChecks =
    [
        ("BITV-4.1", "§ 4 BITV 2.0, Anlage 2 Teil 1", "Explanations in German Sign Language on the home page", "Ana sayfada Alman İşaret Dili ile açıklamalar", "Erläuterungen in Deutscher Gebärdensprache auf der Startseite", "Explications en langue des signes allemande sur la page d'accueil", "Explicaciones en lengua de señas alemana en la página de inicio"),
        ("BITV-4.2", "§ 4 BITV 2.0, Anlage 2 Teil 2", "Explanations in Easy Language on the home page", "Ana sayfada Kolay Dil ile açıklamalar", "Erläuterungen in Leichter Sprache auf der Startseite", "Explications en langage facile (Leichte Sprache) sur la page d'accueil", "Explicaciones en lectura fácil (Leichte Sprache) en la página de inicio"),
        ("BITV-7.1", "§ 7 Abs. 1 BITV 2.0", "Accessibility statement reachable from every page", "Erişilebilirlik beyanına her sayfadan ulaşılabiliyor", "Erklärung zur Barrierefreiheit von jeder Seite erreichbar", "Déclaration d'accessibilité accessible depuis chaque page", "Declaración de accesibilidad alcanzable desde cada página"),
        ("BITV-7.2", "§ 7 Abs. 2 BITV 2.0, § 12b Abs. 2 Nr. 2 BGG", "Feedback mechanism directly reachable from every page", "Geri bildirim yoluna her sayfadan doğrudan ulaşılabiliyor", "Feedback-Mechanismus von jeder Seite unmittelbar zugänglich", "Mécanisme de retour d'information directement accessible depuis chaque page", "Mecanismo de comentarios alcanzable directamente desde cada página"),
    ];

    private static readonly FrozenDictionary<string, IReadOnlyList<BitvStep>> ByVersion =
        En301549.All.ToFrozenDictionary(v => v.Version, Build);

    /// <summary>The test steps for an audit that follows <paramref name="version"/> of EN 301 549, in order.</summary>
    public static IReadOnlyList<BitvStep> For(En301549Version version) => ByVersion[version.Version];

    /// <summary>The step addressed by <paramref name="number"/>, if the version has it.</summary>
    public static BitvStep? Find(En301549Version version, string number) => For(version).FirstOrDefault(s => s.Number == number);

    /// <summary>
    /// The items of an audit: each step shaped like a criterion so the checklist can hold its results. A step that is a
    /// whole clause of chapter 9 is the WCAG criterion itself; a part of a clause keeps the criterion's level and links
    /// to its Understanding page.
    /// </summary>
    public static IReadOnlyList<WcagCriterion> Items(En301549Version version) => [.. For(version).Select(s => Item(version, s))];

    /// <summary>The short name of a part of a clause or a check of BITV 2.0, in any version; null for other numbers.</summary>
    public static string? OwnName(string number, string language) =>
        En301549.All.Select(v => Find(v, number)).FirstOrDefault(s => s is { Own: true }) is { Names: { } names }
            ? names.TryGetValue(language, out var name) ? name : names["en"]
            : null;

    /// <summary>The numbers of every part of a clause and every check of BITV 2.0, in any version.</summary>
    public static IReadOnlyList<string> OwnNumbers { get; } =
        [.. En301549.All.SelectMany(For).Where(s => s.Own).Select(s => s.Number).Distinct()];

    /// <summary>Whether a number is one of the checks BITV 2.0 adds.</summary>
    public static bool IsLawCheck(string number) => number.StartsWith(LawPrefix, StringComparison.Ordinal);

    private static IReadOnlyList<BitvStep> Build(En301549Version version)
    {
        var steps = new List<BitvStep>();
        foreach (var clause in version.Clauses.OrderBy(c => c.Number, Comparer<string>.Create(En301549.CompareClauses)))
        {
            var parts = Parts.Where(p => p.Clause == clause.Number).ToList();
            if (parts.Count > 0)
            {
                steps.AddRange(parts.Select(p => new BitvStep(
                    $"{p.Clause}{p.Part}", $"{p.Clause}{p.Part}", clause.Number, clause.Wcag, Names(p.En, p.Tr, p.De, p.Fr, p.Es))));
            }
            else
            {
                steps.Add(new BitvStep(clause.Wcag ?? clause.Number, clause.Number, clause.Number, clause.Wcag, clause.Names));
            }
        }

        steps.AddRange(LawChecks.Select(c => new BitvStep(c.Number, c.Number, null, null, Names(c.En, c.Tr, c.De, c.Fr, c.Es), c.Law)));
        return steps;
    }

    private static WcagCriterion Item(En301549Version version, BitvStep step)
    {
        if (step.Wcag is { } wcag)
        {
            var criterion = WcagCatalog.Find(wcag)!;
            return step.Names is null
                ? criterion
                : new WcagCriterion(step.Number, criterion.Level, criterion.Version, criterion.Automation, step.Names, criterion.RemovedIn, criterion);
        }

        return new WcagCriterion(step.Number, string.Empty, version.Version, WcagAutomation.Manual, step.Names!);
    }

    private static Dictionary<string, string> Names(string en, string tr, string de, string fr, string es) =>
        new() { ["en"] = en, ["tr"] = tr, ["de"] = de, ["fr"] = fr, ["es"] = es };
}
