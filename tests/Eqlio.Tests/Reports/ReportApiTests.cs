using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Reports;

/// <summary>Asking for scan reports and downloading them through the API; the worker that builds them is not running here.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ReportApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;
    private TestClient admin = null!;
    private EvidenceStore evidence = null!;

    public async Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        admin = await app.AdminClientAsync();
        evidence = new EvidenceStore(app.StoragePath);
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task A_report_of_a_finished_scan_is_queued_in_the_chosen_language()
    {
        var scanId = await CreateScanAsync(defaultLanguage: "tr");

        // Not while the scan waits or runs.
        var early = await admin.PostAsync($"/api/scans/{scanId}/reports", new { });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);

        await FinishAsync(scanId);

        // The project's report language by default.
        var queued = await admin.PostAsync($"/api/scans/{scanId}/reports", new { });
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        var report = await queued.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("tr", report.GetProperty("language").GetString());
        Assert.Equal("pending", report.GetProperty("status").GetString());
        var id = report.GetProperty("id").GetGuid();

        // Asked again while it waits: the same report.
        var again = await (await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "tr" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, again.GetProperty("id").GetGuid());

        // Another language is another report, whatever the interface language.
        var german = await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "de" });
        Assert.Equal(HttpStatusCode.Accepted, german.StatusCode);

        var invalid = await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "pt" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/scans/{Guid.NewGuid()}/reports", new { })).StatusCode);

        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/scans/{scanId}/reports");
        Assert.Equal("tr", list.GetProperty("defaultLanguage").GetString());
        Assert.Equal(["de", "tr"], list.GetProperty("items").EnumerateArray().Select(r => r.GetProperty("language").GetString()));

        // Nothing to download until the worker has built it.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/reports/{id}/html")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync($"/api/scans/{scanId}/reports")).StatusCode);
    }

    [Fact]
    public async Task A_summary_report_is_its_own_report_and_keeps_the_installation_address()
    {
        var scanId = await CreateScanAsync(defaultLanguage: "en");
        await FinishAsync(scanId);

        var full = await (await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "tr" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("full", full.GetProperty("detail").GetString());
        var summary = await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "tr", detail = "summary" });
        Assert.Equal(HttpStatusCode.Accepted, summary.StatusCode);
        var summaryReport = await summary.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("summary", summaryReport.GetProperty("detail").GetString());
        Assert.NotEqual(full.GetProperty("id").GetGuid(), summaryReport.GetProperty("id").GetGuid());

        var invalid = await admin.PostAsync($"/api/scans/{scanId}/reports", new { detail = "tiny" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var stored = await db.ScanReports.AsNoTracking().FirstAsync(r => r.Id == summaryReport.GetProperty("id").GetGuid());
        Assert.Equal(ReportDetail.Summary, stored.Detail);
        Assert.Equal("http://localhost", stored.InstallationUrl);
    }

    [Fact]
    public async Task A_ready_report_is_downloaded_as_a_file_that_runs_nothing()
    {
        var scanId = await CreateScanAsync(defaultLanguage: "en");
        await FinishAsync(scanId);
        var id = (await (await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "de" })).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        var (htmlPath, pdfPath) = await MarkReadyAsync(scanId, id);

        var html = await admin.Http.GetAsync($"/api/reports/{id}/html");
        Assert.Equal(HttpStatusCode.OK, html.StatusCode);
        Assert.Equal("text/html", html.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", html.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Matches(@"^eqlio-report-example\.com-\d{4}-\d{2}-\d{2}-de\.html$", html.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Contains("sandbox", html.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("<!DOCTYPE html><title>Bericht</title>", await html.Content.ReadAsStringAsync());

        var pdf = await admin.Http.GetAsync($"/api/reports/{id}/pdf");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);

        var shown = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/reports/{id}");
        Assert.Equal("ready", shown.GetProperty("status").GetString());
        Assert.Equal(3, shown.GetProperty("issueCount").GetInt32());

        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync($"/api/reports/{id}/pdf")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/reports/{id}")).StatusCode);
        Assert.False(File.Exists(evidence.Resolve(htmlPath)));
        Assert.False(File.Exists(evidence.Resolve(pdfPath)));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/reports/{id}")).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_scan_deletes_its_reports()
    {
        var scanId = await CreateScanAsync(defaultLanguage: "en");
        await FinishAsync(scanId);
        var id = (await (await admin.PostAsync($"/api/scans/{scanId}/reports", new { })).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        var (htmlPath, _) = await MarkReadyAsync(scanId, id);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/scans/{scanId}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/reports/{id}")).StatusCode);
        Assert.False(File.Exists(evidence.Resolve(htmlPath)));
    }

    private async Task<Guid> CreateScanAsync(string defaultLanguage)
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/", defaultLanguage });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { url = "https://example.com/" });
        return (await queued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task FinishAsync(Guid scanId)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        await db.Scans.Where(s => s.Id == scanId).ExecuteUpdateAsync(set => set.SetProperty(s => s.Status, ScanStatus.Completed));
    }

    /// <summary>Does what the worker does once a report is built: stores the files and marks it ready.</summary>
    private async Task<(string Html, string Pdf)> MarkReadyAsync(Guid scanId, Guid reportId)
    {
        var html = await evidence.WriteAsync(EvidenceStore.ReportPathFor(scanId, reportId, "html"), "<!DOCTYPE html><title>Bericht</title>"u8.ToArray(), CancellationToken.None);
        var pdf = await evidence.WriteAsync(EvidenceStore.ReportPathFor(scanId, reportId, "pdf"), "%PDF-1.4\n%%EOF\n"u8.ToArray(), CancellationToken.None);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        await db.ScanReports.Where(r => r.Id == reportId).ExecuteUpdateAsync(set => set
            .SetProperty(r => r.Status, ScanReportStatus.Ready)
            .SetProperty(r => r.HtmlPath, html)
            .SetProperty(r => r.PdfPath, pdf)
            .SetProperty(r => r.IssueCount, 3));
        return (html, pdf);
    }
}
