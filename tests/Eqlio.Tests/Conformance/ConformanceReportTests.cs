using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Eqlio.Core.Audits;
using Eqlio.Core.Conformance;
using Eqlio.Core.Reports;
using Eqlio.Core.Wcag;
using Json.Schema;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Eqlio.Tests.Conformance;

/// <summary>
/// Accessibility conformance reports without a database: the chapters of each edition against the OpenACR catalog,
/// the levels the audit suggests, and every output: the OpenACR file against the OpenACR schema, the HTML page and
/// the editable document.
/// </summary>
public sealed class ConformanceReportTests
{
    private static readonly string OpenAcrDirectory = Path.Combine(AppContext.BaseDirectory, "Conformance", "OpenAcr");

    [Fact]
    public void The_section_508_and_en_301_549_chapters_are_those_of_the_openacr_catalog()
    {
        var catalog = new[] { "508.yaml", "en-301-549.yaml" }
            .SelectMany(file => Yaml(Path.Combine(OpenAcrDirectory, file))["chapters"]!.AsArray())
            .ToDictionary(c => c!["id"]!.GetValue<string>(), c => c!["criteria"]?.AsArray() ?? []);

        Assert.Equal(
            ConformanceCatalog.Section508Chapters.Concat(ConformanceCatalog.En301549Chapters).Order(),
            catalog.Keys.Order());
        foreach (var (chapter, criteria) in catalog)
        {
            var expected = criteria.Select(c => (
                c!["id"]!.GetValue<string>(),
                c["handle"]!.GetValue<string>().Replace("11.5.2.4 ", string.Empty, StringComparison.Ordinal))).ToList();
            Assert.Equal(expected, ConformanceCatalog.Data[chapter].Select(r => (r.Number, r.Title)).ToList());
        }
    }

    [Theory]
    [InlineData(ConformanceEdition.Wcag, "AA", 2)]
    [InlineData(ConformanceEdition.Wcag, "A", 2)]
    [InlineData(ConformanceEdition.Wcag, "AAA", 3)]
    [InlineData(ConformanceEdition.Section508, "AA", 6)]
    [InlineData(ConformanceEdition.Eu, "AA", 12)]
    [InlineData(ConformanceEdition.International, "AA", 16)]
    public void Every_edition_has_its_tables_with_titles_in_every_language(ConformanceEdition edition, string level, int count)
    {
        foreach (var language in ConformanceCatalog.Languages)
        {
            var chapters = ConformanceCatalog.Chapters(edition, "2.2", level, language);
            Assert.Equal(count, chapters.Count);
            var text = ConformanceText.For(language);
            Assert.All(chapters, c => Assert.False(string.IsNullOrWhiteSpace(text.Chapter(c.Id))));
            Assert.Equal(5, text.Levels.Count);
        }

        var english = ConformanceCatalog.Chapters(edition, "2.2", level, "en");
        Assert.Equal(WcagCatalog.For("2.2", "A").Count(), english[0].Criteria.Count);
        Assert.Equal(WcagCatalog.For("2.2", "AA").Count(c => c.Level == "AA"), english[1].Criteria.Count);
        Assert.All(english.SelectMany(c => c.Criteria), c => Assert.Null(c.NameLanguage));

        // In Turkish and German the WCAG names are translated; titles without a translation stay English, marked as such.
        var turkish = ConformanceCatalog.Chapters(edition, "2.2", level, "tr");
        Assert.Equal("Metin Dışı İçerik", turkish[0].Criteria[0].Name);
        Assert.All(turkish.Where(c => c.Standard == ConformanceStandard.Section508).SelectMany(c => c.Criteria), c => Assert.Equal("en", c.NameLanguage));
    }

