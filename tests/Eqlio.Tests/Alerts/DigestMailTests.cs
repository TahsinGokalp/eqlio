using Eqlio.Core.Alerts;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;

namespace Eqlio.Tests.Alerts;

/// <summary>The weekly digest's content and its e-mail in every language.</summary>
public sealed class DigestMailTests
{
    private static readonly DateTimeOffset To = new(2026, 11, 30, 6, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("en", "Eqlio weekly digest: 3 new and 2 fixed issues", "Weekly digest", "Most important new issues", "Images must have alternative text", "Stop the weekly digest")]
    [InlineData("tr", "Eqlio haftalık özeti: 3 yeni ve 2 düzelen sorun", "Haftalık özet", "En önemli yeni sorunlar", "Görsellerin alternatif metni olmalı", "Haftalık özeti durdur")]
    [InlineData("de", "Wöchentliche Zusammenfassung von Eqlio: 3 neue und 2 behobene Probleme", "Wöchentliche Zusammenfassung", "Wichtigste neue Probleme", "Abbildungen müssen einen Alternativtext besitzen", "Wöchentliche Zusammenfassung abbestellen")]
    [InlineData("fr", "Résumé hebdomadaire d'Eqlio : 3 nouveaux problèmes et 2 corrigés", "Résumé hebdomadaire", "Nouveaux problèmes les plus importants", "Les images doivent avoir une alternative textuelle", "Arrêter le résumé hebdomadaire")]
    [InlineData("es", "Resumen semanal de Eqlio: 3 problemas nuevos y 2 corregidos", "Resumen semanal", "Problemas nuevos más importantes", "Las imágenes deben tener texto alternativo", "Dejar de recibir el resumen semanal")]
    [InlineData("it", "Riepilogo settimanale di Eqlio: 3 problemi nuovi e 2 risolti", "Riepilogo settimanale", "Nuovi problemi più importanti", "Le immagini devono avere un testo alternativo", "Disattiva il riepilogo settimanale")]
    [InlineData("pl", "Tygodniowe podsumowanie Eqlio: nowe problemy (3) i naprawione (2)", "Tygodniowe podsumowanie", "Najważniejsze nowe problemy", "Obrazy muszą mieć tekst alternatywny", "Wyłącz tygodniowe podsumowanie")]
    [InlineData("pt", "Resumo semanal do Eqlio: 3 problemas novos e 2 corrigidos", "Resumo semanal", "Problemas novos mais importantes", "As imagens devem ter texto alternativo", "Deixar de receber o resumo semanal")]
    [InlineData("nl", "Wekelijks overzicht van Eqlio: 3 nieuwe en 2 opgeloste problemen", "Wekelijks overzicht", "Belangrijkste nieuwe problemen", "Afbeeldingen moeten een tekstalternatief hebben", "Wekelijks overzicht stoppen")]
    public void The_digest_is_written_in_the_users_language_as_text_and_accessible_html(
        string language, string subject, string heading, string top, string rule, string unsubscribe)
    {
        var mail = AlertMail.WeeklyDigest("a@example.org", language, Content(), "https://eqlio.example.org/", "tok-en_1");

        Assert.Equal(subject, mail.Subject);
        Assert.Equal(language, mail.Language);
        foreach (var body in new[] { mail.Text, mail.Html })
        {
            Assert.Contains(heading, body);
            Assert.Contains(top, body);
            Assert.Contains(rule, body);
            Assert.Contains(unsubscribe, body);
            Assert.Contains("https://eqlio.example.org/unsubscribe#tok-en_1", body);
            Assert.Contains("60 → 72", body);
        }

        Assert.Contains($"<html lang=\"{language}\"", mail.Html);
        Assert.Contains("<caption", mail.Html);
        Assert.Contains("<th scope=\"col\"", mail.Html);
        Assert.Contains("<th scope=\"row\"", mail.Html);
        Assert.DoesNotContain("<img", mail.Html);
        Assert.DoesNotContain("<shop>", mail.Html);
        Assert.Contains("Shop &lt;shop&gt;", mail.Html);
        Assert.Equal("<https://eqlio.example.org/api/digest/unsubscribe?token=tok-en_1>", mail.Headers["List-Unsubscribe"]);
        Assert.Equal("List-Unsubscribe=One-Click", mail.Headers["List-Unsubscribe-Post"]);
    }

