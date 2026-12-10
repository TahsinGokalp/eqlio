using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Data;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Core.Statements;
using Eqlio.Scanner.Reports;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Accessibility statements of every template, built by the worker's builder: the wording of their source, the
/// organisation's responsibility, and an HTML page with no axe-core violations; one is also checked as a tagged PDF.
/// </summary>
[Collection(CrawlCollection.Name)]
public sealed class StatementReportScanTests(CrawlFixture fixture, ITestOutputHelper output)
{
    public static TheoryData<string, string, string?, bool, bool> Variants => new()
    {
        { "eu", "en", null, false, false },
        { "eu", "tr", null, false, false },
        { "eu", "es", null, false, false },
        { "eu", "pl", null, false, false },
        { "eu", "it", null, false, false },
        { "eu", "pt", null, true, false },
        { "eu", "nl", null, false, false },
        { "eu", "de", null, true, false },
        { "germany", "de", "bitv", false, false },
        { "germany", "de", "bfsg", false, false },
        { "unitedKingdom", "en", null, false, false },
        { "unitedKingdom", "en", null, true, true },
        { "france", "fr", null, false, false },
        { "france", "fr", null, true, false },
    };

    [Theory]
    [MemberData(nameof(Variants))]
    public async Task Every_template_is_an_accessible_page_in_its_language(string template, string language, string? basis, bool mobile, bool northernIreland)
    {
        await using var db = await fixture.NewDatabaseAsync();
        var (auditId, statementId) = await SeedAsync(db, Enum.Parse<StatementTemplate>(template, true), language,
            basis is null ? null : Enum.Parse<GermanBasis>(basis, true), mobile, northernIreland);
        var built = await BuildAsync(db, auditId, statementId, language);

        var html = await File.ReadAllTextAsync(fixture.Evidence.Resolve(built.HtmlPath)!);
        Assert.Contains($"<html lang=\"{language}\">", html, StringComparison.Ordinal);
        // Text a person entered is shown as text, never as markup.
        Assert.Contains("Beispiel &lt;b&gt;Amt&lt;/b&gt; — ığüşöçİ", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);

        foreach (var expected in Expected(template, language, basis, mobile, northernIreland))
        {
            Assert.Contains(expected, html, StringComparison.Ordinal);
        }

        await CheckHtmlAsync(html);
    }

    [Fact]
    public async Task A_statement_is_also_a_tagged_pdf()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var (auditId, statementId) = await SeedAsync(db, StatementTemplate.Eu, "en", null, false, false);
        // With the organisation's name and logo, which the page and the PDF show at the top.
        await ReportBrandingCheck.SeedAsync(db, "Agency logo");
        var built = await BuildAsync(db, auditId, statementId, "en");

        var html = await File.ReadAllTextAsync(fixture.Evidence.Resolve(built.HtmlPath)!);
        ReportBrandingCheck.AssertInHtml(html, "Agency logo", "image/svg+xml");
        await CheckHtmlAsync(html);

