using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Audits;

/// <summary>
/// An audit's results by criterion through the API: the automated and manual result side by side, the status that
/// follows, the summary, the CSV and JSON downloads and asking for audit reports.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class AuditTableApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Each_criterion_shows_the_automated_and_manual_result_and_a_clean_scan_is_not_a_pass()
    {
        var (project, audit) = await AuditAsync();
        await ScanWithFailureAsync(project, "wcag111");
        await SampleAsync(project, audit, "https://example.com/", "https://example.com/contact");

        var table = await TableAsync(project, audit);
        Assert.Equal(55, table.Criteria.Count);
        Assert.Equal(new Summary(55, 0, 0, 0, 55, null), table.Summary);
        Assert.NotNull(table.ScanId);

        var images = table.Criteria.Single(c => c.Number == "1.1.1");
        Assert.Equal("violations", images.Automated);
        Assert.Equal(1, images.Violations);
        Assert.Equal("notChecked", images.Manual);
        Assert.Equal("notEvaluated", images.Status);
        Assert.Equal("notCovered", table.Criteria.Single(c => c.Number == "1.2.1").Automated);

        // The scan found nothing for contrast; with no result from a person it is not evaluated, never passed.
        var contrast = table.Criteria.Single(c => c.Number == "1.4.3");
        Assert.Equal("clean", contrast.Automated);
        Assert.Equal("notEvaluated", contrast.Status);
        // One page passed, the other is open: still not evaluated.
        await SetAsync(project, audit, "1.4.3", "https://example.com/", "pass", null);
        contrast = (await TableAsync(project, audit)).Criteria.Single(c => c.Number == "1.4.3");
        Assert.Equal("notEvaluated", contrast.Status);
        Assert.Equal(1, contrast.PagesChecked);

        await SetAsync(project, audit, "1.1.1", "https://example.com/", "fail", "Logo without text");
        await SetAsync(project, audit, "1.4.3", null, "pass", "Checked with a contrast tool");
        await SetAsync(project, audit, "1.2.1", null, "notApplicable", null);
        var evidence = await FormAsync(project, audit, "1.1.1", new() { ["kind"] = "url", ["value"] = "https://example.com/recording", ["note"] = "Recording" });
        Assert.Equal(HttpStatusCode.Created, evidence.StatusCode);

        table = await TableAsync(project, audit, "tr");
        images = table.Criteria.Single(c => c.Number == "1.1.1");
        Assert.Equal("Metin Dışı İçerik", images.Name);
        Assert.Equal("fail", images.Manual);
        Assert.Equal("failed", images.Status);
        Assert.Equal("https://example.com/recording", Assert.Single(images.Evidence).Value);
        contrast = table.Criteria.Single(c => c.Number == "1.4.3");
        Assert.Equal("pass", contrast.Manual);
        Assert.Equal("passed", contrast.Status);
        Assert.Equal("Checked with a contrast tool", contrast.Note);
        Assert.Equal(new Summary(55, 1, 1, 1, 52, null), table.Summary);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{Guid.NewGuid()}/audits/{audit}/table")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync($"/api/projects/{project}/audits/{audit}/table")).StatusCode);
    }

    [Fact]
    public async Task The_share_of_criteria_met_is_given_once_every_criterion_is_evaluated()
    {
        var (project, audit) = await AuditAsync();
        var numbers = (await TableAsync(project, audit)).Criteria.Select(c => c.Number).ToList();
        foreach (var number in numbers.Skip(1))
        {
            await SetAsync(project, audit, number, null, "pass", null);
        }

        Assert.Null((await TableAsync(project, audit)).Summary.MetPercent);
        await SetAsync(project, audit, numbers[0], null, "fail", null);
        var summary = (await TableAsync(project, audit)).Summary;
        Assert.Equal(new Summary(55, 54, 1, 0, 0, 98), summary);
        Assert.All((await TableAsync(project, audit)).Criteria, c => Assert.Equal("noScan", c.Automated));
    }

    [Fact]
    public async Task The_table_downloads_as_csv_and_json()
    {
        var (project, audit) = await AuditAsync();
        await ScanWithFailureAsync(project, "wcag111");
        await SetAsync(project, audit, "1.1.1", null, "fail", "=cmd|' /C calc'!A0");
        await FormAsync(project, audit, "2.1.1", new() { ["kind"] = "selector", ["value"] = "#menu > button", ["note"] = "Menü; açılmıyor" });

        var csv = await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit}/table/export?format=csv&lang=de");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.Equal("text/csv", csv.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", csv.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.StartsWith("eqlio-audit-", csv.Content.Headers.ContentDisposition?.FileNameStar ?? csv.Content.Headers.ContentDisposition?.FileName);
        var bytes = await csv.Content.ReadAsByteArrayAsync();
        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        var lines = Encoding.UTF8.GetString(bytes[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("criterion;name;level;version;automation;automated;violations;needs_review;manual;own_result;pages_checked;pages_failed;sample_pages;status;note;evidence_count;evidence;en301549_clause;bitv_step;rgaa_criterion;rgaa_wcag", lines[0]);
        Assert.Equal(56, lines.Length);
        Assert.StartsWith("1.1.1;Nicht-Text-Inhalt;A;2.0;partial;violations;1;0;fail;fail;0;0;0;failed;'=cmd|' /C calc'!A0;0;", lines[1]);
        Assert.Contains("2.1.1;", lines.Single(l => l.StartsWith("2.1.1;", StringComparison.Ordinal)));
        Assert.Contains("\"selector: #menu > button – Menü; açılmıyor\"", lines.Single(l => l.StartsWith("2.1.1;", StringComparison.Ordinal)));
        Assert.Contains(";notEvaluated;", lines.Single(l => l.StartsWith("1.4.3;", StringComparison.Ordinal)));

        var json = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audits/{audit}/table/export?format=json");
        Assert.Equal("eqlio-audit-results", json.GetProperty("format").GetString());
        Assert.Equal(1, json.GetProperty("version").GetInt32());
        var first = json.GetProperty("audit").GetProperty("criteria")[0];
        Assert.Equal("1.1.1", first.GetProperty("number").GetString());
        Assert.Equal("violations", first.GetProperty("automated").GetString());
        Assert.Equal("failed", first.GetProperty("status").GetString());
        Assert.Equal(1, json.GetProperty("audit").GetProperty("summary").GetProperty("failed").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.GetAsync($"/api/projects/{project}/audits/{audit}/table/export?format=xml")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/projects/{project}/audits/{Guid.NewGuid()}/table/export?format=csv")).StatusCode);
    }

    [Fact]
    public async Task An_audit_report_is_queued_in_a_language_and_removed_with_the_audit()
    {
        var (project, audit) = await AuditAsync();
        var queued = await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { });
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        var report = await queued.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("en", report.GetProperty("language").GetString());
        Assert.Equal("pending", report.GetProperty("status").GetString());
        var id = report.GetProperty("id").GetGuid();

        var again = await (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { lang = "en" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, again.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { lang = "tr" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/projects/{project}/audits/{audit}/reports", new { lang = "ja" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/projects/{project}/audits/{Guid.NewGuid()}/reports", new { })).StatusCode);

        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{project}/audits/{audit}/reports");
        Assert.Equal("en", list.GetProperty("defaultLanguage").GetString());
        Assert.Equal(["tr", "en"], list.GetProperty("items").EnumerateArray().Select(r => r.GetProperty("language").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/audit-reports/{id}/pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync($"/api/audit-reports/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/audit-reports/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/audit-reports/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/projects/{project}/audits/{audit}")).StatusCode);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        Assert.False(db.AuditReports.Any());
    }

    private async Task<Table> TableAsync(Guid project, Guid audit, string lang = "en") =>
        (await admin.Http.GetFromJsonAsync<Table>($"/api/projects/{project}/audits/{audit}/table?lang={lang}"))!;

    private async Task<(Guid Project, Guid Audit)> AuditAsync(Guid? existing = null)
    {
        var project = existing ?? (await (await admin.PostAsync("/api/projects",
            new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" })).Content.ReadFromJsonAsync<IdOnly>())!.Id;
        var created = await admin.PostAsync($"/api/projects/{project}/audits", new { name = "Audit", wcagVersion = "2.2", wcagLevel = "AA" });
        return (project, (await created.Content.ReadFromJsonAsync<IdOnly>())!.Id);
    }

    private async Task SampleAsync(Guid project, Guid audit, params string[] urls)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/sample",
            new { pages = urls.Select(url => new { url, pageType = "other", reason = "manual" }) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task SetAsync(Guid project, Guid audit, string criterion, string? pageUrl, string outcome, string? note)
    {
        var response = await admin.PutAsync($"/api/projects/{project}/audits/{audit}/criteria/{criterion}/result", new { pageUrl, outcome, note });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private Task<HttpResponseMessage> FormAsync(Guid project, Guid audit, string criterion, Dictionary<string, string> fields)
    {
        var form = new MultipartFormDataContent();
        foreach (var (key, value) in fields)
        {
            form.Add(new StringContent(value), key);
        }

        return PostFormAsync($"/api/projects/{project}/audits/{audit}/criteria/{criterion}/evidence", form);
    }

    private Task<HttpResponseMessage> PostFormAsync(string path, HttpContent content)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        request.Headers.Add(AccountServices.AntiforgeryHeaderName, admin.Cookie(AccountServices.RequestTokenCookieName));
        return admin.Http.SendAsync(request);
    }

    /// <summary>A finished scan of the home page where one image fails a rule tagged with <paramref name="tag"/>.</summary>
    private async Task ScanWithFailureAsync(Guid project, string tag)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var now = DateTimeOffset.UtcNow;
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = project,
            Url = "https://example.com/",
            Mode = ScanMode.Site,
            Status = ScanStatus.Completed,
            CreatedAt = now,
            StartedAt = now,
            FinishedAt = now,
        };
        db.Scans.Add(scan);
        var page = new ScanPage { ScanId = scan.Id, Url = "https://example.com/", Title = "Home", Status = ScanPageStatus.Completed, Viewports = ["desktop"] };
        db.ScanPages.Add(page);
        var issue = new Issue
        {
            ProjectId = project,
            Fingerprint = Guid.NewGuid().ToString("N"),
            Signature = "image-alt img",
            RuleId = "image-alt",
            FirstSeenAt = now,
            LastSeenAt = now,
            LastScanId = scan.Id,
        };
        db.Issues.Add(issue);
        await db.SaveChangesAsync();
        db.ScanIssues.Add(new ScanIssue
        {
            ScanId = scan.Id,
            PageId = page.Id,
            IssueId = issue.Id,
            RuleId = "image-alt",
            Impact = "critical",
            Help = "Images must have alternative text",
            Tags = [tag],
            Viewports = ["desktop"],
            Selector = "img",
        });
        await db.SaveChangesAsync();
    }

    private sealed record IdOnly(Guid Id);

    private sealed record Summary(int Total, int Passed, int Failed, int NotApplicable, int NotEvaluated, int? MetPercent);

    private sealed record Evidence(long Id, string Kind, string Value, string? FilePath);

    private sealed record Row(
        string Number, string Name, string Automated, int Violations, string Manual, string Own, string? Note, int PagesChecked, string Status, List<Evidence> Evidence);

    private sealed record Table(Guid? ScanId, Summary Summary, List<Row> Criteria);
}
