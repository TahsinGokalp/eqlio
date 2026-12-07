using Eqlio.Core.Ai;
using Eqlio.Core.Ai.Summary;
using Eqlio.Core.Issues;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Ai;

/// <summary>The facts a scan summary is written from, the check of its numbers and wording, and its place in the report.</summary>
public sealed class SummaryTests
{
    private const string SecretPage = "https://example.com/secret-account-page";

    [Fact]
    public void The_facts_hold_counts_names_and_gains_but_nothing_from_the_site()
    {
        var facts = SummaryFacts.From(Data(), earlierScore: 40, new ImportantPages([]), "tr");

        Assert.Equal(2, facts.PagesChecked);
        Assert.Equal(2, facts.Issues);
        Assert.Equal((1, 1), (facts.Critical, facts.Serious));

        // By priority: the critical missing alternative (50.7) just before the shared contrast issue (50.4); names
        // are in the summary's language.
        Assert.Equal(["kritik", "ciddi"], facts.MostImportantIssues.Select(i => i.Severity));
        Assert.Equal([51, 50], facts.MostImportantIssues.Select(i => i.Priority));
        var contrast = facts.MostImportantIssues[1];
        Assert.Equal("1.4.3", Assert.Single(contrast.Criteria).Number);
        Assert.True(contrast.SharedComponent);
        Assert.Contains("az görenler", contrast.AffectedGroups);

        // Each fix's gain is the score it leaves minus the score now.
        Assert.NotEmpty(facts.FixesThatGainMost);
        Assert.All(facts.FixesThatGainMost, fix => Assert.Equal(fix.ScoreAfterFix - facts.Score, fix.ScoreGain));
        Assert.True(facts.FixesThatGainMost.Zip(facts.FixesThatGainMost.Skip(1)).All(p => p.First.ScoreGain >= p.Second.ScoreGain));

        Assert.Contains(facts.AffectedGroups, g => g.Group == "görme engelliler ve ekran okuyucu kullananlar");
        Assert.True(facts.ChangesSinceLastScan.Compared);
        Assert.Equal(facts.Score - 40, facts.ChangesSinceLastScan.ScoreChange);

        var json = facts.ToJson();
        Assert.DoesNotContain("example.com", json);
        Assert.DoesNotContain("secret", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Example project", json);
        Assert.DoesNotContain("<img", json);
    }

    [Fact]
    public void Numbers_from_the_facts_pass_and_others_do_not()
    {
        var facts = SummaryFacts.From(Data(), earlierScore: 40, new ImportantPages([]), "en");
        var score = facts.Score!.Value;

        var good = SummaryCheck.Check(
            $"""
            Most important issues
            Text contrast (WCAG 1.4.3) fails on 2 pages; the score is {score} out of 100 under WCAG 2.2.
            1. Fix the contrast first.
            Change since the last scan
            1 issue is new and 1 was fixed; the score was 40.
            """,
            facts);
        Assert.True(good.Passed, string.Join(", ", good.UnknownNumbers));

        var madeUp = SummaryCheck.Check($"The score is {score}; 57 elements fail and 12% of pages are affected, see 1.4.11.", facts);
        Assert.False(madeUp.Passed);
        Assert.Equal(["57", "12", "1.4.11"], madeUp.UnknownNumbers);

        // Separators and leading zeros are read as the same number.
        var allowed = new HashSet<string> { "1234", "7", "2.2" };
        Assert.True(SummaryCheck.Check("1,234 and 1.234 and 07 and 2,2", allowed).Passed);
        Assert.False(SummaryCheck.Check("1,235", allowed).Passed);
        // French writes thousands with a (narrow) no-break space.
        Assert.True(SummaryCheck.Check("1\u00a0234 et 1\u202f234 problèmes, 7\u00a0%", allowed).Passed);
        Assert.False(SummaryCheck.Check("1\u00a0235", allowed).Passed);
        // Polish writes thousands with a no-break space and decimals with a comma.
        Assert.True(SummaryCheck.Check("1\u00a0234 problemy, WCAG 2,2, 7%", allowed).Passed);
        Assert.True(SummaryCheck.Check(" ", allowed).Empty);
    }

    [Theory]
    [InlineData("The site is compliant with WCAG.")]
    [InlineData("This makes the site non-compliant.")]
    [InlineData("The pages conform to level AA.")]
    [InlineData("The site meets WCAG 2.2.")]
    [InlineData("It is fully accessible.")]
    [InlineData("Site WCAG ile uyumlu.")]
    [InlineData("Bu sorunlar uyumsuzluk yaratır.")]
    [InlineData("Site standartları karşılıyor.")]
    [InlineData("Die Website ist WCAG-konform.")]
    [InlineData("Die Seite erfüllt die WCAG vollständig.")]
    [InlineData("Damit ist die Seite vollständig barrierefrei.")]
    [InlineData("Le site est conforme aux WCAG.")]
    [InlineData("Ces problèmes empêchent la conformité.")]
    [InlineData("Le site respecte les WCAG 2.2.")]
    [InlineData("Le site satisfait à toutes les exigences.")]
    [InlineData("Le site est désormais entièrement accessible.")]
    [InlineData("El sitio es conforme con las WCAG.")]
    [InlineData("Estos problemas impiden la conformidad.")]
    [InlineData("El sitio cumple las WCAG 2.2.")]
    [InlineData("El sitio satisface todos los requisitos.")]
    [InlineData("Hay un incumplimiento de la norma.")]
    [InlineData("El sitio ya es totalmente accesible.")]
    [InlineData("Il sito è conforme alle WCAG.")]
    [InlineData("Questi problemi impediscono la conformità.")]
    [InlineData("Il sito rispetta le WCAG 2.2.")]
    [InlineData("Il sito soddisfa tutti i requisiti.")]
    [InlineData("Si tratta di una mancata ottemperanza alla legge.")]
    [InlineData("Il sito è ora pienamente accessibile.")]
    [InlineData("Witryna jest zgodna z WCAG.")]
    [InlineData("Te problemy oznaczają niezgodność z normą.")]
    [InlineData("Witryna spełnia WCAG 2.2.")]
    [InlineData("Witryna nie spełnia jeszcze wszystkich wymagań.")]
    [InlineData("Witryna jest teraz w pełni dostępna.")]
    [InlineData("De site voldoet aan WCAG 2.2.")]
    [InlineData("De site voldoet nog niet aan alle eisen.")]
    [InlineData("Dit is in strijd met de naleving van de wet.")]
    [InlineData("De site is conform de norm.")]
    [InlineData("De site is nu volledig toegankelijk.")]
    [InlineData("O sítio é conforme com as WCAG.")]
    [InlineData("Estes problemas impedem a conformidade.")]
    [InlineData("O sítio cumpre as WCAG 2.2.")]
    [InlineData("O sítio satisfaz todos os requisitos.")]
    [InlineData("Há um incumprimento da norma.")]
    [InlineData("O sítio já é totalmente acessível.")]
    public void Claims_of_conformance_are_rejected(string sentence)
    {
        var result = SummaryCheck.Check(sentence, new HashSet<string> { "2.2" });
        Assert.NotEmpty(result.ConformanceClaims);
        Assert.False(result.Passed);
    }

    [Theory]
    [InlineData("Accessibility problems affect people who use a screen reader.")]
    [InlineData("Erişilebilirlik sorunları ekran okuyucu kullananları etkiliyor.")]
    [InlineData("Barrierefreiheitsprobleme betreffen Menschen mit Sehbehinderung.")]
    [InlineData("Les problèmes d'accessibilité concernent les utilisateurs de lecteurs d'écran.")]
    [InlineData("Los problemas de accesibilidad afectan a los usuarios de lectores de pantalla.")]
    [InlineData("I problemi di accessibilità colpiscono chi usa uno screen reader.")]
    [InlineData("Problemy z dostępnością dotyczą użytkowników czytników ekranu, zgodnie z wynikami skanowania.")]
    [InlineData("De toegankelijkheidsproblemen treffen gebruikers van schermlezers.")]
    [InlineData("Os problemas de acessibilidade afetam os utilizadores de leitores de ecrã.")]
    public void Plain_descriptions_pass(string sentence) =>
        Assert.True(SummaryCheck.Check(sentence, new HashSet<string>()).Passed);

    [Fact]
    public void A_rejected_answer_is_sent_back_with_the_reason()
    {
        var facts = SummaryFacts.From(Data(), null, new ImportantPages([]), "de");
        var prompt = SummaryPrompt.Build(facts, "de");
        Assert.Contains("German", prompt.System);
        Assert.Contains("Wichtigste Probleme", prompt.System);
        Assert.Contains("\"pagesChecked\": 2", prompt.Messages[0].Content);

        var retry = SummaryPrompt.Retry(prompt, "57 Fehler, WCAG-konform", SummaryCheck.Check("57 Fehler, WCAG-konform", facts), "de");
        Assert.Equal(["user", "assistant", "user"], retry.Messages.Select(m => m.Role));
        Assert.Contains("57", retry.Messages[2].Content);
        Assert.Contains("\"konform\"", retry.Messages[2].Content);
    }

    [Fact]
    public void The_report_starts_with_the_summary_marked_as_written_by_ai()
    {
        var data = Data() with
        {
            Language = "en",
            AiSummary = new ReportSummary(
                "Most important issues\nContrast <b>fails</b> on 2 pages.\n\n**Who is affected most:**\nPeople with low vision.",
                "small-model",
                new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)),
        };
        var html = ReportHtml.Render(data).Html;

        var section = html.IndexOf("<h2 id=\"ai-summary\">Summary written by AI</h2>", StringComparison.Ordinal);
        Assert.True(section > 0);
        Assert.True(section < html.IndexOf("<h2 id=\"summary\">", StringComparison.Ordinal));
        Assert.Contains("AI-generated: written by the model small-model on 5 December 2026", html);
        Assert.Contains("<h3>Most important issues</h3>", html);
        Assert.Contains("<h3>Who is affected most</h3>", html);
        Assert.Contains("<p>Contrast &lt;b&gt;fails&lt;/b&gt; on 2 pages.</p>", html);
        Assert.Contains("href=\"#ai-summary\"", html);

        Assert.DoesNotContain("ai-summary\"", ReportHtml.Render(Data() with { Language = "en" }).Html);
    }

