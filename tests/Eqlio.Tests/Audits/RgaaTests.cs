using System.Text.RegularExpressions;
using Deque.AxeCore.Commons;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.France;
using Eqlio.Core.Audits.Turkey;
using Eqlio.Core.Reports;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Audits;

/// <summary>The RGAA as data, its mapping to WCAG and the rule engine's tags, its rates and the French audit report.</summary>
public partial class RgaaTests
{
    [Fact]
    public void The_referential_has_its_published_topics_criteria_and_tests()
    {
        Assert.Equal("4.1.2", Rgaa.Version);
        Assert.Equal("2023-04-18", Rgaa.Published);
        Assert.Equal("2.1", Rgaa.WcagVersion);
        Assert.Equal(13, Rgaa.Topics.Count);
        Assert.Equal(Enumerable.Range(1, 13), Rgaa.Topics.Select(t => t.Number));
        Assert.Equal(106, Rgaa.Criteria.Count);
        Assert.Equal(258, Rgaa.Criteria.Sum(c => c.Tests.Count));
        Assert.Equal(Rgaa.Criteria.Count, Rgaa.Criteria.Select(c => c.Number).Distinct().Count());

        foreach (var topic in Rgaa.Topics)
        {
            Assert.All(topic.Criteria, c => Assert.Equal(topic.Number, c.Topic));
            Assert.All(topic.Criteria, c => Assert.All(c.Tests, t => Assert.StartsWith(c.Number + ".", t.Number, StringComparison.Ordinal)));
        }

        // The glossary links of the published text are taken out; the wording is otherwise the referential's.
        Assert.DoesNotContain(Rgaa.Criteria, c => c.Title.Contains("](#", StringComparison.Ordinal));
        Assert.StartsWith("Chaque image porteuse d’information a-t-elle une alternative textuelle", Rgaa.Find("RGAA-1.1")!.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_criterion_maps_to_WCAG_success_criteria_of_its_version_at_level_A_or_AA()
    {
        foreach (var criterion in Rgaa.Criteria)
        {
            Assert.True(criterion.Wcag.Count > 0, $"RGAA {criterion.Number} maps to no WCAG success criterion.");
            foreach (var number in criterion.Wcag)
            {
                var wcag = WcagCatalog.Find(number);
                Assert.True(wcag is not null, $"RGAA {criterion.Number} maps to {number}, which is not a WCAG success criterion.");
                Assert.True(wcag.AppliesTo(Rgaa.WcagVersion, Rgaa.WcagLevel), $"RGAA {criterion.Number} maps to {number}, outside WCAG 2.1 AA.");
            }
        }

        // A few mappings checked by hand against the published referential.
        Assert.Equal(["1.4.3"], Rgaa.Find("RGAA-3.2")!.Wcag);
        Assert.Equal(["2.4.2"], Rgaa.Find("RGAA-8.5")!.Wcag);
        Assert.Equal(["1.3.1", "2.4.1", "2.4.6", "4.1.2"], Rgaa.Find("RGAA-9.1")!.Wcag);
        Assert.Equal(["2.5.4"], Rgaa.Find("RGAA-13.12")!.Wcag);
    }

    [Fact]
    public void The_WCAG_criteria_of_level_A_and_AA_are_covered_by_the_referential()
    {
        var covered = Rgaa.Criteria.SelectMany(c => c.Wcag).ToHashSet(StringComparer.Ordinal);
        var missing = WcagCatalog.For(Rgaa.WcagVersion, Rgaa.WcagLevel).Select(c => c.Number).Where(n => !covered.Contains(n)).ToList();

        // Only captions for live media (1.2.4) are not mapped: the referential's media criteria test prerecorded media.
        Assert.Equal(["1.2.4"], missing);
    }

    [Fact]
    public void Audit_items_are_the_criteria_in_order_with_their_key_and_number()
    {
        var audit = Audit();
        var items = AuditCriteria.For(audit);

        Assert.Equal(106, items.Count);
        Assert.Equal("RGAA-1.1", items[0].Number);
        Assert.Equal("RGAA-13.12", items[^1].Number);
        Assert.Equal(string.Empty, items[0].Level);
        Assert.Null(items[0].UnderstandingUrl);
        Assert.Equal("1.1", AuditCriteria.Step(audit, "RGAA-1.1"));
        Assert.Equal("RGAA-1.1", AuditCriteria.Wcag(audit, "RGAA-1.1"));
        Assert.Equal(["1.1.1"], AuditCriteria.RgaaWcag(audit, "RGAA-1.1"));
        Assert.Null(AuditCriteria.Clause(audit, "RGAA-1.1"));
        Assert.Equal("4.1.2", AuditCriteria.StandardVersion(audit));
        Assert.NotNull(AuditCriteria.Find(audit, "RGAA-10.14"));
        Assert.Null(AuditCriteria.Find(audit, "1.1.1"));
        Assert.Null(AuditCriteria.Find(audit, "RGAA-14.1"));
    }

    /// <summary>
    /// Rules whose RGAA tag names a test of a criterion that shares no WCAG success criterion with the rule's WCAG
    /// tags. The engine ties them to the RGAA test by what it checks (an image map area's text, a server-side image
    /// map, the name of a meter or progress bar); they are kept and listed so a change in the engine shows here.
    /// </summary>
    private static readonly Dictionary<string, string> KnownMismatches = new(StringComparer.Ordinal)
    {
        ["area-alt"] = "RGAA-1.1.2",
        ["server-side-image-map"] = "RGAA-1.1.4",
        ["aria-meter-name"] = "RGAA-11.1.1",
        ["aria-progressbar-name"] = "RGAA-11.1.1",
    };

    [Fact]
    public void The_rule_engines_RGAA_tags_name_tests_of_the_referential_that_share_its_WCAG_criteria()
    {
        var rules = EngineRules(new BundledAxeScriptProvider().GetScript());
        var tagged = rules.Where(r => r.Value.Any(t => t.StartsWith(Rgaa.EngineTagPrefix, StringComparison.Ordinal))).ToList();
        Assert.True(tagged.Count >= 30, $"Only {tagged.Count} rules carry RGAA tags.");

        var mismatches = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (rule, tags) in tagged)
        {
            var wcag = tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number).ToHashSet(StringComparer.Ordinal);
            foreach (var tag in tags.Where(t => t.StartsWith(Rgaa.EngineTagPrefix, StringComparison.Ordinal)))
            {
                var criterion = Rgaa.ForTest(tag[Rgaa.EngineTagPrefix.Length..]);
                Assert.True(criterion is not null, $"Rule {rule} names {tag}, which is not a test of RGAA {Rgaa.Version}.");
                if (wcag.Count > 0 && !criterion.Wcag.Any(wcag.Contains))
                {
                    mismatches[rule] = tag;
                }
            }

            Assert.NotEmpty(Rgaa.FromEngineTags(tags));
        }

        Assert.Equal(KnownMismatches.OrderBy(p => p.Key), mismatches.OrderBy(p => p.Key));
    }

