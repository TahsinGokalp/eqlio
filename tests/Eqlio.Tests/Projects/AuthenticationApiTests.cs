using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Tests.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Projects;

/// <summary>A project's sign-in details through the API: stored encrypted, never sent back, logged, reported or exported.</summary>
[Collection(PostgresCollection.Name)]
public sealed class AuthenticationApiTests(PostgresFixture postgres)
{
    private const string Password = "basic-pa55-1f9c";
    private const string Token = "Bearer token-7d2e9a";
    private const string ApiKey = "api-key-40b1";
    private const string Session = "session-value-c83f";

    private static readonly string[] Secrets = [Password, Token, ApiKey, Session];

    [Fact]
    public async Task Sign_in_details_are_stored_encrypted_and_only_their_names_come_back()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await CreateProjectAsync(admin);

        var initial = await admin.Http.GetFromJsonAsync<AuthenticationDto>($"/api/projects/{project}/authentication", Json);
        Assert.False(initial!.Configured);
        Assert.Empty(initial.SuggestedExcludePatterns);

        var saved = await admin.PutAsync($"/api/projects/{project}/authentication", new
        {
            basic = new { userName = "scanner", password = Password },
            headers = new[] { new { name = "Authorization", value = Token }, new { name = "X-Api-Key", value = ApiKey } },
            cookies = new[] { new { name = "session", value = Session } },
            signInPattern = " /login* ",
        });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var body = await saved.Content.ReadAsStringAsync();
        var dto = JsonSerializer.Deserialize<AuthenticationDto>(body, Json)!;
        Assert.True(dto.Configured);
        Assert.Equal("https://intranet.example.org", dto.Origin);
        Assert.True(dto.OriginMatches);
        Assert.True(dto.HasBasic);
        Assert.Equal(["Authorization", "X-Api-Key"], dto.HeaderNames);
        Assert.Equal(["session"], dto.CookieNames);
        Assert.Equal("/login*", dto.SignInPattern);
        Assert.False(dto.Unreadable);
        Assert.Contains("/*logout*", dto.SuggestedExcludePatterns);

        // Nothing the API answers holds a value: the details, the project, the project list.
        var answers = new List<string>
        {
            body,
            await admin.Http.GetStringAsync($"/api/projects/{project}/authentication"),
            await admin.Http.GetStringAsync($"/api/projects/{project}"),
            await admin.Http.GetStringAsync("/api/projects"),
        };
        AssertNoSecret(answers);
        Assert.DoesNotContain(answers, answer => answer.Contains("\"scanner\"", StringComparison.Ordinal));

        // The database holds them encrypted; the key ring the worker shares reads them back.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var raw = await db.Database.SqlQueryRaw<string>("""SELECT row_to_json(p)::text AS "Value" FROM "Projects" p""").ToListAsync();
            AssertNoSecret(raw);
            Assert.DoesNotContain(raw, row => row.Contains("scanner", StringComparison.Ordinal));

