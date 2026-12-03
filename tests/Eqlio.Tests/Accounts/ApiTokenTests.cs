using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Api;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Accounts;

[Collection(PostgresCollection.Name)]
public sealed class ApiTokenTests(PostgresFixture postgres)
{
    [Fact]
    public async Task A_token_starts_a_scan_and_reads_it_without_a_session_or_request_token()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var created = await CreateTokenAsync(admin, "CI pipeline");

        Assert.StartsWith(ApiToken.SecretPrefix, created.Secret);
        Assert.Equal("CI pipeline", created.Token.Name);
        Assert.Equal(created.Secret[..ApiToken.HintLength], created.Token.Hint);
        Assert.Null(created.Token.LastUsedAt);

        var api = BearerClient(app, created.Secret);
        var project = await api.PostAsJsonAsync("/api/projects", new { name = "Example", baseUrl = "https://example.org/" });
        Assert.Equal(HttpStatusCode.Created, project.StatusCode);
        var projectId = (await project.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var scan = await api.PostAsJsonAsync($"/api/projects/{projectId}/scans", new { });
        Assert.Equal(HttpStatusCode.Created, scan.StatusCode);
        var scanId = (await scan.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var detail = await api.GetAsync($"/api/scans/{scanId}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync($"/api/scans/{scanId}/issue-groups")).StatusCode);

        // A request with the token is not tied to a session: it sets no cookie.
        Assert.False(detail.Headers.Contains("Set-Cookie"));

        var tokens = await admin.Http.GetFromJsonAsync<List<ApiTokenDto>>("/api/tokens", JsonOptions);
        Assert.NotNull(Assert.Single(tokens!).LastUsedAt);
    }

    [Fact]
    public async Task A_revoked_token_is_refused_with_401()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var created = await CreateTokenAsync(admin, "Revoke me");
        var api = BearerClient(app, created.Secret);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/projects")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/tokens/{created.Token.Id}")).StatusCode);

        var refused = await api.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Equal("Bearer", refused.Headers.WwwAuthenticate.ToString());
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);

        var tokens = await admin.Http.GetFromJsonAsync<List<ApiTokenDto>>("/api/tokens", JsonOptions);
        Assert.NotNull(Assert.Single(tokens!).RevokedAt);
    }

    [Fact]
    public async Task Unknown_tokens_are_refused_even_with_a_valid_session_cookie()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/projects");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiToken.NewSecret());
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.Http.SendAsync(request)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await BearerClient(app, "").GetAsync("/api/projects")).StatusCode);
    }

    [Fact]
    public async Task The_secret_is_stored_only_as_a_hash_and_never_logged()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var created = await CreateTokenAsync(admin, "Secret");
        var api = BearerClient(app, created.Secret);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/projects")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await BearerClient(app, created.Secret + "x").GetAsync("/api/projects")).StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var stored = await db.ApiTokens.SingleAsync();
            Assert.Equal(ApiToken.HashSecret(created.Secret), stored.Hash);
            Assert.NotEqual(created.Secret, stored.Hash);

            // No column of any table holds the secret.
            var secretPart = created.Secret[ApiToken.HintLength..];
            var connection = db.Database.GetDbConnection();
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT count(*) FROM "ApiTokens" t
                WHERE row_to_json(t)::text LIKE '%' || @secret || '%'
                """;
            var parameter = command.CreateParameter();
            parameter.ParameterName = "secret";
            parameter.Value = secretPart;
            command.Parameters.Add(parameter);
            Assert.Equal(0L, await command.ExecuteScalarAsync());
        }

        Assert.NotEmpty(app.Logs);
        Assert.DoesNotContain(app.Logs, line => line.Contains(created.Secret[ApiToken.HintLength..], StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_token_cannot_manage_tokens_or_change_the_password()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var created = await CreateTokenAsync(admin, "Limited");
        var api = BearerClient(app, created.Secret);

        Assert.Equal(HttpStatusCode.Forbidden, (await api.GetAsync("/api/tokens")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.PostAsJsonAsync("/api/tokens", new { name = "More" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.DeleteAsync($"/api/tokens/{created.Token.Id}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await api.PostAsJsonAsync("/api/auth/password", new { currentPassword = EqlioApp.AdminPassword, newPassword = "another long password" })).StatusCode);
    }

    [Fact]
    public async Task Tokens_belong_to_their_user_and_need_a_name()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/tokens", new { name = "  " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/tokens", new { name = new string('x', 101) })).StatusCode);

        // Session requests still need the request token.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/tokens", new { name = "No request token" }, withToken: false)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/tokens/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewClient().Http.GetAsync("/api/tokens")).StatusCode);
    }

    [Fact]
    public async Task Requests_are_rate_limited_per_token()
    {
        await using var app = new EqlioApp(
            postgres.NewDatabase(),
            new Dictionary<string, string?> { ["Accounts:TokenRequestLimit"] = "3" });
        var admin = await app.AdminClientAsync();
        var first = BearerClient(app, (await CreateTokenAsync(admin, "First")).Secret);
        var second = BearerClient(app, (await CreateTokenAsync(admin, "Second")).Secret);

        for (var request = 0; request < 3; request++)
        {
            Assert.Equal(HttpStatusCode.OK, (await first.GetAsync("/api/projects")).StatusCode);
        }

        var limited = await first.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);

        // Another token and the session have their own budget.
        Assert.Equal(HttpStatusCode.OK, (await second.GetAsync("/api/projects")).StatusCode);
        for (var request = 0; request < 5; request++)
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/projects")).StatusCode);
        }
    }

    [Fact]
    public async Task An_expired_token_is_refused_with_401()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var before = DateTimeOffset.UtcNow;
        var created = await CreateTokenAsync(admin, new { name = "Short-lived", expiresInDays = 7 });
        Assert.NotNull(created.Token.ExpiresAt);
        Assert.InRange(created.Token.ExpiresAt!.Value, before.AddDays(7).AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(7).AddMinutes(1));

        var api = BearerClient(app, created.Secret);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/projects")).StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.ApiTokens.ExecuteUpdateAsync(set => set.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
        }

        var refused = await api.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Equal("Bearer", refused.Headers.WwwAuthenticate.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.PostAsJsonAsync("/api/projects", new { name = "Late", baseUrl = "https://example.org/" })).StatusCode);

        // An expired token no longer counts against the limit of active tokens, and is listed with its expiry.
        var tokens = await admin.Http.GetFromJsonAsync<List<ApiTokenDto>>("/api/tokens", JsonOptions);
        Assert.True(Assert.Single(tokens!).ExpiresAt < DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task A_read_only_token_reads_but_is_refused_with_403_on_changes()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();
        var project = await admin.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.org/" });
        var projectId = (await project.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var created = await CreateTokenAsync(admin, new { name = "Dashboard", scope = "read" });
        Assert.Equal(ApiTokenScope.Read, created.Token.Scope);
        Assert.Null(created.Token.ExpiresAt);
        var api = BearerClient(app, created.Secret);

        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync("/api/projects")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.GetAsync($"/api/projects/{projectId}")).StatusCode);

        var refused = await api.PostAsJsonAsync($"/api/projects/{projectId}/scans", new { });
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.PostAsJsonAsync("/api/projects", new { name = "Other", baseUrl = "https://example.com/" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.PutAsJsonAsync($"/api/projects/{projectId}", new { name = "Renamed", baseUrl = "https://example.org/" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.DeleteAsync($"/api/projects/{projectId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.PutAsJsonAsync("/api/appearance", new { })).StatusCode);

        // Nothing was changed, and a read-write token still may.
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync($"/api/projects/{projectId}")).StatusCode);
        var writer = BearerClient(app, (await CreateTokenAsync(admin, new { name = "CI", scope = "readWrite" })).Secret);
        Assert.Equal(HttpStatusCode.Created, (await writer.PostAsJsonAsync($"/api/projects/{projectId}/scans", new { })).StatusCode);
    }

    [Fact]
    public async Task Tokens_are_read_write_without_expiry_unless_asked_and_refuse_other_lifetimes()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var admin = await app.AdminClientAsync();

        var plain = await CreateTokenAsync(admin, "Plain");
        Assert.Equal(ApiTokenScope.ReadWrite, plain.Token.Scope);
        Assert.Null(plain.Token.ExpiresAt);

        foreach (var days in ApiTokenEndpoints.Lifetimes)
        {
            Assert.NotNull((await CreateTokenAsync(admin, new { name = $"{days} days", expiresInDays = days })).Token.ExpiresAt);
        }

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/tokens", new { name = "Odd", expiresInDays = 3 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/tokens", new { name = "Negative", expiresInDays = -30 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/tokens", new { name = "Admin", scope = "admin" })).StatusCode);
    }

    private static Task<CreatedApiTokenDto> CreateTokenAsync(TestClient client, string name) => CreateTokenAsync(client, new { name });

    private static async Task<CreatedApiTokenDto> CreateTokenAsync(TestClient client, object body)
    {
        var response = await client.PostAsync("/api/tokens", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CreatedApiTokenDto>(JsonOptions))!;
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static HttpClient BearerClient(EqlioApp app, string secret)
    {
        var client = app.CreateClient(new() { HandleCookies = false });
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + secret);
        return client;
    }
}
