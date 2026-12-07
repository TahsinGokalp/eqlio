using Eqlio.Core.Alerts;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;

namespace Eqlio.Tests.Alerts;

/// <summary>Alert e-mails in English, Turkish and German.</summary>
public sealed class AlertMailTests
{
    [Fact]
    public void Every_language_has_the_same_texts()
    {
        var english = AlertText.English.Keys.Order().ToList();
        Assert.Equal(english, AlertText.Turkish.Keys.Order());
        foreach (var text in Eqlio.Core.Localization.InterfaceLanguages.All.Select(AlertText.For))
        {
            Assert.Equal(text.Language, text.Report.Language);
            Assert.Equal(english, text.Keys.Order());
        }

        foreach (var text in Eqlio.Core.Localization.InterfaceLanguages.All.Select(AlertText.For))
        {
            Assert.All(text.Keys, key => Assert.False(string.IsNullOrWhiteSpace(text[key]), $"{text.Language}: {key}"));
        }
    }

    [Theory]
    [InlineData("en", "Example <shop>: new critical issues (2)", "New issues (2)", "Images must have alternative text", "Critical", "Open the scan in Eqlio")]
    [InlineData("tr", "Example <shop>: yeni kritik sorunlar (2)", "Yeni sorunlar (2)", "Görsellerin alternatif metni olmalı", "Kritik", "Taramayı Eqlio'da aç")]
    [InlineData("de", "Example <shop>: neue kritische Probleme (2)", "Neue Probleme (2)", "Abbildungen müssen einen Alternativtext besitzen", "Kritisch", "Prüfung in Eqlio öffnen")]
    [InlineData("fr", "Example <shop>\u00a0: nouveaux problèmes critiques (2)", "Nouveaux problèmes (2)", "Les images doivent avoir une alternative textuelle", "Critique", "Ouvrir l'analyse dans Eqlio")]
    [InlineData("es", "Example <shop>: nuevos problemas críticos (2)", "Nuevos problemas (2)", "Las imágenes deben tener texto alternativo", "Crítico", "Abrir el análisis en Eqlio")]
    [InlineData("it", "Example <shop>: nuovi problemi critici (2)", "Nuovi problemi (2)", "Le immagini devono avere un testo alternativo", "Critico", "Apri la scansione in Eqlio")]
    [InlineData("pl", "Example <shop>: nowe problemy krytyczne (2)", "Nowe problemy (2)", "Obrazy muszą mieć tekst alternatywny", "Krytyczny", "Otwórz skanowanie w Eqlio")]
    [InlineData("pt", "Example <shop>: novos problemas críticos (2)", "Problemas novos (2)", "As imagens devem ter texto alternativo", "Crítico", "Abrir a análise no Eqlio")]
    [InlineData("nl", "Example <shop>: nieuwe kritieke problemen (2)", "Nieuwe problemen (2)", "Afbeeldingen moeten een tekstalternatief hebben", "Kritiek", "Open de scan in Eqlio")]
    public void An_alert_is_written_in_the_projects_language_as_text_and_accessible_html(
        string language, string subject, string heading, string rule, string severity, string link)
    {
        var facts = Facts(language);
        var reasons = AlertReasons.For(facts, new ProjectAlerts { Recipients = ["a@example.org"], NewIssues = "critical", ScoreDrop = 5 });
        Assert.Equal(2, reasons.NewIssues.Count);
        Assert.Equal(10, reasons.ScoreDrop);

        var mail = AlertMail.ForScan(facts, reasons, ["a@example.org"], "https://eqlio.example.org/");
        Assert.Equal(subject, mail.Subject);
        Assert.Equal(language, mail.Language);

        foreach (var body in new[] { mail.Text, mail.Html })
        {
            Assert.Contains(rule, body);
            Assert.Contains(severity, body);
            Assert.Contains($"https://eqlio.example.org/scans/{facts.Scan.Id}", body);
            Assert.Contains(link, body);
            Assert.DoesNotContain("button-name", body); // serious: below the rule
        }

        Assert.Contains(heading, mail.Text);
        Assert.Contains($"<html lang=\"{language}\"", mail.Html);
        Assert.Contains("<title>Example &lt;shop&gt;", mail.Html);
        Assert.DoesNotContain("<shop>", mail.Html);
        Assert.Contains("<caption", mail.Html);
        Assert.Contains("<th scope=\"col\"", mail.Html);
        Assert.Contains("<th scope=\"row\"", mail.Html);
        Assert.Contains("<h1", mail.Html);
        Assert.Contains("<h2", mail.Html);
        Assert.DoesNotContain("<img", mail.Html);
        Assert.Contains("90", mail.Text); // the score before
        Assert.Contains("80", mail.Text); // and after
    }