    [Fact]
    public void Rules_are_tied_to_criteria_through_the_tests_they_name()
    {
        Assert.Equal(["RGAA-1.1"], Rgaa.FromEngineTags(["wcag2a", "wcag111", "RGAAv4", "RGAA-1.1.1"]).Select(c => c.Key));
        Assert.Equal(["RGAA-3.2"], Rgaa.FromEngineTags(["RGAA-3.2.1", "RGAA-3.2.4"]).Select(c => c.Key));
        Assert.Empty(Rgaa.FromEngineTags(["RGAAv4", "RGAA-99.1.1", "EN-9.1.1.1"]));
        Assert.Equal(["RGAA-1.1.1", "RGAA-1.1.2"], Rgaa.EngineTags(Rgaa.Find("RGAA-1.1")!).Take(2));
    }

    /// <summary>
    /// The example filled into the referential's audit grid (grille d'audit RGAA 4.1.2, the ODS of its audit kit) and
    /// recalculated in LibreOffice: criterion <c>i</c> (0 to 105, in the referential's order) gets on page 1 NC when
    /// i mod 5 = 0, C when i mod 5 is 1 or 2 and NA otherwise; on page 2 NC when i mod 7 = 0, otherwise NA when i mod 3
    /// = 0 and C otherwise; on page 3 NC when i mod 11 = 0, otherwise C when i is even and NA otherwise; pages 4 to 20 are
    /// NA throughout. The grid gave: pages 0.65625, 0.789473684210526 and 0.827586206896552, NA for the rest; "Pourcentage
    /// de critères respectés" 59.4059405940594 %; "Taux moyen de conformité du service en ligne" 75.8 %.
    /// </summary>
    [Fact]
    public void Rates_match_the_referentials_audit_grid_on_its_example()
    {
        var keys = Rgaa.Criteria.Select(c => c.Key).ToList();
        static RgaaStatus Grid(int page, int i) => page switch
        {
            1 => i % 5 == 0 ? RgaaStatus.NonConforming : i % 5 is 1 or 2 ? RgaaStatus.Conforming : RgaaStatus.NotApplicable,
            2 => i % 7 == 0 ? RgaaStatus.NonConforming : i % 3 == 0 ? RgaaStatus.NotApplicable : RgaaStatus.Conforming,
            3 => i % 11 == 0 ? RgaaStatus.NonConforming : i % 2 == 0 ? RgaaStatus.Conforming : RgaaStatus.NotApplicable,
            _ => RgaaStatus.NotApplicable,
        };
        var pages = Enumerable.Range(1, 20)
            .Select(page => ($"https://example.fr/p{page}", (IReadOnlyDictionary<string, RgaaStatus>)keys
                .Select((key, i) => (key, i)).ToDictionary(p => p.key, p => Grid(page, p.i))))
            .ToList();

        var rates = RgaaRateCalculator.Compute(keys, pages);

        Assert.True(rates.Complete);
        Assert.Equal(60, rates.Conforming);
        Assert.Equal(41, rates.NonConforming);
        Assert.Equal(5, rates.NotApplicable);
        Assert.Equal(0.65625m, rates.Pages[0].Rate);
        Assert.Equal(0.789473684210526, (double)rates.Pages[1].Rate!.Value, 12);
        Assert.Equal(0.827586206896552, (double)rates.Pages[2].Rate!.Value, 12);
        Assert.All(rates.Pages.Skip(3), p => Assert.Null(p.Rate));
        Assert.Equal(59.4059405940594, (double)rates.Percentage!.Value, 12);
        Assert.Equal(75.8m, rates.Average);
        Assert.Equal("59,41 %", RgaaReportHtml.Percent(rates.Percentage.Value));
    }

