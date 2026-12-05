using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Europe;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Reports;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Audits;

/// <summary>The test steps for an audit under BITV 2.0, their EN 301 549 clauses and the audit report in step order.</summary>
public class BitvStepsTests
{
    public static TheoryData<string> Versions => new() { "3.2.1", "4.1.1" };

    [Theory]
    [MemberData(nameof(Versions))]
    public void Every_test_step_is_tied_to_a_clause_of_EN_301_549_and_every_clause_has_a_step(string version)
    {
        var en = En301549.Find(version)!;
        var steps = BitvSteps.For(en);

        Assert.Equal(steps.Count, steps.Select(s => s.Number).Distinct().Count());
        Assert.Equal(steps.Count, steps.Select(s => s.Step).Distinct().Count());
        foreach (var step in steps.Where(s => !BitvSteps.IsLawCheck(s.Number)))
        {
            var clause = en.Clause(step.Clause!);
            Assert.True(clause is not null, $"Step {step.Step} names clause {step.Clause}, which V{version} does not list.");
            Assert.StartsWith(clause.Number, step.Step, StringComparison.Ordinal);
            Assert.Equal(clause.Wcag, step.Wcag);
            Assert.Null(step.Law);
        }

        foreach (var clause in en.Clauses)
        {
            Assert.Contains(steps, s => s.Clause == clause.Number);
        }

        // Only the two broadest clauses are split; a whole clause of chapter 9 is addressed by its WCAG criterion.
        Assert.Equal(["9.1.1.1a", "9.1.1.1b", "9.1.1.1c", "9.1.1.1d"], steps.Where(s => s.Clause == "9.1.1.1").Select(s => s.Step));
        Assert.Equal(8, steps.Count(s => s.Clause == "9.1.3.1"));
        Assert.All(steps.Where(s => s.Clause is { } c && c != "9.1.1.1" && c != "9.1.3.1"), s => Assert.Equal(s.Clause, s.Step));
        Assert.Equal("1.4.3", steps.Single(s => s.Step == "9.1.4.3").Number);
        Assert.Equal(en.Clauses.Count + 3 + 7 + 4, steps.Count);
    }

    [Theory]
    [MemberData(nameof(Versions))]
    public void The_checks_of_BITV_2_0_come_last_with_their_paragraph(string version)
    {
        var steps = BitvSteps.For(En301549.Find(version)!);
        var checks = steps.TakeLast(4).ToList();

        Assert.Equal(["BITV-4.1", "BITV-4.2", "BITV-7.1", "BITV-7.2"], checks.Select(s => s.Number));
        Assert.All(checks, s =>
        {
            Assert.Null(s.Clause);
            Assert.Null(s.Wcag);
            Assert.Contains("BITV 2.0", s.Law, StringComparison.Ordinal);
        });
        Assert.Equal("Erläuterungen in Deutscher Gebärdensprache auf der Startseite", BitvSteps.OwnName("BITV-4.1", "de"));
        Assert.Equal("Erläuterungen in Leichter Sprache auf der Startseite", BitvSteps.OwnName("BITV-4.2", "de"));
    }

    [Theory]
    [MemberData(nameof(Versions))]
    public void Every_step_has_a_name_in_each_language_and_parts_keep_their_criterion(string version)
    {
        var en = En301549.Find(version)!;
        var audit = Audit(version);
        foreach (var item in BitvSteps.Items(en))
        {
            foreach (var language in new[] { "en", "tr", "de", "fr" })
            {
                Assert.False(string.IsNullOrWhiteSpace(item.Name(language)), $"{item.Number} has no {language} name.");
            }

            Assert.Equal(item, AuditCriteria.Find(audit, item.Number));
        }

        var part = AuditCriteria.Find(audit, "9.1.1.1c")!;
        Assert.Equal("A", part.Level);
        Assert.Equal("Schmuckgrafiken sind für Hilfsmittel ausgeblendet", part.Name("de"));
        Assert.Equal(WcagCatalog.Find("1.1.1")!.UnderstandingUrl, part.UnderstandingUrl);
        Assert.Equal("1.1.1", AuditCriteria.Wcag(audit, "9.1.1.1c"));
        Assert.Equal("9.1.1.1", AuditCriteria.Clause(audit, "9.1.1.1c"));
        Assert.Equal("9.1.1.1c", AuditCriteria.Step(audit, "9.1.1.1c"));
        Assert.Equal("9.1.4.3", AuditCriteria.Step(audit, "1.4.3"));
        Assert.Equal("BITV-7.2", AuditCriteria.Wcag(audit, "BITV-7.2"));
        Assert.Null(AuditCriteria.Clause(audit, "BITV-7.2"));
        Assert.Null(AuditCriteria.Find(audit, "1.1.1"));
    }