    [Fact]
    public void The_audit_suggests_a_level_and_a_person_chooses_it()
    {
        Assert.Equal(ConformanceLevel.Supports, ConformanceRules.Suggest(Row("1.1.1", CriterionStatus.Passed), 4));
        Assert.Equal(ConformanceLevel.NotApplicable, ConformanceRules.Suggest(Row("1.1.1", CriterionStatus.NotApplicable), 4));
        Assert.Equal(ConformanceLevel.NotEvaluated, ConformanceRules.Suggest(Row("1.1.1", CriterionStatus.NotEvaluated), 4));
        // Failing on fewer than half of the sample pages is a partial support; on half or more, or as a whole, it is not.
        Assert.Equal(ConformanceLevel.PartiallySupports, ConformanceRules.Suggest(Row("1.1.1", CriterionStatus.Failed, pagesFailed: 1), 4));
        Assert.Equal(ConformanceLevel.DoesNotSupport, ConformanceRules.Suggest(Row("1.1.1", CriterionStatus.Failed, pagesFailed: 2), 4));
        Assert.Equal(ConformanceLevel.DoesNotSupport, ConformanceRules.Suggest(Row("1.1.1", CriterionStatus.Failed, own: AuditOutcome.Fail), 4));

        var view = View(ConformanceEdition.Wcag, new ConformanceContent());
        var first = view.Chapters[0].Rows.Single(r => r.Number == "1.1.1");
        Assert.Equal(ConformanceLevel.PartiallySupports, first.Suggested);
        Assert.Null(first.Level);
        Assert.Contains("levels", view.Missing);
        Assert.Equal(view.Chapters.Sum(c => c.Rows.Count), view.Undecided);
    }

    [Fact]
    public void A_chapter_left_out_as_not_applicable_needs_no_levels_but_wcag_tables_cannot_be_left_out()
    {
        var chapters = ConformanceCatalog.Chapters(ConformanceEdition.Section508, "2.2", "AA", "en");
        var content = Decided(chapters, ConformanceLevel.Supports, skip: "hardware") with
        {
            Chapters = [new ConformanceChapterEntry("hardware", true, "The product is a website.")],
        };
        Assert.True(ConformanceRules.TryValidate(content, chapters, out var clean, out var errors), string.Join(", ", errors.Keys));
        Assert.Empty(ConformanceRules.Missing(clean, chapters));

        var wrong = content with
        {
            Chapters = [new ConformanceChapterEntry("success_criteria_level_a", true, null), new ConformanceChapterEntry("nope", false, "x")],
            Entries = [.. content.Entries, new ConformanceEntry("hardware", "9.9.9", ConformanceLevel.Supports, null)],
            ContactEmail = "not an address",
            ContactUrl = "javascript:alert(1)",
        };
        Assert.False(ConformanceRules.TryValidate(wrong, chapters, out _, out errors));
        Assert.Contains("chapters[0].notApplicable", errors.Keys);
        Assert.Contains("chapters[1]", errors.Keys);
        Assert.Contains($"entries[{content.Entries.Count}]", errors.Keys);
        Assert.Contains("contactEmail", errors.Keys);
        Assert.Contains("contactUrl", errors.Keys);
    }

