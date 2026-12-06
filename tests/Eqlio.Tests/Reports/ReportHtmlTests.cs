using Eqlio.Core.Reports;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Reports;

public sealed class ReportHtmlTests
{
    [Fact]
    public void Every_language_has_the_same_texts()
    {
        var english = ReportText.English.Keys.Order().ToList();
        foreach (var language in Eqlio.Core.Localization.InterfaceLanguages.All)
        {
            var text = ReportText.For(language);
            Assert.Equal(language, text.Language);
            Assert.Equal(english, text.Keys.Order());
        }
    }

    [Fact]
    public void Markup_from_the_site_is_shown_as_text_and_only_web_links_are_links()
    {
        var hostile = "<script>alert(1)</script><img src=x onerror=alert(2)>";
        var report = ReportHtml.Render(Data("tr", new ReportIssue(
            1, "image-alt", Severity.Critical, "Images must have alternative text", "\"quoted\" & <b>bold</b>",
            "javascript:alert(3)", ["1.1.1"], ["https://example.com/ü?a=1&b=<2>"], 1, ["desktop"],
            [new ReportElement("https://example.com/ü?a=1&b=<2>", "img[onerror]", hostile, ["desktop"])])));

        Assert.DoesNotContain("<script>", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", report.Html, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", report.Html, StringComparison.Ordinal);
        Assert.Contains("https://example.com/ü?a=1&amp;b=&lt;2&gt;", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("javascript:", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain(report.Links, link => link.Href.StartsWith("javascript", StringComparison.Ordinal));

        // Self-contained: no script, and nothing to fetch.
        Assert.DoesNotMatch(@"<[^>]*\s(src|srcset|data)=", report.Html);
        Assert.DoesNotMatch("<(link|script|iframe|object|embed)\\b", report.Html);
        Assert.Contains("<html lang=\"tr\">", report.Html, StringComparison.Ordinal);
        // The rule's name is in the report's language; the description it has none for is marked as English.
        Assert.Contains("<h4>Görsellerin alternatif metni olmalı</h4>", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("Images must have alternative text", report.Html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("tr", "Görsellerin alternatif metni olmalı")]
    [InlineData("de", "Abbildungen müssen einen Alternativtext besitzen.")]
    [InlineData("fr", "Les images doivent avoir une alternative textuelle")]
    [InlineData("es", "Las imágenes deben tener texto alternativo")]
    [InlineData("it", "Le immagini devono avere un testo alternativo")]
    [InlineData("pl", "Obrazy muszą mieć tekst alternatywny")]
    [InlineData("pt", "As imagens devem ter texto alternativo")]
    [InlineData("nl", "Afbeeldingen moeten een tekstalternatief hebben")]
    public void Rule_names_and_descriptions_are_in_the_report_language_and_link_to_the_help_page(string language, string help)
    {
        var report = ReportHtml.Render(Data(language, new ReportIssue(
            1, "image-alt", Severity.Critical, "Images must have alternative text", "Ensures <img> elements have alternative text",
            "https://example.org/rules/image-alt", ["1.1.1"], ["https://example.com/"], 1, ["desktop"], [])) with
        {
            InstallationUrl = "https://eqlio.example.org",
        });

        Assert.Equal(help, RuleTexts.Help(language, "image-alt", "Images must have alternative text").Text);
        Assert.Contains($"<h4>{help}</h4>", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("<span lang=\"en\">", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("Images must have alternative text", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("Ensures <img>", report.Html, StringComparison.Ordinal);
        Assert.Contains(report.Links, link => link.Href == "https://eqlio.example.org/rules/image-alt/help");
        Assert.DoesNotContain(report.Links, link => link.Href.StartsWith("https://example.org/", StringComparison.Ordinal));
        Assert.Contains(ReportText.For(language)["limitHelpPages", "https://eqlio.example.org"], report.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_rule_without_a_help_page_or_a_translation_links_the_engine_page_and_is_marked_english()
    {
        var report = ReportHtml.Render(Data("de", new ReportIssue(
            1, "made-up-rule", Severity.Minor, "Made-up rule", "Checks something", "https://example.org/rules/made-up-rule",
            [], ["https://example.com/"], 1, ["desktop"], [])) with
        {
            InstallationUrl = "https://eqlio.example.org",
        });

        Assert.Contains("<span lang=\"en\">Made-up rule</span>", report.Html, StringComparison.Ordinal);
        Assert.Contains("<span lang=\"en\">Checks something</span>", report.Html, StringComparison.Ordinal);
        Assert.Contains("<a href=\"https://example.org/rules/made-up-rule\" hreflang=\"en\">", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain(ReportText.German["limitHelpPages", "https://eqlio.example.org"], report.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_the_installation_address_the_engine_page_is_linked()
    {
        var report = ReportHtml.Render(Data("en", new ReportIssue(
            1, "image-alt", Severity.Critical, "Images must have alternative text", null, "https://example.org/rules/image-alt",
            ["1.1.1"], ["https://example.com/"], 1, ["desktop"], [])));

        Assert.Contains(report.Links, link => link.Href == "https://example.org/rules/image-alt");
        Assert.DoesNotContain(report.Links, link => link.Href.Contains("/help", StringComparison.Ordinal));
    }

    [Fact]
    public void Each_page_says_in_the_report_language_why_it_was_not_checked_or_at_which_size()
    {
        var data = Data("tr") with
        {
            Pages =
            [
                new ReportPage("https://example.com/", ScanPageStatus.Completed, null, 200, "Home", 0,
                    Viewports: ["desktop"],
                    ViewportProblems: [new ViewportProblem("mobile", ScanProblem.Of(ScanProblemCode.Timeout, ("seconds", 30)))]),
                new ReportPage("https://example.com/old", ScanPageStatus.Completed, null, 200, null, 0, Viewports: ["desktop"]),
                new ReportPage("https://example.com/both", ScanPageStatus.Completed, null, 200, null, 0, Viewports: ["desktop", "mobile"]),
                new ReportPage("https://example.com/missing", ScanPageStatus.Failed, ScanPageReason.HttpError, 404, null, 0,
                    Error: "The page answered with HTTP status 404.", Problem: ScanProblem.Of(ScanProblemCode.HttpStatus, ("status", 404))),
                new ReportPage("https://example.com/older", ScanPageStatus.Failed, ScanPageReason.LoadFailed, null, null, 0),
                new ReportPage("https://example.com/odd", ScanPageStatus.Failed, null, null, null, 0, Error: "Something odd"),
            ],
        };

        var html = ReportHtml.Render(data).Html;

        Assert.Contains("<td>Denetlendi<br>Mobil (390 × 844) boyutunda denetlenemedi: Sayfanın yüklenmesi 30 saniye içinde bitmedi.</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td>Denetlendi<br>Şu boyutta denetlenemedi: Mobil (390 × 844)</td>", html, StringComparison.Ordinal);
        Assert.Contains("https://example.com/both</th><td>Denetlendi</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td>Başarısız<br>Site HTTP 404 durum koduyla yanıt verdi.</td>", html, StringComparison.Ordinal);
        // Pages stored before problem codes keep the short reason, or the English message as a detail.
        Assert.Contains("<td>Başarısız: yüklenemedi</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td>Başarısız<br>Bir sorun oluştu. Ayrıntı: Something odd</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_summary_report_shows_each_issue_as_a_table_row()
    {
        var pages = Enumerable.Range(0, 30).Select(n => $"https://example.com/p/{n}").ToList();
        var issue = new ReportIssue(
            1, "image-alt", Severity.Critical, "Images must have alternative text", "Ensures images have text", null, ["1.1.1"], pages, 30,
            ["desktop"], [new ReportElement(pages[0], "img", "<img src=\"a.png\">", ["desktop"])]);
        var full = ReportHtml.Render(Data("tr", issue) with { InstallationUrl = "https://eqlio.example.org" });
        var summary = ReportHtml.Render(Data("tr", issue with { Samples = [] }) with
        {
            Detail = ReportDetail.Summary,
            InstallationUrl = "https://eqlio.example.org",
        });

        Assert.Contains(ReportText.Turkish["samples"], full.Html, StringComparison.Ordinal);
        Assert.Contains("https://example.com/p/19<", full.Html, StringComparison.Ordinal);
        Assert.DoesNotContain(ReportText.Turkish["samples"], summary.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("https://example.com/p/1<", summary.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("<article", summary.Html, StringComparison.Ordinal);
        Assert.Contains(
            "<tr><th scope=\"row\">Görsellerin alternatif metni olmalı<br><code>image-alt</code></th><td>Kritik</td>",
            summary.Html, StringComparison.Ordinal);
        Assert.Contains(ReportText.Turkish["issueTableCaption", "1.1.1"], summary.Html, StringComparison.Ordinal);
        Assert.Contains(summary.Links, link => link.Href == "https://eqlio.example.org/rules/image-alt/help");
        Assert.Contains(ReportText.Turkish["detail.Summary"], summary.Html, StringComparison.Ordinal);
        Assert.Contains(ReportText.Turkish["limitSummary"], summary.Html, StringComparison.Ordinal);
    }

    [Fact]
    public void The_rule_texts_are_the_web_interface_files()
    {
        // Every rule with a help page has a name in every interface language; the help pages are the interface's English pages.
        Assert.True(RuleTexts.RulesWithHelpPage.Count >= 50, $"{RuleTexts.RulesWithHelpPage.Count} help pages.");
        Assert.Contains("image-alt", RuleTexts.RulesWithHelpPage);
        foreach (var language in Eqlio.Core.Localization.InterfaceLanguages.All.Where(l => l != "en"))
        {
            Assert.True(RuleTexts.Count(language) >= 90, $"{RuleTexts.Count(language)} {language} rule texts.");
            foreach (var rule in RuleTexts.RulesWithHelpPage)
            {
                Assert.Null(RuleTexts.Help(language, rule, "x").Lang);
                Assert.Null(RuleTexts.Description(language, rule, "x").Lang);
            }
        }

        // Eqlio's German corrections replace the engine's text.
        Assert.Equal("Formularelemente müssen eine Beschriftung haben.", RuleTexts.Help("de", "label", "x").Text);
        Assert.Equal(new ShownRuleText("Some rule", null), RuleTexts.Help("en", "image-alt", "Some rule"));
    }

    [Fact]
    public void The_report_says_it_is_an_automated_check_and_lists_issues_under_their_first_criterion()
    {
        var report = ReportHtml.Render(Data("en", new ReportIssue(
            1, "link-name", Severity.Serious, "Links must have discernible text", null, null, ["2.4.4", "4.1.2"],
            ["https://example.com/"], 2, ["desktop", "mobile"], [])));

        Assert.Contains(ReportText.English["notice"], report.Html, StringComparison.Ordinal);
        Assert.Contains("<h3 id=\"c-2-4-4\">2.4.4 Link Purpose (In Context) (level A)</h3>", report.Html, StringComparison.Ordinal);
        Assert.DoesNotContain("id=\"c-4-1-2\"", report.Html, StringComparison.Ordinal);
        Assert.Contains("2.4.4 Link Purpose (In Context) (A), 4.1.2 Name, Role, Value (A)", report.Html, StringComparison.Ordinal);
        Assert.Contains(new ReportLink("#summary", "Summary"), report.Links);
        Assert.Contains(report.Links, link => link.Href == "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context");
        Assert.DoesNotContain("conformant", report.Html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_summary_says_what_changed_since_the_scan_before()
    {
        var changes = new ReportChanges(true, new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero), 4, 1, 0, 2, 5);
        var report = ReportHtml.Render(Data("en") with { Changes = changes });
        Assert.Contains("<h3>Changes since the scan before</h3>", report.Html, StringComparison.Ordinal);
        Assert.Contains("<li>Pages both scans checked: 4</li>", report.Html, StringComparison.Ordinal);
        Assert.Contains("<li>New issues: 1</li>", report.Html, StringComparison.Ordinal);
        Assert.Contains("<li>Fixed issues: 2</li>", report.Html, StringComparison.Ordinal);
        Assert.Contains("<li>Issues still there: 5</li>", report.Html, StringComparison.Ordinal);
        Assert.Contains("is not counted as fixed", report.Html, StringComparison.Ordinal);

        report = ReportHtml.Render(Data("tr") with { Changes = ReportChanges.None });
        Assert.Contains("<h3>Önceki taramadan bu yana değişenler</h3>", report.Html, StringComparison.Ordinal);
        Assert.Contains("karşılaştırılacak daha önce tamamlanmış bir taraması yok", report.Html, StringComparison.Ordinal);

        // A scan that is not completed has no comparison.
        Assert.DoesNotContain("Changes since the scan before", ReportHtml.Render(Data("en")).Html, StringComparison.Ordinal);
    }

    private static ReportData Data(string language, params ReportIssue[] issues) => new()
    {
        Language = language,
        ProjectName = "Example",
        StartUrl = "https://example.com/",
        Mode = ScanMode.Site,
        Status = ScanStatus.Completed,
        WcagVersion = "2.2",
        WcagLevel = "AA",
        Viewports = ["desktop", "mobile"],
        EngineVersion = "4.11.0",
        ScanStartedAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
        ScanFinishedAt = new DateTimeOffset(2026, 12, 1, 10, 5, 0, TimeSpan.Zero),
        CreatedAt = new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero),
        Score = new ScanScore(37, AccessibilityScore.Version, new SeverityCounts(1, 0, 0, 0)),
        Pages = [new ReportPage("https://example.com/", ScanPageStatus.Completed, null, 200, "Home", issues.Length)],
        Issues = issues,
        BestPractices = [],
        ManualCriteria = [.. WcagCatalog.For("2.2", "AA").Where(c => c.Automation == WcagAutomation.Manual)],
        PartialCriteriaCount = 3,
    };
}