    [Fact]
    public void Every_report_language_has_the_summary_texts()
    {
        foreach (var language in ReportText.Languages)
        {
            Assert.Contains("aiSummaryLabel", ReportText.For(language).Keys);
            Assert.Equal(4, SummaryPrompt.Headings(language).Count);
            Assert.All(UserGroups.All, group => Assert.NotEqual(group, SummaryPrompt.GroupName(group, language)));
        }
    }

    private static ReportData Data() => new()
    {
        Language = "en",
        ProjectName = "Example project",
        StartUrl = "https://example.com/",
        Mode = ScanMode.Site,
        Status = ScanStatus.Completed,
        WcagVersion = "2.2",
        WcagLevel = "AA",
        Viewports = ["desktop"],
        ScanStartedAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
        CreatedAt = new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero),
        Score = ScanScore.From(2, [new ScoredIssue("critical", 1), new ScoredIssue("serious", 2)]),
        Pages =
        [
            new ReportPage("https://example.com/", ScanPageStatus.Completed, null, 200, "Home", 2),
            new ReportPage(SecretPage, ScanPageStatus.Completed, null, 200, "Secret account", 1),
        ],
        Issues =
        [
            new ReportIssue(1, "image-alt", Severity.Critical, "Images must have alternative text", null, null, ["1.1.1"],
                ["https://example.com/"], 1, ["desktop"],
                [new ReportElement("https://example.com/", "#secret-logo", "<img src=secret.png>", ["desktop"])]),
            new ReportIssue(2, "color-contrast", Severity.Serious, "Elements must meet minimum color contrast ratio thresholds", null, null, ["1.4.3"],
                ["https://example.com/", SecretPage], 4, ["desktop"], []),
        ],
        BestPractices = [],
        ManualCriteria = [.. WcagCatalog.For("2.2", "AA").Where(c => c.Automation == WcagAutomation.Manual)],
        Changes = new ReportChanges(true, new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero), 2, 1, 0, 1, 1),
    };
}