    [Theory]
    [InlineData(ConformanceEdition.Wcag, "en")]
    [InlineData(ConformanceEdition.Section508, "en")]
    [InlineData(ConformanceEdition.Eu, "de")]
    [InlineData(ConformanceEdition.International, "tr")]
    public void The_openacr_file_is_valid_against_the_openacr_schema(ConformanceEdition edition, string language)
    {
        var chapters = ConformanceCatalog.Chapters(edition, "2.2", "AA", language);
        var content = Decided(chapters, ConformanceLevel.PartiallySupports, skip: "hardware") with
        {
            Chapters = edition is ConformanceEdition.Section508 or ConformanceEdition.International
                ? [new ConformanceChapterEntry("hardware", true, "The product is a website.")]
                : [],
        };
        var view = View(edition, content, language);
        Assert.Empty(view.Missing);

        var yaml = OpenAcrWriter.Write(view);
        var document = Yaml(new StringReader(yaml));
        var result = Schema().Evaluate(JsonDocument.Parse(document.ToJsonString()).RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        Assert.True(result.IsValid, string.Join("\n", (result.Details ?? []).Where(d => d.Errors is not null).SelectMany(d => d.Errors!.Select(e => $"{d.InstanceLocation}: {e.Value}"))));

        // The check is not empty: without the author the schema asks for, the same file fails.
        var withoutAuthor = (JsonObject)document.DeepClone();
        withoutAuthor.Remove("author");
        Assert.False(Schema().Evaluate(JsonDocument.Parse(withoutAuthor.ToJsonString()).RootElement).IsValid);

        // What a person typed stays text: quotes, line breaks and YAML syntax do not change the structure.
        Assert.Equal("Example \"Portal\": a: b\n- c #d", document["product"]!["name"]!.GetValue<string>());
        Assert.Equal("access@example.com", document["author"]!["email"]!.GetValue<string>());
        Assert.Equal("2026-12-04", document["report_date"]!.GetValue<string>());
        var a = document["chapters"]!["success_criteria_level_a"]!["criteria"]!.AsArray();
        Assert.Equal(chapters[0].Criteria.Count, a.Count);
        Assert.Equal("1.1.1", a[0]!["num"]!.GetValue<string>());
        Assert.Equal("web", a[0]!["components"]![0]!["name"]!.GetValue<string>());
        Assert.Equal("partially-supports", a[0]!["components"]![0]!["adherence"]!["level"]!.GetValue<string>());
        Assert.Equal("Remark for 1.1.1 <b>", a[0]!["components"]![0]!["adherence"]!["notes"]!.GetValue<string>());
        Assert.Null(document["chapters"]!["success_criteria_level_aaa"]);
        if (edition is ConformanceEdition.Section508 or ConformanceEdition.International)
        {
            Assert.True(document["chapters"]!["hardware"]!["disabled"]!.GetValue<bool>());
            Assert.Equal("none", document["chapters"]!["software"]!["criteria"]![0]!["components"]![0]!["name"]!.GetValue<string>());
        }
        else
        {
            Assert.Null(document["chapters"]!["hardware"]);
        }

        Assert.Equal(edition is ConformanceEdition.Eu or ConformanceEdition.International, document["chapters"]!["en_301_549_generic_requirements"] is not null);
        Assert.DoesNotContain("VPAT", yaml, StringComparison.Ordinal);
    }

    [Fact]
    public void A_report_with_criteria_not_evaluated_says_it_is_not_complete_in_every_format()
    {
        var chapters = ConformanceCatalog.Chapters(ConformanceEdition.Wcag, "2.2", "AA", "en");
        var content = Decided(chapters, ConformanceLevel.Supports);
        content = content with
        {
            Entries = [.. content.Entries.Select((e, i) => i < 3 ? e with { Level = ConformanceLevel.NotEvaluated } : e)],
        };
        var view = View(ConformanceEdition.Wcag, content);
        Assert.Equal(3, view.NotEvaluated);
        Assert.Empty(view.Missing);
        const string notice = "This report is not complete: 3 criteria were not evaluated.";

        var html = ConformanceHtml.Render(view).Html;
        Assert.Contains($"<p class=\"notice\" id=\"incomplete\">{notice}</p>", html, StringComparison.Ordinal);
        Assert.Contains(notice, OpenAcrWriter.Write(view), StringComparison.Ordinal);
        Assert.Contains(notice, DocumentText(ConformanceDocx.Write(view, DateTimeOffset.UnixEpoch)), StringComparison.Ordinal);

        var complete = View(ConformanceEdition.Wcag, Decided(chapters, ConformanceLevel.Supports));
        Assert.DoesNotContain("not complete", ConformanceHtml.Render(complete).Html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "<h1>Example &lt;Corp&gt; Accessibility Conformance Report</h1>", "Remarks and explanations")]
    [InlineData("tr", "<h1>Example &lt;Corp&gt; Erişilebilirlik Uygunluk Raporu</h1>", "Revised Section 508 raporu")]
    [InlineData("de", "<h1>Konformitätsbericht zur Barrierefreiheit: Example &lt;Corp&gt;</h1>", "Bemerkungen und Erläuterungen")]
    public void The_html_page_and_the_document_carry_the_report(string language, string heading, string expected)
    {
        var chapters = ConformanceCatalog.Chapters(ConformanceEdition.International, "2.2", "AA", language);
        var view = View(ConformanceEdition.International, Decided(chapters, ConformanceLevel.Supports), language);
        var html = ConformanceHtml.Render(view).Html;
        Assert.Contains($"<html lang=\"{language}\">", html, StringComparison.Ordinal);
        Assert.Contains(heading, html, StringComparison.Ordinal);
        Assert.Contains(expected, html, StringComparison.Ordinal);
        Assert.Contains("Remark for 1.1.1 &lt;b&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("VPAT", html, StringComparison.Ordinal);
        if (language != "en")
        {
            // Section 508 titles have no translation; they are marked as English.
            Assert.Contains("302.1 <span lang=\"en\">Without Vision</span>", html, StringComparison.Ordinal);
        }

        var docx = ConformanceDocx.Write(view, DateTimeOffset.UnixEpoch);
        using var zip = new ZipArchive(new MemoryStream(docx));
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var body = XDocument.Load(zip.GetEntry("word/document.xml")!.Open());
        var styles = body.Descendants(w + "pStyle").Select(s => s.Attribute(w + "val")!.Value).ToList();
        Assert.Contains("Title", styles);
        Assert.Contains("Heading1", styles);
        Assert.Contains("Heading2", styles);
        // Every table repeats its header row on each page and has a caption.
        var tables = body.Descendants(w + "tbl").ToList();
        Assert.Equal(1 + view.Chapters.Count(c => c.Rows.Count > 0), tables.Count);
        Assert.All(tables, t =>
        {
            Assert.NotNull(t.Descendants(w + "tblHeader").FirstOrDefault());
            Assert.NotNull(t.Descendants(w + "tblCaption").FirstOrDefault());
        });
        var core = XDocument.Load(zip.GetEntry("docProps/core.xml")!.Open()).ToString();
        Assert.Contains("Example &lt;Corp&gt;", core, StringComparison.Ordinal);
        var stylesXml = new StreamReader(zip.GetEntry("word/styles.xml")!.Open()).ReadToEnd();
        Assert.Contains($"w:lang w:val=\"{language switch { "tr" => "tr-TR", "de" => "de-DE", _ => "en-GB" }}\"", stylesXml, StringComparison.Ordinal);
    }

    /// <summary>A view of a WCAG 2.2 AA audit with two sample pages: 1.1.1 failed on one page, 1.4.3 passed, the rest open.</summary>
    internal static ConformanceView View(ConformanceEdition edition, ConformanceContent content, string language = "en")
    {
        var rows = WcagCatalog.For("2.2", "AA")
            .Select(c => c.Number switch
            {
                "1.1.1" => Row(c.Number, CriterionStatus.Failed, pagesFailed: 1, level: c.Level),
                "1.4.3" => Row(c.Number, CriterionStatus.Passed, level: c.Level),
                _ => Row(c.Number, CriterionStatus.NotEvaluated, level: c.Level),
            })
            .ToList();
        var table = new AuditTable(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Example",
            "https://example.com/",
            "Spring audit",
            new DateOnly(2026, 12, 1),
            "Auditor",
            AuditStatus.Completed,
            "2.2",
            "AA",
            DateTimeOffset.UnixEpoch,
            null,
            null,
            [new AuditTablePage("https://example.com/", "Home", SamplePageType.Home), new AuditTablePage("https://example.com/b", "B", SamplePageType.Other), new AuditTablePage("https://example.com/c", "C", SamplePageType.Other), new AuditTablePage("https://example.com/d", "D", SamplePageType.Other)],
            AuditStatusRules.Summarize([.. rows.Select(r => r.Status)]),
            rows);
        var report = new ConformanceReport
        {
            Id = Guid.NewGuid(),
            AuditId = table.AuditId,
            Edition = edition,
            Language = language,
            Content = content,
            CreatedAt = DateTimeOffset.UnixEpoch,
            UpdatedAt = DateTimeOffset.UnixEpoch,
        };
        return ConformanceView.From(report, table);
    }

    /// <summary>Complete content with every criterion at <paramref name="level"/> but those of <paramref name="skip"/>.</summary>
    internal static ConformanceContent Decided(IReadOnlyList<ConformanceChapter> chapters, ConformanceLevel level, string? skip = null) => new()
    {
        ProductName = "Example \"Portal\": a: b\n- c #d",
        ProductVersion = "1.0",
        ProductDescription = "The public website.",
        ReportDate = new DateOnly(2026, 12, 4),
        VendorName = "Example <Corp>",
        ContactEmail = "access@example.com",
        EvaluationMethods = "Manual audit with screen readers.",
        LegalDisclaimer = "Provided as is.",
        Entries =
        [
            .. chapters.Where(c => c.Id != skip).SelectMany(c => c.Criteria.Select(r =>
                new ConformanceEntry(c.Id, r.Number, level, r.Number == "1.1.1" ? "Remark for 1.1.1 <b>" : null))),
        ],
    };

    private static AuditTableRow Row(string number, CriterionStatus status, int pagesFailed = 0, AuditOutcome own = AuditOutcome.NotChecked, string level = "A") => new(
        number, number, level, "2.0", WcagAutomation.Manual, null, AutomatedStatus.NoScan, 0, 0,
        status switch
        {
            CriterionStatus.Passed => AuditOutcome.Pass,
            CriterionStatus.Failed => AuditOutcome.Fail,
            CriterionStatus.NotApplicable => AuditOutcome.NotApplicable,
            _ => AuditOutcome.NotChecked,
        },
        own, null, 4, pagesFailed, status, []);

    /// <summary>The schema is registered under its id once per process, so it is read once.</summary>
    private static readonly Lazy<JsonSchema> LoadedSchema = new(() => JsonSchema.FromFile(Path.Combine(OpenAcrDirectory, "openacr-0.1.0.json")));

    private static JsonSchema Schema() => LoadedSchema.Value;

    private static string DocumentText(byte[] docx)
    {
        using var zip = new ZipArchive(new MemoryStream(docx));
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        return string.Concat(XDocument.Load(zip.GetEntry("word/document.xml")!.Open()).Descendants(w + "t").Select(t => t.Value));
    }

    private static JsonObject Yaml(string path) => Yaml(new StreamReader(path));

    /// <summary>
    /// Reads YAML into JSON as a YAML 1.2 reader would: quoted scalars are strings, plain <c>true</c> and <c>false</c>
    /// booleans, other plain scalars strings.
    /// </summary>
    private static JsonObject Yaml(TextReader reader)
    {
        var stream = new YamlStream();
        stream.Load(reader);
        return (JsonObject)Convert(stream.Documents[0].RootNode)!;

        static JsonNode? Convert(YamlNode node) => node switch
        {
            YamlMappingNode map => new JsonObject(map.Children.Select(p => KeyValuePair.Create(((YamlScalarNode)p.Key).Value!, Convert(p.Value)))),
            YamlSequenceNode list => new JsonArray([.. list.Children.Select(Convert)]),
            YamlScalarNode { Style: ScalarStyle.Plain, Value: "true" or "false" } scalar => JsonValue.Create(scalar.Value == "true"),
            YamlScalarNode scalar => JsonValue.Create(scalar.Value ?? string.Empty),
            _ => null,
        };
    }
}