    [Fact]
    public void Rates_wait_for_every_result_and_a_criterion_failed_on_one_page_fails()
    {
        string[] keys = ["RGAA-1.1", "RGAA-1.2", "RGAA-1.3"];
        var own = new Dictionary<string, AuditOutcome> { ["RGAA-1.3"] = AuditOutcome.NotApplicable };
        var first = new Dictionary<string, AuditOutcome> { ["RGAA-1.1"] = AuditOutcome.Pass, ["RGAA-1.2"] = AuditOutcome.Pass };
        var second = new Dictionary<string, AuditOutcome> { ["RGAA-1.1"] = AuditOutcome.Fail };

        var open = RgaaRateCalculator.ForAudit(keys, own, [("a", first), ("b", second)]);
        Assert.False(open.Complete);
        Assert.Equal(1, open.OpenCells);
        Assert.Null(open.Percentage);
        Assert.Null(open.Average);
        Assert.Equal(RgaaStatus.NonConforming, open.Statuses["RGAA-1.1"]);
        Assert.Equal(RgaaStatus.Conforming, open.Statuses["RGAA-1.2"]);
        // The result given for the whole criterion counts on every page without its own.
        Assert.Equal(RgaaStatus.NotApplicable, open.Statuses["RGAA-1.3"]);

        second["RGAA-1.2"] = AuditOutcome.NotApplicable;
        var done = RgaaRateCalculator.ForAudit(keys, own, [("a", first), ("b", second)]);
        Assert.True(done.Complete);
        Assert.Equal(50m, done.Percentage);
        // Page a: 2 of 2; page b: 0 of 1.
        Assert.Equal(50m, done.Average);

        // Without sample pages, the results of the whole criteria are one page.
        var whole = RgaaRateCalculator.ForAudit(keys, new Dictionary<string, AuditOutcome>
        {
            ["RGAA-1.1"] = AuditOutcome.Pass, ["RGAA-1.2"] = AuditOutcome.Fail, ["RGAA-1.3"] = AuditOutcome.Pass,
        }, []);
        Assert.Equal(200m / 3, whole.Percentage);
        Assert.Equal(66.7m, whole.Average);
    }