    [Theory]
    [InlineData("de", "Prüfschritt", "9.1.1.1a Grafische Bedienelemente haben eine Textalternative (EN 9.1.1.1, WCAG 1.1.1, Stufe A)", "12.1.1 Barrierefreiheits- und Kompatibilitätsfunktionen", "BITV-4.2 Erläuterungen in Leichter Sprache auf der Startseite (§ 4 BITV 2.0, Anlage 2 Teil 2)")]
    [InlineData("en", "Test step", "9.1.1.1a Image controls have a text alternative (EN 9.1.1.1, WCAG 1.1.1, level A)", "12.1.1 Accessibility and compatibility features", "BITV-4.2 Explanations in Easy Language on the home page (§ 4 BITV 2.0, Anlage 2 Teil 2)")]
    [InlineData("tr", "Test adımı", "9.1.1.1a Görsel denetimlerin metin alternatifi var (EN 9.1.1.1, WCAG 1.1.1, A düzeyi)", "12.1.1 Erişilebilirlik ve uyumluluk özellikleri", "BITV-4.2 Ana sayfada Kolay Dil ile açıklamalar (§ 4 BITV 2.0, Anlage 2 Teil 2)")]
    [InlineData("fr", "Étape de test", "9.1.1.1a Les commandes graphiques ont une alternative textuelle (EN 9.1.1.1, WCAG 1.1.1, niveau A)", "12.1.1 Fonctions d'accessibilité et de compatibilité", "BITV-4.2 Explications en langage facile (Leichte Sprache) sur la page d'accueil (§ 4 BITV 2.0, Anlage 2 Teil 2)")]
    public void The_audit_report_follows_the_test_steps(string language, string column, string partRow, string manualRow, string lawRow)
    {
        var audit = Audit("3.2.1");
        var rows = AuditCriteria.For(audit)
            .Select(c => new AuditTableRow(
                c.Number, c.Name(language), c.Level, c.Version, c.Automation, c.UnderstandingUrl, AutomatedStatus.NotCovered, 0, 0,
                AuditOutcome.NotChecked, AuditOutcome.NotChecked, null, 0, 0, CriterionStatus.NotEvaluated, [],
                AuditCriteria.Clause(audit, c.Number), AuditCriteria.Step(audit, c.Number)))
            .ToList();
        var table = new AuditTable(
            audit.Id, audit.ProjectId, "Example", "https://example.com/", audit.Name, audit.Date, null, AuditStatus.InProgress,
            audit.WcagVersion, audit.WcagLevel, null, null, null, [], AuditStatusRules.Summarize([.. rows.Select(r => r.Status)]),
            rows, AuditStandard.Bitv, "3.2.1");

        var html = AuditReportHtml.Render(table, language, DateTimeOffset.UnixEpoch, null).Html;
        var text = ReportText.For(language);

        Assert.Contains($"<html lang=\"{language}\">", html, StringComparison.Ordinal);
        Assert.Contains($"<th scope=\"col\">{Encode(column)}</th>", html, StringComparison.Ordinal);
        Assert.Contains(Encode(partRow), html, StringComparison.Ordinal);
        Assert.Contains(Encode(manualRow), html, StringComparison.Ordinal);
        Assert.Contains(Encode(lawRow), html, StringComparison.Ordinal);
        Assert.Contains(Encode(text["audit.bitv.noSeal"]), html, StringComparison.Ordinal);
        Assert.Contains(Encode(text["audit.bitv.notice", "3.2.1", "2.1", "AA"]), html, StringComparison.Ordinal);
        Assert.Contains("https://www.gesetze-im-internet.de/bitv_2_0/", html, StringComparison.Ordinal);

        // Rows follow the steps: the parts of 9.1.1.1 in order, chapter 9 before chapter 12, the checks of BITV 2.0 last.
        int At(string step) => html.IndexOf($">{step} ", StringComparison.Ordinal);
        Assert.True(At("9.1.1.1a") < At("9.1.1.1d") && At("9.1.1.1d") < At("9.1.2.1"));
        Assert.True(At("9.1.3.1h") < At("9.1.3.2"));
        Assert.True(At("9.4.1.3") < At("12.1.1") && At("12.2.4") < At("BITV-4.1") && At("BITV-4.1") < At("BITV-7.2"));

        // Nothing reads as another test procedure's name or mark.
        Assert.DoesNotContain("BITV-Test", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("BIK", html, StringComparison.Ordinal);
    }

    private static string Encode(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal).Replace("\"", "&quot;", StringComparison.Ordinal);

    private static Audit Audit(string version) => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Name = "BITV audit",
        Date = new DateOnly(2026, 12, 5),
        WcagVersion = En301549.Find(version)!.WcagVersion,
        WcagLevel = "AA",
        Standard = AuditStandard.Bitv,
        ChecklistVersion = version,
    };
}