    [Fact]
    public void Without_a_public_address_the_digest_says_where_to_turn_it_off()
    {
        var mail = AlertMail.WeeklyDigest("a@example.org", "en", Content(), null, "token");
        Assert.Empty(mail.Headers);
        Assert.DoesNotContain("token", mail.Text);
        Assert.Contains("To stop it, turn the weekly digest off there.", mail.Text);
    }

    [Fact]
    public void A_week_without_changes_is_quiet_and_has_its_own_subject()
    {
        var quiet = WeeklyDigestContent.For(To.AddDays(-7), To, [Project("Docs", null, Score(80), [], 0, [])], [], 0);
        Assert.False(quiet.HasChanges);
        var unchangedScore = WeeklyDigestContent.For(To.AddDays(-7), To, [Project("Docs", Score(80), Score(80), [], 0, [])], [], 0);
        Assert.False(unchangedScore.HasChanges);

        var mail = AlertMail.WeeklyDigest("a@example.org", "en", unchangedScore, "https://eqlio.example.org", "t");
        Assert.Equal("Eqlio weekly digest: no changes", mail.Subject);
        Assert.Contains("Nothing changed in your projects this week", mail.Text);
        Assert.Contains("80 (unchanged)", mail.Text);

        Assert.True(WeeklyDigestContent.For(To.AddDays(-7), To, [Project("Docs", Score(80), Score(79), [], 0, [])], [], 0).HasChanges);
        Assert.True(WeeklyDigestContent.For(To.AddDays(-7), To, [Project("Docs", null, null, [], 1, [])], [], 0).HasChanges);
    }

    [Fact]
    public void The_most_important_new_issues_are_the_three_most_severe_of_all_projects()
    {
        var content = Content();
        Assert.Equal(
            [("Shop <shop>", 1L), ("Blog", 5L), ("Shop <shop>", 2L)],
            content.TopIssues.Select(item => (item.Project, item.Issue.Id)));
        Assert.Equal(3, content.NewIssues);
        Assert.Equal(2, content.FixedIssues);
    }

    [Theory]
    [InlineData("2026-12-07T05:59:00Z", "2026-11-30T06:00:00Z")]
    [InlineData("2026-12-07T06:00:00Z", "2026-12-07T06:00:00Z")]
    [InlineData("2026-12-10T12:00:00Z", "2026-12-07T06:00:00Z")]
    public void The_digest_is_due_at_the_last_scheduled_time_in_the_time_zone(string now, string due)
    {
        var schedule = new DigestSchedule { Day = "monday", Time = "09:00", TimeZone = "Europe/Istanbul" };
        Assert.Equal(DateTimeOffset.Parse(due, System.Globalization.CultureInfo.InvariantCulture), schedule.LastDueAt(DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.False(DigestSchedule.TryCreate("monday", "9:00", "Europe/Istanbul", out _, out var errors));
        Assert.Equal(["time"], errors.Keys);
    }

    private static WeeklyDigestContent Content() => WeeklyDigestContent.For(
        To.AddDays(-7),
        To,
        [
            Project(
                "Shop <shop>",
                Score(60),
                Score(72),
                [Issue(1, "image-alt", "critical", 4), Issue(2, "button-name", "serious", 9)],
                2,
                [new DigestFailedScan(Guid.NewGuid(), "https://shop.example/", To.AddDays(-1), null, "The site did not answer.")]),
            Project("Blog", Score(90), Score(90), [Issue(5, "image-alt", "critical", 2)], 0, []),
            Project("Docs", null, null, [], 0, []),
        ],
        [new DigestAssignedIssue(7, "Blog", "image-alt", null, "Images must have alternative text")],
        1);

    private static DigestProject Project(
        string name, ScanScore? before, ScanScore? after, IReadOnlyList<AlertIssue> issues, int fixedIssues, IReadOnlyList<DigestFailedScan> failed) =>
        new(Guid.NewGuid(), name, before, after, issues, fixedIssues, failed);

    private static AlertIssue Issue(long id, string rule, string impact, int pages) =>
        new(id, rule, impact, "Help for " + rule, ScanChangeKind.New, pages);

    private static ScanScore Score(int value) => ScanScore.From(10, []) with { Value = value };
}
