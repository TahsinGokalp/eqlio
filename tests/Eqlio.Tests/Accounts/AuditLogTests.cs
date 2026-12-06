using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.AuditLog;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Accounts;

[Collection(PostgresCollection.Name)]
public sealed class AuditLogTests(PostgresFixture postgres)
{
    private const string Password = "a long enough password";
    private const string MailPassword = "mail-password-0123456789";
    private const string SitePassword = "site-password-0123456789";
    private const string SiteHeader = "Bearer site-header-0123456789";
    private const string AiKey = "sk-audit-log-0123456789";
    private const string WrongPassword = "wrong-password-0123456789";

    private static readonly JsonSerializerOptions Json = TestClient.JsonOptions;

    [Fact]
    public async Task Every_listed_event_kind_is_recorded_with_who_what_and_when_and_no_secret()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();

        // Sign-ins: one that fails, one that works, both from a known address.
        var visitor = app.NewClient("203.0.113.7");
        await visitor.StartSessionAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.LoginAsync(EqlioApp.AdminEmail, WrongPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.LoginAsync("nobody@example.org", WrongPassword)).StatusCode);
        // A password typed into the address field never reaches the log.
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.LoginAsync(WrongPassword, WrongPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await visitor.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);

        // Users and roles.
        var invited = await owner.PostAsync("/api/users", new { email = "member@example.org", role = "member" });
        Assert.Equal(HttpStatusCode.Created, invited.StatusCode);
        var memberId = (await invited.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("user").GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/users/{memberId}/role", new { role = "admin" })).StatusCode);

        // API tokens: created, used for a change, revoked.
        var tokenResponse = await owner.PostAsync("/api/tokens", new { name = "Deploy pipeline" });
        Assert.Equal(HttpStatusCode.Created, tokenResponse.StatusCode);
        var token = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
        var secret = token.GetProperty("secret").GetString()!;
        var tokenId = token.GetProperty("token").GetProperty("id").GetString();

        // Projects: created, changed with a session and with the token, deleted.
        var projectId = await CreateProjectAsync(owner, "Shop");
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/projects/{projectId}", new { name = "Web shop", baseUrl = "https://intranet.example.org/" })).StatusCode);
        var bearer = Bearer(app, secret);
        Assert.Equal(HttpStatusCode.OK, (await bearer.PutAsJsonAsync($"/api/projects/{projectId}/schedule", new { frequency = "daily", time = "02:00", timeZone = "UTC" })).StatusCode);

        // Secrets: AI provider, mail server, the scan's sign-in details.
        Assert.Equal(HttpStatusCode.Created, (await owner.PostAsync("/api/ai/providers", new
        {
            name = "Local", kind = "openAiCompatible", baseUrl = "http://models.test/v1", apiKey = AiKey,
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/mail", new
        {
            host = "mail.example.org", port = 587, userName = "eqlio", password = MailPassword, fromAddress = "eqlio@example.org",
        })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/projects/{projectId}/authentication", new
        {
            basic = new { userName = "scanner", password = SitePassword },
            headers = new[] { new { name = "Authorization", value = SiteHeader } },
        })).StatusCode);

        // An audit locked, then deleted.
        var audit = await (await owner.PostAsync($"/api/projects/{projectId}/audits", new { name = "Annual audit" })).Content.ReadFromJsonAsync<JsonElement>();
        var auditId = audit.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/projects/{projectId}/audits/{auditId}/lock", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/projects/{projectId}/audits/{auditId}")).StatusCode);

        // Data deleted: a scan, all scans of the project, the project itself.
        var queued = await owner.PostAsync($"/api/projects/{projectId}/scans", new { url = "https://intranet.example.org/" });
        Assert.Equal(HttpStatusCode.Created, queued.StatusCode);
        var scanId = (await queued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/scans/{scanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.DeleteAsync($"/api/projects/{projectId}/scans")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/tokens/{tokenId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/projects/{projectId}")).StatusCode);

        var page = await owner.Http.GetFromJsonAsync<AuditLogPageDto>("/api/audit-log?pageSize=200", Json);
        var entries = page!.Items;

        var failed = entries.Where(e => e.Kind == SecurityEventKind.SignInFailed).ToList();
        Assert.Contains(failed, e => e.TargetEmail == EqlioApp.AdminEmail && e.Detail == "wrong password" && e.IpAddress == "203.0.113.7" && e.ActorEmail is null);
        Assert.Contains(failed, e => e.TargetEmail == "nobody@example.org" && e.Detail == "unknown account");
        Assert.Contains(failed, e => e.TargetEmail is null && e.Detail == "unknown account");
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.SignedIn && e.ActorEmail == EqlioApp.AdminEmail && e.IpAddress == "203.0.113.7");
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.UserInvited && e.TargetEmail == "member@example.org" && e.RecordType == "user");
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.RoleChanged && e.TargetEmail == "member@example.org" && e.Detail == "member → admin");
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.ApiTokenCreated && e.Detail == "Deploy pipeline" && e.RecordId == tokenId);
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.ApiTokenRevoked && e.RecordId == tokenId);
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.ProjectCreated && e.Detail == "Shop" && e.RecordId == projectId);

        var renamed = Assert.Single(entries, e => e.Kind == SecurityEventKind.ProjectChanged && e.Detail == "Web shop: settings");
        Assert.Equal("Shop", JsonDocument.Parse(renamed.Before!).RootElement.GetProperty("name").GetString());
        Assert.Equal("Web shop", JsonDocument.Parse(renamed.After!).RootElement.GetProperty("name").GetString());
        Assert.Equal(EqlioApp.AdminEmail, renamed.ActorEmail);
        Assert.Null(renamed.ActorTokenName);

        var scheduled = Assert.Single(entries, e => e.Kind == SecurityEventKind.ProjectChanged && e.Detail == "Web shop: schedule");
        Assert.Equal("Deploy pipeline", scheduled.ActorTokenName);
        Assert.Equal(EqlioApp.AdminEmail, scheduled.ActorEmail);
        Assert.Contains("daily", scheduled.After, StringComparison.Ordinal);

        Assert.Contains(entries, e => e.Kind == SecurityEventKind.AiProviderCreated && e.Detail == "Local");
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.MailSettingsChanged && e.Detail == "mail.example.org (password changed)");
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.SiteAuthenticationChanged && e.ProjectId?.ToString() == projectId);
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.AuditLocked && e.Detail == "Annual audit" && e.RecordId == auditId);
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.AuditDeleted && e.Detail == "Annual audit");
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.ScanDeleted && e.RecordId == scanId);
        Assert.Contains(entries, e => e.Kind == SecurityEventKind.ProjectScansDeleted && e.RecordId == projectId);
        var deleted = Assert.Single(entries, e => e.Kind == SecurityEventKind.ProjectDeleted);
        Assert.StartsWith("Web shop", deleted.Detail, StringComparison.Ordinal);
        Assert.Contains("intranet.example.org", deleted.Before, StringComparison.Ordinal);

        // Newest first, and every entry says when.
        Assert.Equal(entries.OrderByDescending(e => e.At).ThenByDescending(e => e.Id).Select(e => e.Id), entries.Select(e => e.Id));

        // Nothing in the log, read through the API or straight from the database, holds a password, token or key.
        var everything = JsonSerializer.Serialize(entries, Json);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            everything += JsonSerializer.Serialize(await db.SecurityEvents.AsNoTracking().ToListAsync(), Json);
        }

        everything += await owner.Http.GetStringAsync("/api/audit-log/csv");
        foreach (var value in new[] { EqlioApp.AdminPassword, WrongPassword, MailPassword, SitePassword, SiteHeader, "site-header-0123456789", AiKey, secret, secret[..20] })
        {
            Assert.DoesNotContain(value, everything, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Members_and_viewers_cannot_read_the_log_and_no_endpoint_changes_or_deletes_an_entry()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var member = await AcceptAsync(app, owner, "member@example.org", "member");
        var viewer = await AcceptAsync(app, owner, "viewer@example.org", "viewer");
        var admin = await AcceptAsync(app, owner, "admin2@example.org", "admin");

        foreach (var client in new[] { member, viewer })
        {
            foreach (var path in new[] { "/api/audit-log", "/api/audit-log/csv", "/api/audit-log/actors", "/api/audit-log/settings", "/api/security-events" })
            {
                Assert.Equal(HttpStatusCode.Forbidden, (await client.Http.GetAsync(path)).StatusCode);
            }

            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync("/api/audit-log/settings", new { keepDays = 30, storeIpAddresses = false })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/audit-log")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.Http.GetAsync("/api/audit-log/csv")).StatusCode);

        // The only route of the log that is not a read is its settings; entries have no route of their own at all.
        var routes = app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText is { } raw
                && (raw.Contains("audit-log", StringComparison.Ordinal) || raw.Contains("security-event", StringComparison.Ordinal)))
            .SelectMany(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods
                .Select(method => $"{method} {endpoint.RoutePattern.RawText!.TrimEnd('/')}"))
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(
            ["GET /api/audit-log", "GET /api/audit-log/actors", "GET /api/audit-log/csv", "GET /api/audit-log/settings", "GET /api/security-events", "PUT /api/audit-log/settings"],
            routes);
        foreach (var method in new[] { HttpMethod.Delete, HttpMethod.Put, HttpMethod.Patch })
        {
            var response = await owner.SendAsync(method, "/api/audit-log/1", new { detail = "changed" });
            Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed, $"{method}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task Entries_go_only_after_the_retention_period_and_addresses_can_be_turned_off()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();

        var settings = await owner.Http.GetFromJsonAsync<AuditLogSettingsDto>("/api/audit-log/settings", Json);
        Assert.Equal(new AuditLogSettingsDto(365, true), settings);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsync("/api/audit-log/settings", new { keepDays = 29, storeIpAddresses = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsync("/api/audit-log/settings", new { keepDays = 3651, storeIpAddresses = true })).StatusCode);

        var client = app.NewClient("198.51.100.4");
        await client.StartSessionAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsync("/api/audit-log/settings", new { keepDays = 90, storeIpAddresses = false })).StatusCode);
        var stranger = app.NewClient("198.51.100.4");
        await stranger.StartSessionAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.LoginAsync(EqlioApp.AdminEmail, WrongPassword)).StatusCode);

        var entries = (await owner.Http.GetFromJsonAsync<AuditLogPageDto>("/api/audit-log", Json))!.Items;
        Assert.Equal("198.51.100.4", entries.First(e => e.Kind == SecurityEventKind.SignedIn && e.IpAddress is not null).IpAddress);
        var changed = Assert.Single(entries, e => e.Kind == SecurityEventKind.AuditLogSettingsChanged);
        Assert.Null(changed.IpAddress);
        Assert.Equal("""{"keepDays":365,"storeIpAddresses":true}""", changed.Before);
        Assert.Equal("""{"keepDays":90,"storeIpAddresses":false}""", changed.After);
        Assert.Null(Assert.Single(entries, e => e.Kind == SecurityEventKind.SignInFailed).IpAddress);

        // The nightly clean-up removes what is older than 90 days, and nothing newer.
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var now = DateTimeOffset.UtcNow;
        db.SecurityEvents.AddRange(
            new SecurityEvent { At = now.AddDays(-91), Kind = SecurityEventKind.ProjectCreated, Detail = "old" },
            new SecurityEvent { At = now.AddDays(-89), Kind = SecurityEventKind.ProjectCreated, Detail = "recent" });
        await db.SaveChangesAsync();
        var before = await db.SecurityEvents.CountAsync();

        Assert.Equal(1, await AuditLogRetention.PruneAsync(db, now, CancellationToken.None));
        Assert.Equal(before - 1, await db.SecurityEvents.CountAsync());
        Assert.False(await db.SecurityEvents.AnyAsync(e => e.Detail == "old"));
        Assert.True(await db.SecurityEvents.AnyAsync(e => e.Detail == "recent"));
    }

    [Fact]
    public async Task The_log_filters_by_actor_kind_and_time_and_downloads_as_csv()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var admin = await AcceptAsync(app, owner, "admin2@example.org", "admin");
        await CreateProjectAsync(owner, "Owner's project");
        await CreateProjectAsync(admin, "=HYPERLINK(\"https://example.com\")");

        var byAdmin = (await owner.Http.GetFromJsonAsync<AuditLogPageDto>("/api/audit-log?actor=ADMIN2@example.org&kind=projectCreated", Json))!;
        var entry = Assert.Single(byAdmin.Items);
        Assert.Equal("admin2@example.org", entry.ActorEmail);
        Assert.Equal(1, byAdmin.Total);

        var created = (await owner.Http.GetFromJsonAsync<AuditLogPageDto>("/api/audit-log?kind=projectCreated,userInvited", Json))!;
        Assert.Equal(3, created.Total);

        var future = DateTimeOffset.UtcNow.AddDays(1).ToString("O");
        Assert.Equal(0, (await owner.Http.GetFromJsonAsync<AuditLogPageDto>($"/api/audit-log?from={Uri.EscapeDataString(future)}", Json))!.Total);
        Assert.True((await owner.Http.GetFromJsonAsync<AuditLogPageDto>($"/api/audit-log?to={Uri.EscapeDataString(future)}", Json))!.Total >= 4);

        var paged = (await owner.Http.GetFromJsonAsync<AuditLogPageDto>("/api/audit-log?pageSize=1&page=2", Json))!;
        Assert.Single(paged.Items);
        Assert.Equal(2, paged.Page);

        Assert.Equal(HttpStatusCode.BadRequest, (await owner.Http.GetAsync("/api/audit-log?kind=nothing")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.Http.GetAsync("/api/audit-log?from=yesterday")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.Http.GetAsync("/api/audit-log?pageSize=500")).StatusCode);

        var actors = await owner.Http.GetFromJsonAsync<List<string>>("/api/audit-log/actors", Json);
        Assert.Equal(["admin2@example.org", EqlioApp.AdminEmail], actors);

        var response = await owner.Http.GetAsync("/api/audit-log/csv?kind=projectCreated&delimiter=semicolon");
        Assert.Equal("text/csv", response.Content.Headers.ContentType!.MediaType);
        Assert.StartsWith("eqlio-audit-log-", response.Content.Headers.ContentDisposition!.FileName?.Trim('"'), StringComparison.Ordinal);
        var csv = (await response.Content.ReadAsStringAsync()).TrimStart('﻿');
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(string.Join(';', AuditLogEndpoints.CsvHeader), lines[0]);
        Assert.Equal(3, lines.Length);
        Assert.Contains(";projectCreated;admin2@example.org;", lines[1], StringComparison.Ordinal);
        // A name that looks like a formula stays text in a spreadsheet.
        Assert.Contains("'=HYPERLINK", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Changes_are_compared_field_by_field_and_secrets_are_masked()
    {
        var (before, after) = AuditChanges.Compare(
            new { Name = "A", Settings = new { Depth = 2, Pages = 10 }, ApiKey = "old-key", Password = (string?)null },
            new { Name = "B", Settings = new { Depth = 2, Pages = 20 }, ApiKey = "new-key", Password = (string?)"set" });
        Assert.Equal("""{"apiKey":"***","name":"A","password":null,"settings.pages":10}""", before);
        Assert.Equal("""{"apiKey":"***","name":"B","password":"***","settings.pages":20}""", after);
        Assert.Equal((null, null), AuditChanges.Compare(new { Name = "A" }, new { Name = "A" }));
        Assert.Equal("""{"clientSecret":"***","name":"X"}""", AuditChanges.Snapshot(new { Name = "X", ClientSecret = "s" }));

        var (longBefore, _) = AuditChanges.Compare(new { Text = new string('a', 3000) }, new { Text = "b" });
        Assert.Equal("""{"fields":["text"]}""", longBefore);
    }

    private static async Task<string> CreateProjectAsync(TestClient client, string name)
    {
        var created = await client.PostAsync("/api/projects", new { name, baseUrl = "https://intranet.example.org/" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private static async Task<TestClient> AcceptAsync(EqlioApp app, TestClient owner, string email, string role)
    {
        var invited = await owner.PostAsync("/api/users", new { email, role });
        Assert.Equal(HttpStatusCode.Created, invited.StatusCode);
        var link = (await invited.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("link").GetString()!;
        var client = app.NewClient();
        await client.StartSessionAsync();
        var accepted = await client.PostAsync("/api/invitations/accept", new { token = link[(link.IndexOf('#') + 1)..], password = Password });
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        return client;
    }

    private static HttpClient Bearer(EqlioApp app, string secret)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        return client;
    }
}