    [Fact]
    public void The_report_is_in_French_in_the_referentials_order_with_its_rates_and_attribution()
    {
        var audit = Audit();
        var pages = new List<AuditTablePage>
        {
            new("https://example.fr/", "Accueil", Eqlio.Core.Audits.SamplePageType.Home),
            new("https://example.fr/contact", "Contact", Eqlio.Core.Audits.SamplePageType.Contact),
        };
        var rows = AuditCriteria.For(audit).Select(c =>
        {
            var failed = c.Number == "RGAA-3.2";
            AuditOutcome[] outcomes = failed ? [AuditOutcome.Pass, AuditOutcome.Fail] : [AuditOutcome.Pass, AuditOutcome.NotApplicable];
            return new AuditTableRow(
                c.Number, c.Name("fr"), c.Level, c.Version, c.Automation, null, AutomatedStatus.NotCovered, 0, 0,
                failed ? AuditOutcome.Fail : AuditOutcome.Pass, AuditOutcome.NotChecked, failed ? "Texte gris sur blanc" : null,
                2, failed ? 1 : 0, failed ? CriterionStatus.Failed : CriterionStatus.Passed, [], null,
                AuditCriteria.Step(audit, c.Number), null, null, AuditCriteria.RgaaWcag(audit, c.Number), outcomes);
        }).ToList();
        var rates = RgaaRateCalculator.ForAudit(
            [.. rows.Select(r => r.Number)],
            new Dictionary<string, AuditOutcome>(),
            [.. pages.Select((p, i) => (p.Url, (IReadOnlyDictionary<string, AuditOutcome>)rows.ToDictionary(r => r.Number, r => r.PageOutcomes![i])))]);
        var table = new AuditTable(
            audit.Id, audit.ProjectId, "Exemple", "https://example.fr/", audit.Name, audit.Date, "Agence", AuditStatus.Completed,
            "2.1", "AA", DateTimeOffset.UnixEpoch, null, null, pages, AuditStatusRules.Summarize([.. rows.Select(r => r.Status)]),
            rows, AuditStandard.Rgaa, "4.1.2", Rgaa: rates);

        // Whatever language is asked for, the report of an RGAA audit is French.
        var html = AuditReportHtml.Render(table, "de", DateTimeOffset.UnixEpoch, null).Html;

        Assert.Contains("<html lang=\"fr\">", html, StringComparison.Ordinal);
        Assert.Contains("Rapport d&#39;audit d&#39;accessibilité RGAA – Exemple", html.Replace("'", "&#39;", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Contains("Pourcentage de critères RGAA respectés : 99,06 %", html, StringComparison.Ordinal);
        // The home page meets every criterion; the contact page fails the only one that applies to it.
        Assert.Contains("Taux moyen de conformité du service en ligne : 50\u202f%", html, StringComparison.Ordinal);
        Assert.Contains("Critère 3.2 : ", html, StringComparison.Ordinal);
        Assert.Contains("https://example.fr/contact", html, StringComparison.Ordinal);
        Assert.Contains("Texte gris sur blanc", html, StringComparison.Ordinal);
        Assert.Contains("Licence Ouverte 2.0", html, StringComparison.Ordinal);
        Assert.Contains(Rgaa.SourceUrl, html, StringComparison.Ordinal);
        Assert.Contains("ni une certification ni un label", html, StringComparison.Ordinal);
        Assert.True(html.IndexOf(">1. Images<", StringComparison.Ordinal) < html.IndexOf(">13. Consultation<", StringComparison.Ordinal));
        Assert.DoesNotContain("Passed", html, StringComparison.Ordinal);
    }

    /// <summary>Each rule of the engine's script with its tags: the nearest rule id before each list of tags.</summary>
    private static Dictionary<string, List<string>> EngineRules(string script)
    {
        var rules = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (Match tags in TagList().Matches(script))
        {
            var start = script.LastIndexOf("{id:\"", tags.Index, StringComparison.Ordinal);
            if (start < 0)
            {
                continue;
            }

            var id = RuleId().Match(script, start).Groups[1].Value;
            if (!rules.TryGetValue(id, out var list))
            {
                rules[id] = list = [];
            }

            list.AddRange(Quoted().Matches(tags.Groups[1].Value).Select(m => m.Groups[1].Value));
        }

        return rules;
    }

    [GeneratedRegex("tags:\\[([^\\]]*)\\]")]
    private static partial Regex TagList();

    [GeneratedRegex("\\G\\{id:\"([^\"]+)\"")]
    private static partial Regex RuleId();

    [GeneratedRegex("\"([^\"]*)\"")]
    private static partial Regex Quoted();

    private static Audit Audit() => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Name = "Audit RGAA",
        Date = new DateOnly(2026, 12, 9),
        WcagVersion = "2.1",
        WcagLevel = "AA",
        Standard = AuditStandard.Rgaa,
        ChecklistVersion = "4.1.2",
    };
}
