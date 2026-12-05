using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Reports;

/// <summary>Read-only links to reports: created and revoked through the API, opened without a session.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ReportShareApiTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string ReportHtml = "<!DOCTYPE html><html lang=\"de\"><title>Bericht</title><h1>Bericht</h1></html>";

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
    public async Task A_link_shows_the_report_without_a_session_and_opens_nothing_else()
    {
        var (projectId, scanId, reportId) = await ReadyScanReportAsync();

        var response = await admin.PostAsync($"/api/reports/{reportId}/shares", new { });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var path = created.GetProperty("path").GetString()!;
        var secret = path["/shared/".Length..];
        Assert.Equal(43, secret.Length);
        Assert.Equal("http://localhost" + path, created.GetProperty("url").GetString());
        var share = created.GetProperty("share");
        Assert.Equal("scan", share.GetProperty("kind").GetString());
        Assert.Equal(EqlioApp.AdminEmail, share.GetProperty("createdBy").GetString());
        Assert.False(share.GetProperty("hasPassword").GetBoolean());
        var expires = share.GetProperty("expiresAt").GetDateTimeOffset() - share.GetProperty("createdAt").GetDateTimeOffset();
        Assert.Equal(TimeSpan.FromDays(30), expires);

        // Opened in a browser without a session.
        var visitor = app.NewClient();
        var page = await visitor.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);
        Assert.Null(page.Content.Headers.ContentDisposition);
        Assert.Equal(ReportHtml, await page.Content.ReadAsStringAsync());
        Assert.Equal("noindex, nofollow, noarchive", page.Headers.GetValues("X-Robots-Tag").Single());
        Assert.Equal("no-referrer", page.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("no-store", page.Headers.CacheControl?.ToString());
        Assert.EndsWith("sandbox", page.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("DENY", page.Headers.GetValues("X-Frame-Options").Single());

        // The secret is no API token, and opens neither the report's own addresses nor anything else.
        var bearer = app.NewClient();
        bearer.Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        foreach (var other in new[]
                 {
                     $"/api/reports/{reportId}/html", $"/api/reports/{reportId}/pdf", $"/api/reports/{reportId}",
                     $"/api/scans/{scanId}", $"/api/projects/{projectId}", $"/api/projects/{projectId}/report-shares",
                 })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await bearer.Http.GetAsync(other)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.Http.GetAsync(other)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.Http.GetAsync($"{other}?token={secret}")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await visitor.Http.GetAsync($"{path}/pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.Http.GetAsync("/shared")).StatusCode);

        // The project's list counts the visit.
        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{projectId}/report-shares");
        Assert.True(list.GetProperty("enabled").GetBoolean());
        var item = Assert.Single(list.GetProperty("items").EnumerateArray());
        Assert.Equal(1, item.GetProperty("accessCount").GetInt32());
        Assert.NotEqual(JsonValueKind.Null, item.GetProperty("lastAccessedAt").ValueKind);
        Assert.Equal("https://example.com/", item.GetProperty("title").GetString());
        Assert.Equal("de", item.GetProperty("language").GetString());
    }

    [Fact]
    public async Task The_secret_is_stored_as_a_hash_and_never_logged()
    {
        var (_, _, reportId) = await ReadyScanReportAsync();
        var created = await (await admin.PostAsync($"/api/reports/{reportId}/shares", new { password = "a shared password" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var path = created.GetProperty("path").GetString()!;
        var secret = path["/shared/".Length..];

        var visitor = app.NewClient();
        Assert.Equal(HttpStatusCode.OK, (await visitor.Http.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostPasswordAsync(visitor, path, "wrong password")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostPasswordAsync(visitor, path, "a shared password")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.Http.GetAsync("/shared/" + ReportShare.NewSecret())).StatusCode);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var stored = await db.ReportShares.AsNoTracking().SingleAsync();
        Assert.Equal(ReportShare.HashSecret(secret), stored.Hash);
        Assert.DoesNotContain(secret, stored.PasswordHash!, StringComparison.Ordinal);
        Assert.DoesNotContain("a shared password", stored.PasswordHash!, StringComparison.Ordinal);
        var row = await db.Database.SqlQueryRaw<string>("SELECT row_to_json(s)::text AS \"Value\" FROM \"ReportShares\" s").SingleAsync();
        Assert.DoesNotContain(secret, row, StringComparison.Ordinal);

        Assert.NotEmpty(app.Logs);
        Assert.DoesNotContain(app.Logs, line => line.Contains(secret, StringComparison.Ordinal));
        Assert.DoesNotContain(app.Logs, line => line.Contains(secret[..20], StringComparison.Ordinal));
        Assert.DoesNotContain(app.Logs, line => line.Contains("a shared password", StringComparison.Ordinal));

        // The creation is in the security log, without the secret.
        var events = await db.SecurityEvents.AsNoTracking().Where(e => e.Kind == SecurityEventKind.ReportShareCreated).ToListAsync();
        var recorded = Assert.Single(events);
        Assert.DoesNotContain(secret, recorded.Detail!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_expired_or_revoked_link_answers_404()
    {
        var (projectId, _, reportId) = await ReadyScanReportAsync();
        var first = await CreateAsync($"/api/reports/{reportId}/shares", new { expiresInDays = 1 });
        var second = await CreateAsync($"/api/reports/{reportId}/shares", new { expiresInDays = 365 });
        var visitor = app.NewClient();
        Assert.Equal(HttpStatusCode.OK, (await visitor.Http.GetAsync(first.Path)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.Http.GetAsync(second.Path)).StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.ReportShares.Where(s => s.Id == first.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
        }

        var expired = await visitor.Http.GetAsync(first.Path);
        Assert.Equal(HttpStatusCode.NotFound, expired.StatusCode);
        Assert.Contains("Link not available", await expired.Content.ReadAsStringAsync());
        Assert.Equal("noindex, nofollow, noarchive", expired.Headers.GetValues("X-Robots-Tag").Single());

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/report-shares/{second.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.Http.GetAsync(second.Path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/report-shares/{Guid.NewGuid()}")).StatusCode);

        // Neither is listed as active any more.
        var list = await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{projectId}/report-shares");
        Assert.Empty(list.GetProperty("items").EnumerateArray());

        // Deleting the report removes its links.
        var third = await CreateAsync($"/api/reports/{reportId}/shares", new { });
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/reports/{reportId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.Http.GetAsync(third.Path)).StatusCode);
    }

    [Fact]
    public async Task An_audit_report_can_be_shared()
    {
        var (projectId, _, _) = await ReadyScanReportAsync();
        var audit = await (await admin.PostAsync($"/api/projects/{projectId}/audits", new { name = "Annual audit" })).Content.ReadFromJsonAsync<JsonElement>();
        var auditId = audit.GetProperty("id").GetGuid();
        var reportId = Guid.CreateVersion7();
        var html = await evidence.WriteAsync($"audits/{auditId}/reports/{reportId}.html", "<!DOCTYPE html><title>Audit</title>"u8.ToArray(), CancellationToken.None);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            db.AuditReports.Add(new AuditReport
            {
                Id = reportId, AuditId = auditId, Language = "tr", Status = ScanReportStatus.Ready, HtmlPath = html, CreatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        var share = await CreateAsync($"/api/audit-reports/{reportId}/shares", new { password = "a shared password" });
        var visitor = app.NewClient();
        var form = await visitor.Http.GetAsync(share.Path);
        Assert.Equal(HttpStatusCode.OK, form.StatusCode);
        var formHtml = await form.Content.ReadAsStringAsync();
        // The password form is in the report's language.
        Assert.Contains("<html lang=\"tr\">", formHtml);
        Assert.Contains("Raporu aç", formHtml);
        Assert.DoesNotContain("Audit", formHtml);

        var opened = await PostPasswordAsync(visitor, share.Path, "a shared password");
        Assert.Equal("<!DOCTYPE html><title>Audit</title>", await opened.Content.ReadAsStringAsync());

        var item = Assert.Single((await admin.Http.GetFromJsonAsync<JsonElement>($"/api/projects/{projectId}/report-shares"))
            .GetProperty("items").EnumerateArray());
        Assert.Equal("audit", item.GetProperty("kind").GetString());
        Assert.Equal("Annual audit", item.GetProperty("title").GetString());
        Assert.True(item.GetProperty("hasPassword").GetBoolean());
    }

    [Fact]
    public async Task Links_are_checked_before_they_are_created()
    {
        var (_, scanId, reportId) = await ReadyScanReportAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/reports/{reportId}/shares", new { expiresInDays = 366 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/reports/{reportId}/shares", new { expiresInDays = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/api/reports/{reportId}/shares", new { password = "short" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/reports/{Guid.NewGuid()}/shares", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/audit-reports/{Guid.NewGuid()}/shares", new { })).StatusCode);

        // A report still being built cannot be shared.
        var pending = (await (await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "en" })).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        var conflict = await admin.PostAsync($"/api/reports/{pending}/shares", new { });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal("reportNotReady", (await conflict.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Wrong_links_and_passwords_are_rate_limited_per_client_address()
    {
        var (_, _, reportId) = await ReadyScanReportAsync();
        var share = await CreateAsync($"/api/reports/{reportId}/shares", new { password = "a shared password" });

        // Unknown links: 20 a minute from one address, then 429 even for a good link.
        var guesser = app.NewClient("203.0.113.7");
        for (var i = 0; i < 20; i++)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await guesser.Http.GetAsync("/shared/" + ReportShare.NewSecret())).StatusCode);
        }

        var blocked = await guesser.Http.GetAsync(share.Path);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.NotNull(blocked.Headers.RetryAfter);
        Assert.Contains("Too many attempts", await blocked.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await app.NewClient("203.0.113.8").Http.GetAsync(share.Path)).StatusCode);

        // Wrong passwords: 5 for a link from one address, then 429 even for the right one; other addresses still get in.
        var other = app.NewClient("203.0.113.9");
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await PostPasswordAsync(other, share.Path, $"wrong password {i}")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await PostPasswordAsync(other, share.Path, "a shared password")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostPasswordAsync(app.NewClient("203.0.113.10"), share.Path, "a shared password")).StatusCode);
    }

    [Fact]
    public async Task Sharing_can_be_turned_off_for_the_installation()
    {
        var (_, _, reportId) = await ReadyScanReportAsync();
        var share = await CreateAsync($"/api/reports/{reportId}/shares", new { });

        await using var off = new EqlioApp(app.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()["ConnectionStrings:Default"]!,
            new Dictionary<string, string?> { ["ReportSharing:Enabled"] = "false", ["Storage:Path"] = app.StoragePath });
        var visitor = off.NewClient();
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.Http.GetAsync(share.Path)).StatusCode);

        var offAdmin = off.NewClient();
        await offAdmin.StartSessionAsync();
        Assert.Equal(HttpStatusCode.OK, (await offAdmin.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);
        Assert.False((await offAdmin.Http.GetFromJsonAsync<JsonElement>("/api/report-sharing")).GetProperty("enabled").GetBoolean());
        var refused = await offAdmin.PostAsync($"/api/reports/{reportId}/shares", new { });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("sharingDisabled", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private static Task<HttpResponseMessage> PostPasswordAsync(TestClient client, string path, string password) =>
        client.Http.PostAsync(path, new FormUrlEncodedContent([KeyValuePair.Create("password", password)]));

    private async Task<(Guid Id, string Path)> CreateAsync(string path, object body)
    {
        var response = await admin.PostAsync(path, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (created.GetProperty("share").GetProperty("id").GetGuid(), created.GetProperty("path").GetString()!);
    }

    /// <summary>A finished scan with a ready German report, as the worker leaves it.</summary>
    private async Task<(Guid ProjectId, Guid ScanId, Guid ReportId)> ReadyScanReportAsync()
    {
        var created = await admin.PostAsync("/api/projects", new { name = $"Example {Guid.NewGuid():N}", baseUrl = "https://example.com/" });
        var projectId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var queued = await admin.PostAsync($"/api/projects/{projectId}/scans", new { url = "https://example.com/" });
        var scanId = (await queued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        await db.Scans.Where(s => s.Id == scanId).ExecuteUpdateAsync(set => set.SetProperty(s => s.Status, ScanStatus.Completed));

        var reportId = (await (await admin.PostAsync($"/api/scans/{scanId}/reports", new { lang = "de" })).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();
        var html = await evidence.WriteAsync(EvidenceStore.ReportPathFor(scanId, reportId, "html"), System.Text.Encoding.UTF8.GetBytes(ReportHtml), CancellationToken.None);
        await db.ScanReports.Where(r => r.Id == reportId).ExecuteUpdateAsync(set => set
            .SetProperty(r => r.Status, ScanReportStatus.Ready)
            .SetProperty(r => r.HtmlPath, html));
        return (projectId, scanId, reportId);
    }
}