            var stored = (await db.Projects.AsNoTracking().FirstAsync(p => p.Id == project)).Authentication!;
            var secrets = scope.ServiceProvider.GetRequiredService<SecretProtector>();
            var credentials = SiteCredentials.FromJson(secrets.TryUnprotect(stored.Cipher, SecretProtector.SiteCredentials)!)!;
            Assert.Equal("scanner", credentials.BasicUserName);
            Assert.Equal(Password, credentials.BasicPassword);
            Assert.Equal([new NamedValue("Authorization", Token), new NamedValue("X-Api-Key", ApiKey)], credentials.Headers);
            Assert.Equal([new NamedValue("session", Session)], credentials.Cookies);
        }

        // Taking the suggested exclude patterns empties the suggestion.
        var settings = await admin.PutAsync($"/api/projects/{project}", new
        {
            name = "Portal",
            baseUrl = "https://intranet.example.org/",
            settings = new { excludePatterns = SiteAuthenticationRules.SuggestedExcludePatterns },
        });
        Assert.Equal(HttpStatusCode.OK, settings.StatusCode);
        var after = await admin.Http.GetFromJsonAsync<AuthenticationDto>($"/api/projects/{project}/authentication", Json);
        Assert.Empty(after!.SuggestedExcludePatterns);

        AssertNoSecret(app.Logs);
    }

    [Fact]
    public async Task Values_left_out_keep_the_stored_ones_until_the_project_moves_to_another_site()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await CreateProjectAsync(admin);
        await SetAllAsync(admin, project);

        // Basic authentication and one header kept, a header replaced, the cookie removed.
        var kept = await admin.PutAsync($"/api/projects/{project}/authentication", new
        {
            basic = new { },
            headers = new object[] { new { name = "authorization" }, new { name = "X-Api-Key", value = "changed" } },
        });
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        var credentials = await ReadStoredAsync(app, project);
        Assert.Equal(Password, credentials.BasicPassword);
        Assert.Equal([new NamedValue("authorization", Token), new NamedValue("X-Api-Key", "changed")], credentials.Headers);
        Assert.Empty(credentials.Cookies);

        // A value that was never stored cannot be kept.
        var missing = await admin.PutAsync($"/api/projects/{project}/authentication", new { cookies = new[] { new { name = "session" } } });
        await AssertErrorAsync(missing, "cookies[0].value");

        // After the home address moves to another site, stored values are not sent there: each must be entered again.
        var moved = await admin.PutAsync($"/api/projects/{project}", new { name = "Portal", baseUrl = "https://other.example.net/" });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        var dto = await admin.Http.GetFromJsonAsync<AuthenticationDto>($"/api/projects/{project}/authentication", Json);
        Assert.False(dto!.OriginMatches);
        Assert.Equal("https://intranet.example.org", dto.Origin);

        var keepAfterMove = await admin.PutAsync($"/api/projects/{project}/authentication", new { basic = new { } });
        await AssertErrorAsync(keepAfterMove, "basic.userName");
        var enteredAgain = await admin.PutAsync($"/api/projects/{project}/authentication", new
        {
            headers = new[] { new { name = "X-Api-Key", value = ApiKey } },
        });
        Assert.Equal(HttpStatusCode.OK, enteredAgain.StatusCode);
        dto = await enteredAgain.Content.ReadFromJsonAsync<AuthenticationDto>(Json);
        Assert.Equal("https://other.example.net", dto!.Origin);
        Assert.True(dto.OriginMatches);

        var removed = await admin.DeleteAsync($"/api/projects/{project}/authentication");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        dto = await admin.Http.GetFromJsonAsync<AuthenticationDto>($"/api/projects/{project}/authentication", Json);
        Assert.False(dto!.Configured);
    }

    public static TheoryData<string, string> InvalidBodies => new()
    {
        { "{}", "basic" },
        { """{"basic":{"userName":"a:b","password":"x"}}""", "basic.userName" },
        { """{"basic":{"userName":"scanner"}}""", "basic.password" },
        { """{"headers":[{"name":"Host","value":"x"}]}""", "headers[0].name" },
        { """{"headers":[{"name":"Cookie","value":"x"}]}""", "headers[0].name" },
        { """{"headers":[{"name":"Sec-Fetch-Site","value":"x"}]}""", "headers[0].name" },
        { """{"headers":[{"name":"Bad Name","value":"x"}]}""", "headers[0].name" },
        { """{"headers":[{"name":"X-A","value":"one\r\nX-B: two"}]}""", "headers[0].value" },
        { """{"headers":[{"name":"X-A","value":"1"},{"name":"x-a","value":"2"}]}""", "headers[1].name" },
        { """{"cookies":[{"name":"session","value":"a;b"}]}""", "cookies[0].value" },
        { """{"cookies":[{"name":"se=ssion","value":"a"}]}""", "cookies[0].name" },
        { """{"headers":[{"name":"X-A","value":"1"}],"signInPattern":"login"}""", "signInPattern" },
    };

    [Theory]
    [MemberData(nameof(InvalidBodies))]
    public async Task Invalid_details_are_refused_by_field(string body, string field)
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await CreateProjectAsync(admin);

        var response = await admin.SendAsync(HttpMethod.Put, $"/api/projects/{project}/authentication", JsonDocument.Parse(body).RootElement);

        await AssertErrorAsync(response, field);
        var dto = await admin.Http.GetFromJsonAsync<AuthenticationDto>($"/api/projects/{project}/authentication", Json);
        Assert.False(dto!.Configured);
    }

    [Fact]
    public async Task A_read_only_token_cannot_change_them()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await CreateProjectAsync(admin);
        var created = await admin.PostAsync("/api/tokens", new { name = "Reader", scope = "read" });
        var secret = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("secret").GetString();

        using var reader = app.CreateClient(new() { HandleCookies = false });
        reader.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + secret);
        var response = await reader.PutAsJsonAsync($"/api/projects/{project}/authentication", new { cookies = new[] { new { name = "s", value = "v" } } });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await reader.GetAsync($"/api/projects/{project}/authentication")).StatusCode);
    }

    [Fact]
    public async Task Reports_and_exports_of_a_signed_in_scan_hold_none_of_the_details()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await CreateProjectAsync(admin);
        await SetAllAsync(admin, project);

        Guid scanId;
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var settings = (await db.Projects.AsNoTracking().FirstAsync(p => p.Id == project)).Settings;
            var scan = new Scan
            {
                Id = Guid.CreateVersion7(),
                ProjectId = project,
                Url = "https://intranet.example.org/",
                Mode = ScanMode.Site,
                Status = ScanStatus.Completed,
                Settings = settings.Copy(),
                CreatedAt = DateTimeOffset.UtcNow,
                FinishedAt = DateTimeOffset.UtcNow,
            };
            var page = new ScanPage
            {
                ScanId = scan.Id,
                Url = "https://intranet.example.org/",
                Status = ScanPageStatus.Completed,
                Title = "Portal",
                Viewports = ["desktop"],
            };
            db.Scans.Add(scan);
            db.ScanPages.Add(page);
            await db.SaveChangesAsync();
            db.ScanIssues.Add(new ScanIssue
            {
                ScanId = scan.Id,
                PageId = page.Id,
                Kind = ScanIssueKind.Violation,
                RuleId = "image-alt",
                Impact = "critical",
                Help = "Images must have alternative text",
                Selector = "img",
                Html = "<img src=\"/logo.png\">",
                Viewports = ["desktop"],
            });
            await db.SaveChangesAsync();
            scanId = scan.Id;

            var data = await ReportQuery.LoadAsync(db, scanId, "en", DateTimeOffset.UtcNow, ReportDetail.Full, null, CancellationToken.None);
            var html = ReportHtml.Render(data!).Html;
            Assert.Contains("intranet.example.org", html);
            AssertNoSecret([html]);
        }

        var exports = new List<string>();
        foreach (var format in new[] { "csv", "json" })
        {
            var response = await admin.Http.GetAsync($"/api/scans/{scanId}/issue-groups/export?format={format}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            exports.Add(await response.Content.ReadAsStringAsync());
        }

        exports.Add(await admin.Http.GetStringAsync($"/api/scans/{scanId}"));
        AssertNoSecret(exports);
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static async Task<Guid> CreateProjectAsync(TestClient admin)
    {
        var created = await admin.PostAsync("/api/projects", new { name = "Portal", baseUrl = "https://intranet.example.org/" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task SetAllAsync(TestClient admin, Guid project)
    {
        var saved = await admin.PutAsync($"/api/projects/{project}/authentication", new
        {
            basic = new { userName = "scanner", password = Password },
            headers = new[] { new { name = "Authorization", value = Token }, new { name = "X-Api-Key", value = ApiKey } },
            cookies = new[] { new { name = "session", value = Session } },
        });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
    }

    private static async Task<SiteCredentials> ReadStoredAsync(EqlioApp app, Guid project)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        var stored = (await db.Projects.AsNoTracking().FirstAsync(p => p.Id == project)).Authentication!;
        var json = scope.ServiceProvider.GetRequiredService<SecretProtector>().TryUnprotect(stored.Cipher, SecretProtector.SiteCredentials)!;
        return SiteCredentials.FromJson(json)!;
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).ToList();
        Assert.Contains(field, errors);
    }

    private static void AssertNoSecret(IEnumerable<string> texts)
    {
        foreach (var text in texts)
        {
            foreach (var secret in Secrets)
            {
                Assert.False(text.Contains(secret, StringComparison.Ordinal), $"Holds a secret: {text}");
            }
        }
    }

    private sealed record AuthenticationDto(
        bool Configured,
        string? Origin,
        bool OriginMatches,
        bool HasBasic,
        List<string> HeaderNames,
        List<string> CookieNames,
        string? SignInPattern,
        bool Unreadable,
        DateTimeOffset? UpdatedAt,
        List<string> SuggestedExcludePatterns);
}