    [Fact]
    public void Rules_decide_what_is_sent()
    {
        var facts = Facts("en");
        Assert.Equal(3, AlertReasons.For(facts, new ProjectAlerts { NewIssues = "serious" }).NewIssues.Count);
        Assert.False(AlertReasons.For(facts, new ProjectAlerts { NewIssues = null, ScoreDrop = 11 }).Any);
        Assert.False(AlertReasons.For(facts, new ProjectAlerts { NewIssues = null, ScanFailed = true }).Any);

        var failed = facts with { Scan = new Scan { Url = "https://example.com/", Status = ScanStatus.Failed, Problem = ScanProblem.Of(ScanProblemCode.NoPageScanned) } };
        var reasons = AlertReasons.For(failed, new ProjectAlerts { ScanFailed = true });
        Assert.True(reasons.Failed);
        Assert.Empty(reasons.NewIssues);
        var mail = AlertMail.ForScan(failed, reasons, ["a@example.org"], null);
        Assert.Equal("Example <shop>: the scan failed", mail.Subject);
        Assert.Contains("Open the scan in Eqlio to see the details.", mail.Text);
        Assert.DoesNotContain("href", mail.Html);

        // A score of another formula version is not compared.
        var otherVersion = facts with { PreviousScore = new ScanScore(90, 0, new SeverityCounts(0, 0, 0, 0)) };
        Assert.Null(AlertReasons.For(otherVersion, new ProjectAlerts { NewIssues = null, ScoreDrop = 1 }).ScoreDrop);
    }

    [Theory]
    [InlineData("en", "Eqlio: test message")]
    [InlineData("tr", "Eqlio: deneme iletisi")]
    [InlineData("de", "Eqlio: Testnachricht")]
    [InlineData("fr", "Eqlio\u00a0: message de test")]
    [InlineData("es", "Eqlio: mensaje de prueba")]
    [InlineData("it", "Eqlio: messaggio di prova")]
    [InlineData("pl", "Eqlio: wiadomość testowa")]
    [InlineData("nl", "Eqlio: testbericht")]
    [InlineData("pt", "Eqlio: mensagem de teste")]
    [InlineData("ja", "Eqlio: test message")]
    public void The_test_message_is_in_the_chosen_language(string language, string subject)
    {
        var mail = AlertMail.Test("me@example.org", language);
        Assert.Equal(subject, mail.Subject);
        Assert.Equal(["me@example.org"], mail.To);
    }

    private static ScanFacts Facts(string language)
    {
        var project = new Project { Id = Guid.NewGuid(), Name = "Example <shop>", BaseUrl = "https://example.com/", DefaultLanguage = language };
        var scan = new Scan
        {
            Id = Guid.NewGuid(),
            ProjectId = project.Id,
            Url = "https://example.com/",
            Status = ScanStatus.Completed,
            CreatedAt = new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero),
            ComparedScanId = Guid.NewGuid(),
            ComparedAt = DateTimeOffset.UtcNow,
        };
        var counts = new SeverityCounts(0, 0, 0, 0);
        return new ScanFacts(
            scan,
            project,
            12,
            new ScanScore(80, AccessibilityScore.Version, counts),
            scan.ComparedScanId,
            new ScanScore(90, AccessibilityScore.Version, counts),
            [
                new AlertIssue(1, "image-alt", "critical", "Images must have alternative text", ScanChangeKind.New, 3),
                new AlertIssue(2, "label", "critical", "Form elements must have labels", ScanChangeKind.Reopened, 1),
                new AlertIssue(3, "button-name", "serious", "Buttons must have discernible text", ScanChangeKind.New, 1),
            ],
            []);
    }
}
