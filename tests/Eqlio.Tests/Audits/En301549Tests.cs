using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Europe;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Reports;
using Eqlio.Core.Rules;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Audits;

/// <summary>The EN 301 549 clauses Eqlio keeps, their WCAG counterparts and the audit report in clause order.</summary>
public class En301549Tests
{
    public static TheoryData<string, string> Versions => new() { { "3.2.1", "2.1" }, { "4.1.1", "2.2" } };

    [Theory]
    [MemberData(nameof(Versions))]
    public void Every_WCAG_A_and_AA_criterion_has_exactly_one_clause_of_chapter_9(string version, string wcag)
    {
        var en = En301549.Find(version)!;
        Assert.Equal(wcag, en.WcagVersion);
        Assert.Equal("AA", en.WcagLevel);

        foreach (var criterion in WcagCatalog.For(wcag, "AA"))
        {
            var clause = Assert.Single(en.Clauses, c => c.Wcag == criterion.Number);
            Assert.Equal("9." + criterion.Number, clause.Number);
        }

        // Nothing else maps to WCAG: no Level AAA criterion and no criterion of a later WCAG version.
        var expected = WcagCatalog.For(wcag, "AA").Select(c => c.Number).ToHashSet();
        Assert.All(en.Clauses.Where(c => c.Wcag is not null), c => Assert.Contains(c.Wcag!, expected));
    }

    [Fact]
    public void Version_4_1_1_adds_the_WCAG_22_criteria_and_leaves_parsing_void()
    {
        var v3 = En301549.Find("3.2.1")!;
        var v4 = En301549.Find("4.1.1")!;
        Assert.NotNull(v3.Clause("9.4.1.1"));
        Assert.Null(v4.Clause("9.4.1.1"));
        foreach (var clause in new[] { "9.2.4.11", "9.2.5.7", "9.2.5.8", "9.3.2.6", "9.3.3.7", "9.3.3.8" })
        {
            Assert.Null(v3.Clause(clause));
            Assert.NotNull(v4.Clause(clause));
        }

        Assert.Equal(50, v3.Clauses.Count(c => c.Wcag is not null));
        Assert.Equal(55, v4.Clauses.Count(c => c.Wcag is not null));
        Assert.NotNull(v4.Clause("9.7"));
        Assert.Null(v3.Clause("9.7"));
        Assert.Equal("2021/1339", v3.OfficialJournal);
        Assert.Null(v4.OfficialJournal);
        Assert.Equal(En301549.DefaultVersion, En301549.Default.Version);
    }

    [Theory]
    [MemberData(nameof(Versions))]
    public void An_audit_lists_the_clauses_in_the_standards_order_with_the_manual_clauses_in_three_languages(string version, string wcag)
    {
        var en = En301549.Find(version)!;
        var items = En301549.Items(en);
        Assert.Equal(en.Clauses.Count, items.Count);

        var numbers = items.Select(i => AuditCriteria.Clause(Audit(version), i.Number)).ToList();
        Assert.Equal(numbers.Order(Comparer<string?>.Create((a, b) => En301549.CompareClauses(a!, b!))), numbers);
        Assert.True(numbers.IndexOf("9.1.4.3") < numbers.IndexOf("9.1.4.10"));
        Assert.True(numbers.IndexOf("9.6") < numbers.IndexOf("10"));
        Assert.True(numbers.IndexOf("10") < numbers.IndexOf(version == "3.2.1" ? "12.1.1" : "12.1"));

        foreach (var manual in en.Clauses.Where(c => c.Wcag is null))
        {
            var item = items.Single(i => i.Number == manual.Number);
            Assert.Equal(string.Empty, item.Level);
            Assert.Equal(WcagAutomation.Manual, item.Automation);
            Assert.Null(item.UnderstandingUrl);
            Assert.All(Eqlio.Core.Localization.InterfaceLanguages.All, language => Assert.False(string.IsNullOrWhiteSpace(item.Name(language))));
            // A clause checked by hand never shares a number with a WCAG criterion.
            Assert.Null(WcagCatalog.Find(manual.Number));
        }

        Assert.Equal(wcag, Audit(version).WcagVersion);
        Assert.Equal("1.4.3", AuditCriteria.Find(Audit(version), "1.4.3")?.Number);
        Assert.Null(AuditCriteria.Find(Audit(version), "1.4.6"));
        Assert.Equal("9.6", AuditCriteria.Find(Audit(version), "9.6")?.Number);
    }

    [Fact]
    public void Clauses_and_criteria_map_both_ways_across_versions()
    {
        Assert.Equal("9.1.4.3", En301549.ClauseFor("1.4.3"));
        Assert.Equal("9.4.1.1", En301549.ClauseFor("4.1.1"));
        Assert.Equal("9.2.5.8", En301549.ClauseFor("2.5.8"));
        Assert.Null(En301549.ClauseFor("1.4.6"));
        Assert.Equal("1.4.10", En301549.CriterionFor("9.1.4.10"));
        Assert.Null(En301549.CriterionFor("12.1.1"));
        Assert.Contains("12.1.1", En301549.ManualClauses);
        Assert.Contains("12.3", En301549.ManualClauses);
        Assert.Equal("Accessible information about services", En301549.ManualClauseName("12.2", "en"));
        Assert.Null(En301549.ManualClauseName("9.1.1.1", "en"));
    }

