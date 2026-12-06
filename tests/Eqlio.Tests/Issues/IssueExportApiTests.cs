using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Eqlio.Api;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Rules;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Issues;

/// <summary>The issue list as CSV and JSON downloads.</summary>
[Collection(PostgresCollection.Name)]
public sealed class IssueExportApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string FormulaHtml = "=HYPERLINK(\"https://attacker.example/\",\"click\")";
    private const string TurkishHelp = "Görsellerin alternatif metni olmalı: ç ğ ı İ ö ş ü";

    private EqlioApp app = null!;
    private TestClient admin = null!;
    private Guid projectId;
    private Guid scanId;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
        var created = await admin.PostAsync("/api/projects", new { name = $"Örnek {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        projectId = (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { });
        scanId = (await queued.Content.ReadFromJsonAsync<IdOnly>())!.Id;
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    /// <summary>
    /// <paramref name="count"/> issues on three pages: every third one critical, the others serious; the first has a
    /// Turkish help text and note and an element whose markup starts like a formula.
    /// </summary>
    private async Task SeedAsync(int count)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();

        var rule = new EngineRule
        {
            EngineVersion = "test", RuleId = "image-alt", Impact = "critical", Help = "Help", Criteria = ["1.1.1"], EnabledByDefault = true,
        };
        db.Add(new RuleCatalog { EngineVersion = "test", CreatedAt = DateTimeOffset.UtcNow, Rules = [rule] });
        var pages = Enumerable.Range(1, 3)
            .Select(n => new ScanPage
            {
                ScanId = scanId, Url = $"https://example.com/sayfa-{n}", Sequence = n, Status = ScanPageStatus.Completed, Viewports = ["desktop"],
            })
            .ToList();
        db.ScanPages.AddRange(pages);
        await db.SaveChangesAsync();

        var now = DateTimeOffset.UtcNow;
        var issues = Enumerable.Range(0, count)
            .Select(n =>
            {
                var fingerprint = IssueFingerprint.Compute("image-alt", $"el-{n}", null);
                return new Issue
                {
                    ProjectId = projectId,
                    Fingerprint = fingerprint.Fingerprint,
                    Signature = fingerprint.Signature,
                    Kind = ScanIssueKind.Violation,
                    RuleId = "image-alt",
                    FirstSeenAt = now,
                    LastSeenAt = now,
                    LastScanId = scanId,
                    Note = n == 0 ? "Düzeltilecek; şirket içi not" : null,
                };
            })
            .ToList();
        db.Issues.AddRange(issues);
        await db.SaveChangesAsync();

        for (var n = 0; n < count; n++)
        {
            // Issue n is on the first (n % 3) + 1 pages.
            foreach (var page in pages.Take((n % 3) + 1))
            {
                db.ScanIssues.Add(new ScanIssue
                {
                    ScanId = scanId,
                    PageId = page.Id,
                    IssueId = issues[n].Id,
                    Kind = ScanIssueKind.Violation,
                    RuleId = "image-alt",
                    EngineRuleId = rule.Id,
                    Impact = n % 3 == 0 ? "critical" : "serious",
                    Help = n == 0 ? TurkishHelp : "Images must have alternative text",
                    HelpUrl = "https://example.org/rules/image-alt",
                    Viewports = ["desktop"],
                    Selector = $"#el-{n}",
                    Html = n == 0 ? FormulaHtml : $"<img id=\"el-{n}\" src=\"a.png\">",
                });
            }
        }

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Json_export_holds_the_filtered_list_in_its_order()
    {
        await SeedAsync(12);
        var filter = "kind=violation&impact=critical&sort=pages&dir=asc";
        var list = await ListAsync($"/api/scans/{scanId}/issue-groups?{filter}&pageSize=200");

        var response = await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups/export?format=json&{filter}&lang=tr");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.EndsWith(".json", response.Content.Headers.ContentDisposition.FileName!.Trim('"'), StringComparison.Ordinal);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
        var root = json.RootElement;
        Assert.Equal("eqlio-issues", root.GetProperty("format").GetString());
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.Equal("tr", root.GetProperty("language").GetString());
        Assert.Equal("scan", root.GetProperty("scope").GetProperty("type").GetString());
        Assert.Equal(scanId, root.GetProperty("scope").GetProperty("id").GetGuid());
        Assert.Equal("critical", root.GetProperty("filters").GetProperty("impact").GetString());
        Assert.False(root.GetProperty("filters").TryGetProperty("format", out _));

        var items = root.GetProperty("issues").EnumerateArray().ToList();
        Assert.Equal(list.Total, root.GetProperty("total").GetInt32());
        Assert.Equal(4, list.Total);
        Assert.Equal(list.Items.Select(i => i.Id), items.Select(i => i.GetProperty("id").GetInt64()));

        var first = items.Single(i => i.GetProperty("id").GetInt64() == list.Items.Single(g => g.Help == TurkishHelp).Id);
        Assert.Equal(TurkishHelp, first.GetProperty("help").GetString());
        Assert.Equal("violation", first.GetProperty("kind").GetString());
        Assert.Equal("open", first.GetProperty("status").GetString());
        Assert.Equal("Düzeltilecek; şirket içi not", first.GetProperty("note").GetString());
        Assert.Equal(1, first.GetProperty("pageCount").GetInt32());
        Assert.Equal(["https://example.com/sayfa-1"], first.GetProperty("pages").EnumerateArray().Select(p => p.GetString()));
        Assert.Equal("1.1.1", first.GetProperty("criteria")[0].GetProperty("number").GetString());
        Assert.Equal("Metin Dışı İçerik", first.GetProperty("criteria")[0].GetProperty("name").GetString());
        Assert.Equal(FormulaHtml, first.GetProperty("example").GetProperty("html").GetString());
        Assert.Matches("^[0-9a-f]{64}$", first.GetProperty("fingerprint").GetString());
    }

    [Theory]
    // Issues on two or three pages are shared; one page in three holds only issues on that page alone.
    [InlineData("shared=true&url=sayfa-1", 8)]
    [InlineData("shared=false", 4)]
    [InlineData("element=EL-1&shared=true", 3)]
    public async Task Exports_apply_the_shared_element_and_element_filters(string filter, int expected)
    {
        await SeedAsync(12);
        var list = await ListAsync($"/api/scans/{scanId}/issue-groups?{filter}&pageSize=200");
        Assert.Equal(expected, list.Total);

        var response = await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups/export?format=json&{filter}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
        var items = json.RootElement.GetProperty("issues").EnumerateArray().ToList();
        Assert.Equal(list.Items.Select(i => i.Id), items.Select(i => i.GetProperty("id").GetInt64()));

        var csv = await admin.Http.GetByteArrayAsync($"/api/scans/{scanId}/issue-groups/export?format=csv&{filter}&lang=en");
        var rows = ParseCsv(Encoding.UTF8.GetString(csv[3..]), ',');
        Assert.Equal(list.Items.Select(i => i.Id.ToString()), rows.Skip(1).Select(r => r[0]));
    }

    [Fact]
    public async Task Csv_export_is_utf8_with_a_byte_order_mark_and_one_row_per_issue()
    {
        await SeedAsync(9);
        var list = await ListAsync($"/api/projects/{projectId}/issues?kind=violation&pageSize=200");

        var response = await admin.Http.GetAsync($"/api/projects/{projectId}/issues/export?format=csv&kind=violation&lang=en");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("utf-8", response.Content.Headers.ContentType.CharSet);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());

        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
        var rows = ParseCsv(Encoding.UTF8.GetString(bytes[3..]), ',');

        Assert.Equal(IssueCsv.Header, rows[0]);
        Assert.Equal(list.Total + 1, rows.Count);
        Assert.Equal(list.Items.Select(i => i.Id.ToString()), rows.Skip(1).Select(r => r[0]));

        var column = (string name) => IssueCsv.Header.ToList().IndexOf(name);
        var turkish = rows.Single(r => r[column("help")] == TurkishHelp);
        Assert.Equal("Düzeltilecek; şirket içi not", turkish[column("note")]);
        Assert.Equal("1.1.1 Non-text Content (A)", turkish[column("criteria")]);

        var three = rows.First(r => r[column("page_count")] == "3");
        Assert.Equal("https://example.com/sayfa-1\nhttps://example.com/sayfa-2\nhttps://example.com/sayfa-3", three[column("pages")]);
    }

    [Fact]
    public async Task Csv_export_keeps_markup_that_starts_like_a_formula_as_text()
    {
        await SeedAsync(1);

        var bytes = await admin.Http.GetByteArrayAsync($"/api/scans/{scanId}/issue-groups/export?format=csv&lang=en");
        var rows = ParseCsv(Encoding.UTF8.GetString(bytes[3..]), ',');

        var html = rows[1][IssueCsv.Header.ToList().IndexOf("example_html")];
        Assert.Equal("'" + FormulaHtml, html);
        Assert.All(rows.SelectMany(r => r), cell => Assert.False(cell.Length > 0 && cell[0] is '=' or '+' or '-' or '@'));
    }

    [Theory]
    [InlineData("tr", "", ';')]
    [InlineData("de", "", ';')]
    [InlineData("fr", "", ';')]
    [InlineData("es", "", ';')]
    [InlineData("it", "", ';')]
    [InlineData("pl", "", ';')]
    [InlineData("pt", "", ';')]
    [InlineData("nl", "", ';')]
    [InlineData("en", "", ',')]
    [InlineData("tr", "comma", ',')]
    [InlineData("en", "semicolon", ';')]
    public async Task Csv_export_separates_fields_as_spreadsheets_in_that_language_expect(string lang, string delimiter, char expected)
    {
        await SeedAsync(1);

        var bytes = await admin.Http.GetByteArrayAsync(
            $"/api/scans/{scanId}/issue-groups/export?format=csv&lang={lang}&delimiter={delimiter}");
        var header = Encoding.UTF8.GetString(bytes[3..]).Split("\r\n")[0];

        Assert.Equal(string.Join(expected, IssueCsv.Header), header);
    }

    [Fact]
    public async Task Exports_longer_than_a_batch_hold_every_issue_in_order()
    {
        var count = (IssueEndpoints.ExportBatchSize * 2) + 37;
        await SeedAsync(count);
        var list = new List<long>();
        for (var page = 1; list.Count < count; page++)
        {
            list.AddRange((await ListAsync($"/api/projects/{projectId}/issues?sort=impact&pageSize=200&page={page}")).Items.Select(i => i.Id));
        }

        using var json = JsonDocument.Parse(
            await admin.Http.GetStreamAsync($"/api/projects/{projectId}/issues/export?format=json&sort=impact"));
        var bytes = await admin.Http.GetByteArrayAsync($"/api/projects/{projectId}/issues/export?format=csv&sort=impact");
        var rows = ParseCsv(Encoding.UTF8.GetString(bytes[3..]), ',');

        Assert.Equal(list, json.RootElement.GetProperty("issues").EnumerateArray().Select(i => i.GetProperty("id").GetInt64()));
        Assert.Equal(list.Select(id => id.ToString()), rows.Skip(1).Select(r => r[0]));
    }

    [Fact]
    public async Task Export_rejects_unknown_formats_and_filters_and_unknown_lists()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups/export")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups/export?format=xlsx")).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups/export?format=csv&delimiter=tab")).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups/export?format=csv&impact=huge")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await admin.Http.GetAsync($"/api/scans/{Guid.NewGuid()}/issue-groups/export?format=csv")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/issues/export?format=json")).StatusCode);

        var anonymous = app.NewClient().Http;
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/scans/{scanId}/issue-groups/export?format=csv")).StatusCode);
    }

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+1", "'+1")]
    [InlineData("-1", "'-1")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("\t=1", "'\t=1")]
    [InlineData("a=1", "a=1")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("a;b", "a;b")]
    [InlineData("line\nbreak", "\"line\nbreak\"")]
    [InlineData("=a,b", "\"'=a,b\"")]
    public void Csv_cells_escape_formulas_and_quote_separators(string value, string expected) =>
        Assert.Equal(expected, IssueCsv.Cell(value, ','));

    [Fact]
    public void Csv_cells_and_page_lists_fit_in_a_spreadsheet_cell()
    {
        var cell = IssueCsv.Cell(new string('x', 40_000), ',');
        Assert.Equal(IssueCsv.MaxCellLength, cell.Length);
        Assert.EndsWith(IssueCsv.Cut, cell, StringComparison.Ordinal);

        var pages = Enumerable.Range(0, 2_000).Select(n => $"https://example.com/a/long/address/{n:D5}").ToList();
        var text = IssueCsv.Pages(pages);
        Assert.True(text.Length <= IssueCsv.MaxCellLength);
        var listed = text.Split('\n');
        Assert.Equal($"(+{pages.Count - (listed.Length - 1)})", listed[^1]);
        Assert.Equal(pages[..(listed.Length - 1)], listed[..^1]);
    }

    /// <summary>Reads RFC 4180 CSV with CRLF row ends; line breaks inside quoted fields stay in the field.</summary>
    private static List<string[]> ParseCsv(string text, char delimiter)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    field.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == delimiter)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
            {
                row.Add(field.ToString());
                field.Clear();
                rows.Add([.. row]);
                row.Clear();
                i++;
            }
            else
            {
                field.Append(c);
            }
        }

        Assert.False(quoted);
        Assert.Equal(0, field.Length + row.Count);
        return rows;
    }

    private async Task<IssueList> ListAsync(string path)
    {
        var response = await admin.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<IssueList>())!;
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Group(long Id, string Help);

    private sealed record IssueList(List<Group> Items, int Total);
}