        var pdfPath = fixture.Evidence.Resolve(built.PdfPath)!;
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            var text = Squeeze(string.Join("\n", pdf.GetPages().Select(page => page.Text)));
            Assert.Contains(Squeeze("Compliance status"), text, StringComparison.Ordinal);
            Assert.Contains(Squeeze("is responsible for this statement"), text, StringComparison.Ordinal);
            Assert.Equal("Accessibility statement", pdf.Information.Title);
            Assert.True(pdf.Structure.Catalog.CatalogDictionary.ContainsKey(UglyToad.PdfPig.Tokens.NameToken.Create("StructTreeRoot")));
        }

        ReportBrandingCheck.AssertInPdf(pdfPath, "Agency logo");
        if (await VeraPdf.ValidateAsync(pdfPath) is { } validation)
        {
            output.WriteLine(validation.Output);
            Assert.True(validation.Passed, validation.Output);
        }
    }

    /// <summary>Sentences each template must carry, from its source.</summary>
    private static IEnumerable<string> Expected(string template, string language, string? basis, bool mobile, bool northernIreland)
    {
        switch (template, language, basis)
        {
            case ("eu", "en", _):
                yield return "<h1>Accessibility statement</h1>";
                yield return "is committed to making its website accessible, in accordance with the Web Accessibility Act.";
                yield return "This website is partially compliant with the Web Content Accessibility Guidelines (WCAG) 2.2, Level AA, due to the non-compliances and the exemptions listed below.";
                yield return "<h2>Non-accessible content</h2>";
                yield return "The logo has no text alternative (success criterion 1.1.1)";
                yield return "<h3>Disproportionate burden</h3>";
                yield return "<h2>Preparation of this accessibility statement</h2>";
                yield return "This statement was prepared on 4 December 2026.";
                yield return "on a sample of 2 pages";
                yield return "<h2>Feedback and contact information</h2>";
                yield return "<h2>Enforcement procedure</h2>";
                yield return "is responsible for this statement and the accuracy of what it says.";
                break;
            case ("eu", "tr", _):
                yield return "<h1>Erişilebilirlik beyanı</h1>";
                yield return "<h2>Uyum durumu</h2>";
                yield return "kısmen uyumludur";
                yield return "(1.1.1 başarı ölçütü)";
                yield return "<h3>Orantısız yük</h3>";
                yield return "Bu beyan 4 Aralık 2026 tarihinde hazırlanmıştır.";
                yield return "2 sayfalık bir örneklem";
                yield return "içeriğinden ve doğruluğundan Beispiel &lt;b&gt;Amt&lt;/b&gt; — ığüşöçİ sorumludur.";
                break;
            case ("eu", "es", _):
                yield return "<h1>Declaración de accesibilidad</h1>";
                yield return "se ha comprometido a hacer accesible su sitio web, de conformidad con";
                yield return "<h2>Situación de cumplimiento</h2>";
                yield return "El sitio web es parcialmente conforme con las Pautas de Accesibilidad para el Contenido Web (WCAG) 2.2, nivel AA debido a la falta de conformidad de los aspectos y las excepciones que se indican a continuación.";
                yield return "<h2>Contenido no accesible</h2>";
                yield return "(criterio de conformidad 1.1.1)";
                yield return "<h3>Carga desproporcionada</h3>";
                yield return "La presente declaración fue preparada el 4 de diciembre de 2026.";
                yield return "sobre una muestra de 2 páginas";
                yield return "<h2>Procedimiento de aplicación</h2>";
                yield return "es responsable de esta declaración y de la exactitud de su contenido.";
                break;
            case ("eu", "pl", _):
                yield return "<h1>Oświadczenie w sprawie dostępności</h1>";
                yield return "zobowiązuje się zapewnić dostępność swojej strony internetowej zgodnie z";
                yield return "<h2>Status pod względem zgodności</h2>";
                yield return "Niniejsza strona internetowa jest częściowo zgodna z Wytycznymi dotyczącymi dostępności treści internetowych (WCAG) 2.2 na poziomie AA, z powodu niezgodności i wyłączeń wymienionych poniżej.";
                yield return "<h2>Treści niedostępne</h2>";
                yield return "(kryterium sukcesu 1.1.1)";
                yield return "<h3>Nieproporcjonalne obciążenie</h3>";
                yield return "Niniejsze oświadczenie sporządzono dnia 4 grudnia 2026 r.";
                yield return "na próbie obejmującej 2 strony";
                yield return "<h2>Postępowanie odwoławcze</h2>";
                yield return "Za treść tego oświadczenia i jej prawidłowość odpowiada Beispiel &lt;b&gt;Amt&lt;/b&gt; — ığüşöçİ.";
                break;
            case ("eu", "it", _):
                yield return "<h1>Dichiarazione di accessibilità</h1>";
                yield return "si impegna a rendere il suo sito web accessibile, in conformità con";
                yield return "<h2>Stato di conformità</h2>";
                yield return "Questo sito web è parzialmente conforme alle Linee guida per l'accessibilità dei contenuti Web (WCAG) 2.2, livello AA, in ragione dei casi di non conformità e delle deroghe elencati di seguito.";
                yield return "<h2>Contenuti non accessibili</h2>";
                yield return "(criterio di successo 1.1.1)";
                yield return "<h3>Onere sproporzionato</h3>";
                yield return "La presente dichiarazione è stata redatta il 4 dicembre 2026.";
                yield return "su un campione di 2 pagine";
                yield return "<h2>Procedura di attuazione</h2>";
                yield return "è responsabile di questa dichiarazione e dell'esattezza del suo contenuto.";
                break;
            case ("eu", "nl", _):
                yield return "<h1>Toegankelijkheidsverklaring</h1>";
                yield return "streeft ernaar de website toegankelijk te maken, overeenkomstig";
                yield return "<h2>Nalevingsstatus</h2>";
                yield return "Deze website voldoet gedeeltelijk aan de Richtlijnen voor Toegankelijkheid van Webcontent (WCAG) 2.2, niveau AA, omdat niet aan de onderstaande eisen is voldaan en omdat de volgende vrijstellingen gelden.";
                yield return "<h2>Niet-toegankelijke inhoud</h2>";
                yield return "(succescriterium 1.1.1)";
                yield return "<h3>Onevenredige last</h3>";
                yield return "Deze toegankelijkheidsverklaring is opgesteld op 4 december 2026.";
                yield return "op een steekproef van 2 pagina's";
                yield return "<h2>Handhavingsprocedure</h2>";
                yield return "is verantwoordelijk voor deze verklaring en de juistheid van de inhoud.";
                break;
            case ("eu", "pt", _):
                yield return "<h1>Declaração de acessibilidade</h1>";
                yield return "compromete-se a disponibilizar a sua aplicação móvel, em conformidade com";
                yield return "<h2>Estado de conformidade</h2>";
                yield return "Esta aplicação móvel é parcialmente conforme com as Diretrizes de Acessibilidade para Conteúdo Web (WCAG) 2.2, nível AA, em resultado das não conformidades e das isenções indicadas infra.";
                yield return "<h2>Conteúdo não acessível</h2>";
                yield return "(critério de sucesso 1.1.1)";
                yield return "<h3>Encargo desproporcionado</h3>";
                yield return "Esta declaração foi elaborada em 4 de dezembro de 2026.";
                yield return "Esta aplicação móvel foi avaliada tendo como referência";
                yield return "numa amostra de 2 ecrãs";
                yield return "<h2>Procedimento de execução</h2>";
                yield return "é responsável por esta declaração e pela exatidão do seu conteúdo.";
                break;
            case ("eu", "de", _):
                yield return "<h1>Erklärung zur Barrierefreiheit</h1>";
                yield return "die mobile Anwendung im Einklang mit";
                yield return "<h2>Stand der Vereinbarkeit mit den Anforderungen</h2>";
                yield return "Diese mobile Anwendung ist wegen der folgenden Unvereinbarkeiten und Ausnahmen teilweise mit den Web Content Accessibility Guidelines (WCAG) 2.2, Konformitätsstufe AA vereinbar.";
                yield return "<h3>Unverhältnismäßige Belastung</h3>";
                yield return "Diese Erklärung wurde am 4. Dezember 2026 erstellt.";
                yield return "2 Ansichten";
                yield return "<h2>Durchsetzungsverfahren</h2>";
                break;
            case ("germany", _, "bitv"):
                yield return "<h1>Erklärung zur Barrierefreiheit</h1>";
                yield return "im Einklang mit dem Behindertengleichstellungsgesetz (BGG) und der Barrierefreie-Informationstechnik-Verordnung (BITV 2.0)";
                yield return "Die Bewertung wurde durch Beispiel &lt;b&gt;Amt&lt;/b&gt; — ığüşöçİ selbst vorgenommen.";
                yield return "spätestens innerhalb eines Monats";
                yield return "<h2>Schlichtungsverfahren</h2>";
                yield return "<a href=\"https://www.schlichtungsstelle-bgg.de/\">Schlichtungsstelle nach dem Behindertengleichstellungsgesetz (BGG)</a>";
                yield return "Für den Inhalt dieser Erklärung und ihre Richtigkeit ist";
                break;
            case ("germany", _, "bfsg"):
                yield return "<h1>Informationen zur Barrierefreiheit</h1>";
                yield return "§ 14 und Anlage 3 des Barrierefreiheitsstärkungsgesetzes (BFSG)";
                yield return "<h2>Allgemeine Beschreibung der Dienstleistung</h2>";
                yield return "<h2>Erläuterungen zur Durchführung der Dienstleistung</h2>";
                yield return "<h2>Wie die Dienstleistung die Barrierefreiheitsanforderungen erfüllt</h2>";
                yield return "<h2>Zuständige Marktüberwachungsbehörde</h2>";
                yield return "Für den Inhalt dieser Informationen und ihre Richtigkeit ist";
                break;
            case ("france", _, _):
                yield return "<h1>Déclaration d'accessibilité</h1>";
                yield return $"s'engage à rendre {(mobile ? "son application mobile" : "son site internet")} accessible conformément à l'article 47 de la loi n° 2005-102 du 11 février 2005.";
                yield return "<a href=\"https://example.com/schema\">Schéma pluriannuel de mise en accessibilité</a>";
                yield return "<h2>État de conformité</h2>";
                yield return "Example portal est partiellement conforme avec le référentiel général d'amélioration de l'accessibilité (RGAA), version 4.1.2.";
                yield return "<h3>Résultats des tests</h3>";
                yield return "L'audit de conformité réalisé en interne révèle que :";
                // 105 of the 106 criteria are met; the home page meets all, the contact page one of the two that apply to it.
                yield return "99,06\u202f% des critères du RGAA sont respectés ;";
                yield return "le taux moyen de conformité du service en ligne s'élève à 75\u202f%.";
                yield return "<h3>Non-conformité</h3>";
                yield return "<h3>Dérogations pour charge disproportionnée</h3>";
                yield return "<h3>Contenus non soumis à l'obligation d'accessibilité</h3>";
                yield return "Cette déclaration a été établie le 4 décembre 2026. Elle a été mise à jour le 1 décembre 2026.";
                yield return "<h3>Environnement de test</h3>";
                yield return "<li>https://example.com/contact</li>";
                yield return "<h2>Retour d'information et contact</h2>";
                yield return "<h2>Voies de recours</h2>";
                yield return "<a href=\"https://www.defenseurdesdroits.fr/nous-contacter-355\">Écrire un message au Défenseur des droits</a>";
                yield return "est responsable de cette déclaration et de l'exactitude de son contenu.";
                break;
            default:
                var subject = mobile ? "mobile application" : "website";
                yield return "<h1>Accessibility statement for Example portal</h1>";
                yield return $"<h2>Technical information about this {subject}’s accessibility</h2>";
                yield return $"is committed to making its {subject} accessible, in accordance with the Public Sector Bodies (Websites and Mobile Applications) (No. 2) Accessibility Regulations 2018.";
                yield return "<h3>Compliance status</h3>";
                yield return $"This {subject} is partially compliant with the <a href=\"https://www.w3.org/TR/WCAG22/\">Web Content Accessibility Guidelines version 2.2 AA standard</a>, due to the non-compliances and exemptions listed below.";
                yield return "The content listed below is non-accessible for the following reasons.";
                yield return "<h3>Non-compliance with the accessibility regulations</h3>";
                yield return "The logo has no text alternative. This fails WCAG 2.2 success criterion 1.1.1.";
                yield return "<h3>Content that’s not within the scope of the accessibility regulations</h3>";
                yield return "This statement was prepared on 4 December 2026. It was last reviewed on 1 December 2026.";
                yield return northernIreland
                    ? "<a href=\"https://www.equalityni.org/Home\">Equality Commission for Northern Ireland (ECNI)</a>"
                    : "The Equality and Human Rights Commission (EHRC) is responsible for enforcing the Public Sector Bodies (Websites and Mobile Applications) (No. 2) Accessibility Regulations 2018 (the ‘accessibility regulations’).";
                break;
        }
    }

    private async Task<AuditReport> BuildAsync(EqlioDbContext db, Guid auditId, Guid statementId, string language)
    {
        var report = new AuditReport
        {
            Id = Guid.CreateVersion7(),
            AuditId = auditId,
            StatementId = statementId,
            Kind = AuditReportKind.Statement,
            Language = language,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.AuditReports.Add(report);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await new AuditReportBuilder(db, fixture.Scanner, fixture.Evidence, TimeProvider.System, new TestOutputLogger<AuditReportBuilder>(output))
            .BuildAsync(report.Id, CancellationToken.None);
        var built = await db.AuditReports.AsNoTracking().FirstAsync(r => r.Id == report.Id);
        Assert.True(built.Error is null, built.Error);
        Assert.Equal(ScanReportStatus.Ready, built.Status);
        return built;
    }

    /// <summary>A locked WCAG 2.2 AA audit of two pages and a statement of the template with every field filled in.</summary>
    private static async Task<(Guid Audit, Guid Statement)> SeedAsync(
        EqlioDbContext db, StatementTemplate template, string language, GermanBasis? basis, bool mobile, bool northernIreland)
    {
        var scan = await CrawlFixture.QueueScanAsync(db, "https://example.com/");
        var now = DateTimeOffset.UtcNow;
        var audit = new Audit
        {
            Id = Guid.CreateVersion7(),
            ProjectId = scan.ProjectId,
            Name = "Audit 2026",
            Date = new DateOnly(2026, 11, 30),
            WcagVersion = "2.2",
            WcagLevel = "AA",
            Platform = mobile ? AuditPlatform.Mobile : AuditPlatform.Web,
            Auditor = "Ada Auditor",
            Status = AuditStatus.Completed,
            LockedAt = now,
            CreatedAt = now,
            UpdatedAt = now,
            SamplePages =
            [
                new AuditSamplePage { Position = 0, Url = "https://example.com/", Title = "Home", PageType = SamplePageType.Home, Reason = SamplePageReason.Suggested },
                new AuditSamplePage { Position = 1, Url = "https://example.com/contact", Title = "Contact", PageType = SamplePageType.Contact, Reason = SamplePageReason.Suggested },
            ],
        };
        var france = template == StatementTemplate.France;
        if (france)
        {
            audit.Standard = AuditStandard.Rgaa;
            audit.WcagVersion = "2.1";
            audit.ChecklistVersion = "4.1.2";
        }

        db.Audits.Add(audit);
        if (france)
        {
            // Every criterion met on the home page; on the contact page 3.2 fails, 1.1 is met and the rest do not apply.
            foreach (var criterion in Eqlio.Core.Audits.France.Rgaa.Criteria)
            {
                db.AuditResults.Add(new AuditResult { AuditId = audit.Id, Criterion = criterion.Key, PageUrl = "https://example.com/", Outcome = AuditOutcome.Pass, UpdatedAt = now });
                db.AuditResults.Add(new AuditResult
                {
                    AuditId = audit.Id,
                    Criterion = criterion.Key,
                    PageUrl = "https://example.com/contact",
                    Outcome = criterion.Number switch { "3.2" => AuditOutcome.Fail, "1.1" => AuditOutcome.Pass, _ => AuditOutcome.NotApplicable },
                    UpdatedAt = now,
                });
            }
        }
        else
        {
            db.AuditResults.Add(new AuditResult { AuditId = audit.Id, Criterion = "1.1.1", Outcome = AuditOutcome.Fail, UpdatedAt = now });
        }

        const string Organisation = "Beispiel <b>Amt</b> — ığüşöçİ";
        var bfsg = basis == GermanBasis.Bfsg;
        var statement = new AccessibilityStatement
        {
            Id = Guid.CreateVersion7(),
            AuditId = audit.Id,
            Template = template,
            Language = language,
            CreatedAt = now,
            UpdatedAt = now,
            Content = new StatementContent
            {
                Basis = basis,
                SiteName = "Example portal",
                Organisation = Organisation,
                Scope = "https://example.com/ and its subdomains",
                Legislation = template == StatementTemplate.Germany
                    ? "dem Behindertengleichstellungsgesetz (BGG) und der Barrierefreie-Informationstechnik-Verordnung (BITV 2.0)"
                    : france ? StatementRules.FrenchLegislation : "the Web Accessibility Act",
                Standard = template == StatementTemplate.UnitedKingdom ? null
                    : france ? "le référentiel général d'amélioration de l'accessibilité (RGAA), version 4.1.2"
                    : StatementRules.StandardName(language, "2.2", "AA"),
                Status = bfsg ? null : ComplianceStatus.Partial,
                NonCompliances = france
                    ? [new StatementItem("RGAA-3.2", "Critère 3.2 : le texte gris du formulaire de contact manque de contraste.")]
                    : [new StatementItem("1.1.1", "The logo has no text alternative"), new StatementItem(null, "Some <i>older</i> PDF forms\ncannot be filled in")],
                DisproportionateBurden = "The archive viewer.\n\nIt will be replaced in 2027.",
                OutOfScope = "Live video streams.",
                Alternatives = "Call us for the archive.",
                PreparedOn = new DateOnly(2026, 12, 4),
                Method = EvaluationMethod.SelfAssessment,
                MethodNote = "Checked with a screen reader and a keyboard.",
                LastReviewedOn = new DateOnly(2026, 12, 1),
                FeedbackUrl = "https://example.com/feedback?a=1&b=2",
                ContactEmail = "access@example.com",
                ContactPhone = "+49 30 1234",
                ContactDetails = "Accessibility team, Room 1",
                EnforcementBody = template == StatementTemplate.Germany && !bfsg ? StatementRules.GermanConciliationBody : "Enforcement Agency",
                EnforcementUrl = template == StatementTemplate.Germany && !bfsg ? StatementRules.GermanConciliationUrl : "https://agency.example/",
                EnforcementContact = "Postbox 1",
                NorthernIreland = northernIreland,
                ServiceDescription = bfsg ? "Online banking for private customers." : null,
                ServiceDelivery = bfsg ? "Sign in, then choose an account." : null,
                Improvements = "We fix the forms by March 2027.",
                ReportUrl = "https://example.com/report.pdf",
                MultiYearPlanUrl = france ? "https://example.com/schema" : null,
                ActionPlanUrl = france ? "https://example.com/plan-2026" : null,
                Technologies = france ? "HTML5, CSS, JavaScript" : null,
                TestEnvironment = france ? "NVDA 2025.3 et Firefox 140 ; VoiceOver et Safari sous macOS 15" : null,
                Tools = france ? StatementRules.FrenchTools : null,
            },
        };
        db.AccessibilityStatements.Add(statement);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return (audit.Id, statement.Id);
    }

    /// <summary>Opens the page as a browser would offline, then checks it with axe-core and at 320 CSS pixels.</summary>
    private async Task CheckHtmlAsync(string html)
    {
        await using var context = await fixture.Scanner.OpenFixCheckContextAsync();
        var page = await context.NewPageAsync();
        var requests = new List<string>();
        page.Request += (_, request) => requests.Add(request.Url);
        await page.SetContentAsync(html);

        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions
            {
                Type = "tag",
                Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"],
            },
        });
        foreach (var violation in result.Violations)
        {
            output.WriteLine($"{violation.Id}: {string.Join(", ", violation.Nodes.Select(n => n.Target?.ToString()))}");
        }

        Assert.Empty(result.Violations);
        Assert.Empty(requests);

        await page.SetViewportSizeAsync(320, 640);
        var overflow = await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 0, $"The statement scrolls sideways by {overflow} px at 320 px.");
    }

    private static string Squeeze(string value) => string.Concat(value.Where(c => !char.IsWhiteSpace(c)));
}
