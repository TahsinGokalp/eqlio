using System.Globalization;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.France;
using Eqlio.Core.Wcag;

namespace Eqlio.Core.Reports;

/// <summary>
/// Writes the report of an audit under the RGAA as one self-contained HTML file, in French only, following the parts of
/// the referential's model audit report: the context and method, the site's accessibility (the share of criteria met
/// and the average rate), the results by topic and by page, the non-conformities by topic, every criterion's status,
/// the sample and the limits (see <c>docs/rgaa.md</c>). Everything entered by a person or taken from the site is
/// encoded as text.
/// </summary>
public static class RgaaReportHtml
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>The share of criteria met, as the declaration writes it: <c>87,5 %</c>.</summary>
    public static string Percent(decimal value) => value.ToString("0.##", French) + " %";

    /// <summary>A status as the referential names it.</summary>
    public static string StatusName(RgaaStatus status) => status switch
    {
        RgaaStatus.Conforming => "Conforme",
        RgaaStatus.NonConforming => "Non conforme",
        RgaaStatus.NotApplicable => "Non applicable",
        _ => "Non testé",
    };

    private static string Short(RgaaStatus status) => status switch
    {
        RgaaStatus.Conforming => "C",
        RgaaStatus.NonConforming => "NC",
        RgaaStatus.NotApplicable => "NA",
        _ => "NT",
    };

    /// <param name="installationUrl">The installation's address, for links to screenshots; without it they are named only.</param>
    public static RenderedReport Render(AuditTable table, DateTimeOffset createdAt, string? installationUrl, ReportBrand? brand = null)
    {
        brand ??= ReportBrand.None;
        var text = ReportText.For("fr");
        var rates = table.Rgaa ?? RgaaRateCalculator.Compute([.. table.Criteria.Select(r => r.Number)], []);
        var writer = new ReportHtml.Writer();
        var title = $"Rapport d'audit d'accessibilité RGAA – {table.ProjectName}";

        writer.Raw("<!DOCTYPE html>\n<html lang=\"fr\">\n<head>\n<meta charset=\"utf-8\">\n");
        writer.Raw("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        writer.Raw("<meta http-equiv=\"Content-Security-Policy\" content=\"").Raw(ReportBrand.ContentSecurityPolicy).Raw("\">\n");
        writer.Raw("<meta name=\"generator\" content=\"Eqlio\">\n");
        writer.Raw("<title>").Text(title).Raw("</title>\n<style>").Raw(ReportHtml.Style).Raw(AuditReportHtml.Style).Raw(Style)
            .Raw(brand.Style()).Raw("</style>\n</head>\n<body>\n");
        brand.WriteHeader(writer);
        writer.Raw("<main>\n");

        writer.Raw("<h1>").Text(title).Raw("</h1>\n");
        writer.Raw("<p class=\"subtitle\">").Text($"{table.AuditName}, {Day(table.Date)}").Raw("</p>\n");
        writer.Raw("<p class=\"notice\">").Text(Notice).Raw("</p>\n");

        var sections = new List<(string Id, string Title)>
        {
            ("contexte", "Introduction et contexte"),
            ("accessibilite", "Accessibilité du site"),
            ("thematiques", "Résultats par thématique"),
            ("pages", "Résultats par page"),
            ("erreurs", "Description des erreurs d'accessibilité"),
            ("criteres", "Résultats par critère"),
            ("methode", "Méthode et limites"),
        };
        writer.Raw("<nav aria-labelledby=\"sommaire\">\n<h2 id=\"sommaire\">Sommaire</h2>\n<ol>\n");
        foreach (var (id, heading) in sections)
        {
            writer.Raw("<li>").Link("#" + id, heading).Raw("</li>\n");
        }

        writer.Raw("</ol>\n</nav>\n");

        Context(writer, table, text, createdAt);
        Accessibility(writer, rates);
        Topics(writer, rates);
        Pages(writer, table, rates);
        Errors(writer, table, rates, text, installationUrl);
        Criteria(writer, table, rates);
        Method(writer, table);

        writer.Raw("</main>\n<footer>\n<p>").Text(text["generatedBy"]).Raw(" ").Text(Notice).Raw("</p>\n");
        writer.Raw("<p>").Text(Attribution).Raw(" ").Link(Rgaa.SourceUrl, Rgaa.SourceUrl).Raw("</p>\n");
        writer.Raw("<p>").Text(text["wcagCopyright"]).Raw("</p>\n</footer>\n</body>\n</html>\n");
        return new RenderedReport(writer.ToString(), title, writer.Links);
    }

    /// <summary>What the report is not, said at the top and in the footer.</summary>
    public const string Notice =
        "Ce rapport rend compte d'un audit réalisé sur un échantillon de pages avec la méthode technique du RGAA. Il ne constitue " +
        "ni une certification ni un label, et n'est pas un document officiel de l'administration.";

    /// <summary>The attribution the referential's licence asks for.</summary>
    public static string Attribution =>
        $"Les critères et tests sont repris du référentiel général d'amélioration de l'accessibilité (RGAA) {Rgaa.Version}, " +
        $"publié le {Day(DateOnly.Parse(Rgaa.Published, CultureInfo.InvariantCulture))} par la Direction interministérielle du " +
        $"numérique sous {Rgaa.Licence} (consulté le {Day(DateOnly.Parse(Rgaa.Checked, CultureInfo.InvariantCulture))}) ; les " +
        "liens vers le glossaire ont été retirés. Cette reprise n'implique aucune caution de l'administration.";

    private static void Context(ReportHtml.Writer writer, AuditTable table, ReportText text, DateTimeOffset createdAt)
    {
        writer.Raw("<section aria-labelledby=\"contexte\">\n<h2 id=\"contexte\">Introduction et contexte</h2>\n<dl class=\"facts\">\n");
        Fact(writer, "Projet", table.ProjectName);
        Fact(writer, "Site", table.SiteUrl);
        Fact(writer, "Audit", table.AuditName);
        Fact(writer, "Date de l'audit", Day(table.Date));
        Fact(writer, "Audit réalisé par", table.Auditor ?? "Non indiqué");
        Fact(writer, "Référentiel", $"RGAA {table.StandardVersion ?? Rgaa.Version} (WCAG {table.WcagVersion}, niveaux A et AA)");
        Fact(writer, "État de l'audit", table.LockedAt is { } locked
            ? $"Terminé et verrouillé le {Day(DateOnly.FromDateTime(locked.UtcDateTime))}"
            : "En cours : les résultats peuvent encore changer");
        Fact(writer, "Pages de l'échantillon", Number(table.Pages.Count));
        Fact(writer, "Outil de détection automatique", table.ScanCreatedAt is { } scanned
            ? $"Eqlio, moteur de règles axe-core ; analyse du {Day(DateOnly.FromDateTime(scanned.UtcDateTime))}"
            : "Aucune analyse automatique");
        Fact(writer, "Rapport créé le", Day(DateOnly.FromDateTime(createdAt.UtcDateTime)));
        writer.Raw("</dl>\n");

        writer.Raw("<h3>Échantillon</h3>\n");
        if (table.Pages.Count == 0)
        {
            writer.Raw("<p>L'audit n'a pas d'échantillon de pages ; les résultats portent sur le site dans son ensemble.</p>\n");
        }
        else
        {
            writer.Raw("<table class=\"pages\">\n<caption>Pages auditées</caption>\n<thead>\n<tr><th scope=\"col\">N°</th>")
                .Raw("<th scope=\"col\">Page</th><th scope=\"col\">Type de page</th></tr>\n</thead>\n<tbody>\n");
            var position = 0;
            foreach (var page in table.Pages)
            {
                position++;
                writer.Raw("<tr><td>").Text(Page(position)).Raw("</td><th scope=\"row\">").Text(page.Url);
                if (!string.IsNullOrWhiteSpace(page.Title))
                {
                    writer.Raw("<br><span class=\"page-title\">Titre : ").Text(page.Title).Raw("</span>");
                }

                writer.Raw("</th><td>").Text(text["audit.type." + page.PageType]).Raw("</td></tr>\n");
            }

            writer.Raw("</tbody>\n</table>\n");
        }

        writer.Raw("<p>Les technologies du site, l'environnement de test (navigateurs, systèmes d'exploitation et technologies ")
            .Raw("d'assistance) et les autres outils utilisés sont indiqués dans la déclaration d'accessibilité établie à partir de ")
            .Raw("cet audit.</p>\n</section>\n");
    }

    private static void Accessibility(ReportHtml.Writer writer, RgaaRates rates)
    {
        writer.Raw("<section aria-labelledby=\"accessibilite\">\n<h2 id=\"accessibilite\">Accessibilité du site</h2>\n");
        if (!rates.Complete)
        {
            writer.Raw("<p class=\"rate\">").Text(
                $"Taux indisponibles : il reste {Number(rates.OpenCells)} résultat(s) non testé(s) (critère et page). Les taux " +
                "sont calculés lorsque chaque critère a un résultat sur chaque page de l'échantillon.").Raw("</p>\n");
        }
        else
        {
            writer.Raw("<ul class=\"rates\">\n<li>").Text(rates.Average is { } average
                ? $"Taux moyen de conformité du service en ligne : {Percent(average)}"
                : "Taux moyen de conformité du service en ligne : aucun critère n'est applicable").Raw("</li>\n<li>")
                .Text(rates.Percentage is { } percentage
                    ? $"Pourcentage de critères RGAA respectés : {Percent(percentage)}"
                    : "Pourcentage de critères RGAA respectés : aucun critère n'est applicable").Raw("</li>\n</ul>\n");
        }

        writer.Raw("<p>").Text(
            $"Sur les {Number(rates.Statuses.Count)} critères du RGAA : {Number(rates.Conforming)} conformes, " +
            $"{Number(rates.NonConforming)} non conformes, {Number(rates.NotApplicable)} non applicables" +
            (rates.NotTested > 0 ? $", {Number(rates.NotTested)} non testés." : ".")).Raw("</p>\n");
        writer.Raw("<p>Le pourcentage de critères respectés divise le nombre de critères conformes par le nombre de critères ")
            .Raw("applicables. Un critère non conforme sur une seule page de l'échantillon est non conforme ; un critère est non ")
            .Raw("applicable s'il l'est sur toutes les pages. Le taux moyen est la moyenne des taux de conformité des pages.</p>\n");
        writer.Raw("</section>\n");
    }

    private static void Topics(ReportHtml.Writer writer, RgaaRates rates)
    {
        writer.Raw("<section aria-labelledby=\"thematiques\">\n<h2 id=\"thematiques\">Résultats par thématique</h2>\n");
        writer.Raw("<table class=\"counts\">\n<caption>Statut des critères par thématique</caption>\n<thead>\n<tr>")
            .Raw("<th scope=\"col\">Thématique</th><th scope=\"col\">Conformes</th><th scope=\"col\">Non conformes</th>")
            .Raw("<th scope=\"col\">Non applicables</th><th scope=\"col\">Non testés</th></tr>\n</thead>\n<tbody>\n");
        foreach (var topic in Rgaa.Topics)
        {
            var statuses = topic.Criteria.Select(c => rates.Statuses.GetValueOrDefault(c.Key, RgaaStatus.NotTested)).ToList();
            writer.Raw("<tr><th scope=\"row\">").Text($"{topic.Number}. {topic.Title}").Raw("</th>");
            foreach (var status in new[] { RgaaStatus.Conforming, RgaaStatus.NonConforming, RgaaStatus.NotApplicable, RgaaStatus.NotTested })
            {
                writer.Raw("<td>").Text(Number(statuses.Count(s => s == status))).Raw("</td>");
            }

            writer.Raw("</tr>\n");
        }

        writer.Raw("<tr class=\"total\"><th scope=\"row\">Total</th>");
        foreach (var count in new[] { rates.Conforming, rates.NonConforming, rates.NotApplicable, rates.NotTested })
        {
            writer.Raw("<td>").Text(Number(count)).Raw("</td>");
        }

        writer.Raw("</tr>\n</tbody>\n</table>\n</section>\n");
    }

    private static void Pages(ReportHtml.Writer writer, AuditTable table, RgaaRates rates)
    {
        writer.Raw("<section aria-labelledby=\"pages\">\n<h2 id=\"pages\">Résultats par page</h2>\n");
        writer.Raw("<table class=\"counts\">\n<caption>Critères et taux de conformité de chaque page</caption>\n<thead>\n<tr>")
            .Raw("<th scope=\"col\">Page</th><th scope=\"col\">Conformes</th><th scope=\"col\">Non conformes</th>")
            .Raw("<th scope=\"col\">Non applicables</th><th scope=\"col\">Non testés</th><th scope=\"col\">Taux de conformité</th>")
            .Raw("</tr>\n</thead>\n<tbody>\n");
        var position = 0;
        foreach (var page in rates.Pages)
        {
            position++;
            writer.Raw("<tr><th scope=\"row\">").Text(table.Pages.Count == 0 ? "Site dans son ensemble" : $"{Page(position)} – {page.Url}")
                .Raw("</th>");
            foreach (var count in new[] { page.Conforming, page.NonConforming, page.NotApplicable, page.NotTested })
            {
                writer.Raw("<td>").Text(Number(count)).Raw("</td>");
            }

            writer.Raw("<td>").Text(page.Rate is { } rate ? Percent(Math.Round(rate * 100, 1, MidpointRounding.AwayFromZero)) : "Non applicable")
                .Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n</section>\n");
    }

    private static void Errors(ReportHtml.Writer writer, AuditTable table, RgaaRates rates, ReportText text, string? installationUrl)
    {
        writer.Raw("<section aria-labelledby=\"erreurs\">\n<h2 id=\"erreurs\">Description des erreurs d'accessibilité</h2>\n");
        var rows = table.Criteria.ToDictionary(r => r.Number, StringComparer.Ordinal);
        var findings = (table.Findings ?? []).ToLookup(f => f.Criterion, StringComparer.Ordinal);
        var failed = Rgaa.Criteria.Where(c => rates.Statuses.GetValueOrDefault(c.Key) == RgaaStatus.NonConforming).ToList();
        if (failed.Count == 0)
        {
            writer.Raw("<p>Aucun critère n'est non conforme.</p>\n</section>\n");
            return;
        }

        writer.Raw("<p>Les critères non conformes sont présentés par thématique, avec les pages où ils le sont, la note de ")
            .Raw("l'auditeur, les constats relevés et les preuves.</p>\n");
        foreach (var topic in Rgaa.Topics)
        {
            var inTopic = failed.Where(c => c.Topic == topic.Number).ToList();
            if (inTopic.Count == 0)
            {
                continue;
            }

            writer.Raw("<h3>").Text($"{topic.Number}. {topic.Title}").Raw("</h3>\n");
            foreach (var criterion in inTopic)
            {
                var row = rows.GetValueOrDefault(criterion.Key);
                writer.Raw("<h4>").Text($"Critère {criterion.Number} : {criterion.Title}").Raw("</h4>\n<dl class=\"facts\">\n");
                Fact(writer, "WCAG", Wcag(criterion));
                var pages = row?.PageOutcomes is { } outcomes
                    ? table.Pages.Where((_, index) => index < outcomes.Count && outcomes[index] == AuditOutcome.Fail).Select(p => p.Url).ToList()
                    : [];
                Fact(writer, "Pages non conformes", pages.Count > 0 ? string.Join(", ", pages)
                    : row?.Own == AuditOutcome.Fail ? "Le critère dans son ensemble" : "Non indiqué");
                if (!string.IsNullOrWhiteSpace(row?.Note))
                {
                    Fact(writer, "Note de l'auditeur", row.Note);
                }

                if (row is { Violations: > 0 })
                {
                    Fact(writer, "Analyse automatique", $"{Number(row.Violations)} problème(s) relevé(s) par les règles associées à ses tests");
                }

                writer.Raw("</dl>\n");
                foreach (var finding in findings[criterion.Key])
                {
                    writer.Raw("<h5>").Text($"Constat : {finding.Title}").Raw("</h5>\n<dl class=\"facts\">\n");
                    Fact(writer, "Gravité", text["audit.severity." + finding.Severity]);
                    Fact(writer, "Pages", finding.Pages.Count == 0 ? "Tout le site" : string.Join(", ", finding.Pages));
                    if (finding.AffectedUsers.Count > 0)
                    {
                        Fact(writer, "Utilisateurs concernés", string.Join(", ", finding.AffectedUsers.Select(u => text["audit.users." + u])));
                    }

                    if (!string.IsNullOrWhiteSpace(finding.StepsToReproduce))
                    {
                        Fact(writer, "Description du problème", finding.StepsToReproduce);
                    }

                    if (!string.IsNullOrWhiteSpace(finding.Recommendation))
                    {
                        Fact(writer, "Recommandation", finding.Recommendation);
                    }

                    writer.Raw("</dl>\n");
                }

                if (row is { Evidence.Count: > 0 })
                {
                    writer.Raw("<p class=\"label\">Preuves :</p>\n");
                    AuditReportHtml.Evidence(writer, row.Evidence, text, installationUrl);
                }
            }
        }

        writer.Raw("</section>\n");
    }

    private static void Criteria(ReportHtml.Writer writer, AuditTable table, RgaaRates rates)
    {
        writer.Raw("<section aria-labelledby=\"criteres\">\n<h2 id=\"criteres\">Résultats par critère</h2>\n");
        var rows = table.Criteria.ToDictionary(r => r.Number, StringComparer.Ordinal);
        if (table.Pages.Count > 0)
        {
            writer.Raw("<p>Pour chaque page : C conforme, NC non conforme, NA non applicable, NT non testé. ");
            writer.Raw("Les pages sont numérotées comme dans l'échantillon.</p>\n");
        }

        foreach (var topic in Rgaa.Topics)
        {
            writer.Raw("<table class=\"criteria-table rgaa-grid\">\n<caption>").Text($"{topic.Number}. {topic.Title}").Raw("</caption>\n<thead>\n<tr>")
                .Raw("<th scope=\"col\">Critère</th><th scope=\"col\">Statut</th>");
            for (var index = 1; index <= table.Pages.Count; index++)
            {
                writer.Raw("<th scope=\"col\">").Text(Page(index)).Raw("</th>");
            }

            writer.Raw("</tr>\n</thead>\n<tbody>\n");
            foreach (var criterion in topic.Criteria)
            {
                var status = rates.Statuses.GetValueOrDefault(criterion.Key, RgaaStatus.NotTested);
                var row = rows.GetValueOrDefault(criterion.Key);
                writer.Raw("<tr><th scope=\"row\">").Text($"{criterion.Number} {criterion.Title}").Raw("<br><span class=\"wcag\">")
                    .Text("WCAG " + Wcag(criterion)).Raw("</span></th>");
                writer.Raw($"<td class=\"status status-{Short(status).ToLowerInvariant()}\">").Text(StatusName(status)).Raw("</td>");
                for (var index = 0; index < table.Pages.Count; index++)
                {
                    var outcome = row?.PageOutcomes is { } outcomes && index < outcomes.Count && outcomes[index] != AuditOutcome.NotChecked
                        ? outcomes[index]
                        : row?.Own ?? AuditOutcome.NotChecked;
                    var cell = RgaaRateCalculator.Cell(outcome);
                    writer.Raw("<td>").Raw($"<abbr title=\"{StatusName(cell)}\">").Text(Short(cell)).Raw("</abbr></td>");
                }

                writer.Raw("</tr>\n");
            }

            writer.Raw("</tbody>\n</table>\n");
        }

        writer.Raw("</section>\n");
    }

    private static void Method(ReportHtml.Writer writer, AuditTable table)
    {
        writer.Raw("<section aria-labelledby=\"methode\">\n<h2 id=\"methode\">Méthode et limites</h2>\n<ul>\n");
        writer.Raw("<li>").Text(
            $"Chaque page de l'échantillon est vérifiée au regard des {Number(Rgaa.Criteria.Count)} critères du RGAA {Rgaa.Version}. " +
            "Un critère est validé pour une page lorsque tous les éléments de la page passent ses tests ; un seul élément en échec " +
            "le rend non conforme.").Raw("</li>\n");
        writer.Raw("<li>Lorsqu'un résultat est donné pour un critère dans son ensemble, il vaut pour chaque page qui n'a pas ")
            .Raw("son propre résultat.</li>\n");
        writer.Raw("<li>Les taux sont calculés comme la grille d'audit du RGAA : pourcentage de critères respectés (critères ")
            .Raw("conformes sur critères applicables) et moyenne des taux des pages, arrondie au dixième.</li>\n");
        writer.Raw("<li>L'analyse automatique ne relève qu'une partie des erreurs ; ses résultats sont associés à un critère ")
            .Raw("par les tests du RGAA que ses règles indiquent. Seule la vérification manuelle établit le statut d'un critère.</li>\n");
        writer.Raw("<li>L'audit porte sur un échantillon de pages ; d'autres pages du site peuvent présenter d'autres erreurs.</li>\n");
        if (table.LockedAt is null)
        {
            writer.Raw("<li>L'audit n'est pas terminé : les résultats peuvent encore changer.</li>\n");
        }

        writer.Raw("<li>").Text(Notice).Raw("</li>\n</ul>\n</section>\n");
    }

    private static string Wcag(RgaaCriterion criterion) =>
        string.Join(", ", criterion.Wcag.Select(number => WcagCatalog.Find(number) is { } found
            ? $"{number} {found.Name("fr")} ({found.Level})"
            : number));

    private static string Page(int position) => "P" + position.ToString("00", CultureInfo.InvariantCulture);

    private static string Number(int value) => value.ToString("N0", French);

    private static string Day(DateOnly date) => date.ToString("d MMMM yyyy", French);

    private static void Fact(ReportHtml.Writer writer, string term, string value) =>
        writer.Raw("<dt>").Text(term).Raw("</dt><dd>").Text(value).Raw("</dd>\n");

    private const string Style = """
        .rates { font-size: 1.15rem; }
        .rgaa-grid th[scope="row"] { width: 55%; }
        .rgaa-grid .wcag { font-weight: normal; font-size: 0.9rem; }
        .rgaa-grid abbr { text-decoration: none; }
        """;
}