    [Fact]
    public void The_engines_EN_tags_are_checked_against_the_mapping()
    {
        EngineRule Rule(string id, string[] criteria, params string[] tags) =>
            new() { EngineVersion = "9.9.9", RuleId = id, Impact = "serious", Help = id, Tags = tags, Criteria = criteria };

        Assert.Empty(En301549.CheckEngineTags(
        [
            Rule("color-contrast", ["1.4.3"], "wcag2aa", "wcag143", "EN-301-549", "EN-9.1.4.3"),
            Rule("target-size", ["2.5.8"], "wcag22aa", "wcag258", "EN-301-549", "EN-301-549v4", "EN-9.2.5.8"),
            // A void clause standing for a Level AAA criterion of the rule.
            Rule("scrollable-region-focusable", ["2.1.1", "2.1.3"], "wcag2a", "wcag211", "wcag213", "EN-301-549", "EN-9.2.1.1", "EN-9.2.1.3"),
            Rule("region", [], "best-practice"),
        ]));

        var problems = En301549.CheckEngineTags(
        [
            Rule("wrong-clause", ["1.4.3"], "wcag143", "EN-301-549", "EN-9.1.4.4"),
            Rule("unknown-clause", ["1.4.3"], "wcag143", "EN-301-549", "EN-9.9.9.9"),
            Rule("outside", ["1.4.3"], "wcag143", "EN-301-549", "EN-11.1.4.3"),
            Rule("unmarked-v4", ["2.5.8"], "wcag258", "EN-301-549", "EN-9.2.5.8"),
            Rule("marked-v4", ["1.4.3"], "wcag143", "EN-301-549", "EN-301-549v4", "EN-9.1.4.3"),
        ]);
        Assert.Contains(problems, p => p.StartsWith("Rule unmarked-v4", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("Rule marked-v4", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("Rule wrong-clause", StringComparison.Ordinal) && p.Contains("1.4.4"));
        Assert.Contains(problems, p => p.StartsWith("Rule unknown-clause", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("Rule outside", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("en", "Clause", "9.1.4.3: WCAG 1.4.3 Contrast (Minimum) (level AA)", "12.1.1 Accessibility and compatibility features", "Commission Implementing Decision (EU) 2021/1339")]
    [InlineData("tr", "Madde", "9.1.4.3: WCAG 1.4.3 Kontrast (En Az) (AA düzeyi)", "12.1.1 Erişilebilirlik ve uyumluluk özellikleri", "Komisyon Uygulama Kararı (AB) 2021/1339")]
    [InlineData("de", "Abschnitt", "9.1.4.3: WCAG 1.4.3 Kontrast (Minimum) (Stufe AA)", "12.1.1 Barrierefreiheits- und Kompatibilitätsfunktionen", "Durchführungsbeschluss (EU) 2021/1339")]
    [InlineData("fr", "Clause", "9.1.4.3\u00a0: WCAG 1.4.3 Contraste (minimum) (niveau AA)", "12.1.1 Fonctions d'accessibilité et de compatibilité", "décision d'exécution (UE) 2021/1339")]
    public void The_audit_report_follows_the_clauses_in_each_language(string language, string column, string clauseRow, string manualRow, string citation)
    {
        var audit = Audit("3.2.1");
        var rows = En301549.Items(En301549.Find("3.2.1")!)
            .Select(c => new AuditTableRow(
                c.Number, c.Name(language), c.Level, c.Version, c.Automation, c.UnderstandingUrl, AutomatedStatus.NotCovered, 0, 0,
                AuditOutcome.NotChecked, AuditOutcome.NotChecked, null, 0, 0, CriterionStatus.NotEvaluated, [],
                AuditCriteria.Clause(audit, c.Number)))
            .ToList();
        var table = new AuditTable(
            audit.Id, audit.ProjectId, "Example", "https://example.com/", audit.Name, audit.Date, null, AuditStatus.InProgress,
            audit.WcagVersion, audit.WcagLevel, null, null, null, [], AuditStatusRules.Summarize([.. rows.Select(r => r.Status)]),
            rows, AuditStandard.En301549, "3.2.1");

        var html = AuditReportHtml.Render(table, language, DateTimeOffset.UnixEpoch, null).Html;

        Assert.Contains("EN 301 549 V3.2.1", html, StringComparison.Ordinal);
        Assert.Contains($"<th scope=\"col\">{column}</th>", html, StringComparison.Ordinal);
        Assert.Contains(clauseRow, html, StringComparison.Ordinal);
        Assert.Contains(manualRow, html, StringComparison.Ordinal);
        Assert.Contains(citation, html, StringComparison.Ordinal);
        Assert.Contains("en_301549v030201p.pdf", html, StringComparison.Ordinal);
        // Rows follow the clause order: 9.1.4.3 before 9.1.4.10, chapter 9 before chapter 12.
        // French puts a no-break space before the colon.
        var colon = language == "fr" ? "\u00a0:" : ":";
        Assert.True(html.IndexOf($">9.1.4.3{colon}", StringComparison.Ordinal) < html.IndexOf($">9.1.4.10{colon}", StringComparison.Ordinal));
        Assert.True(html.IndexOf($">9.4.1.3{colon}", StringComparison.Ordinal) < html.IndexOf(">12.1.1 ", StringComparison.Ordinal));
    }

    private static Audit Audit(string version) => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Name = "EN audit",
        Date = new DateOnly(2026, 12, 5),
        WcagVersion = En301549.Find(version)!.WcagVersion,
        WcagLevel = "AA",
        Standard = AuditStandard.En301549,
        ChecklistVersion = version,
    };
}
