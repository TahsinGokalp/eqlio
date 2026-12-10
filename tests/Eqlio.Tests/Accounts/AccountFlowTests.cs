using System.Net;
using System.Net.Http.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Accounts;

[Collection(PostgresCollection.Name)]
public sealed class AccountFlowTests(PostgresFixture postgres) : IAsyncLifetime
{
    private EqlioApp app = null!;

    public Task InitializeAsync()
    {
        app = new EqlioApp(postgres.NewDatabase());
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await app.DisposeAsync();

    [Fact]
    public async Task Scans_need_a_session()
    {
        var client = app.NewClient();
        await client.StartSessionAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Http.GetAsync("/api/scans")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Http.GetAsync($"/api/scans/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Http.GetAsync("/api/projects")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.com" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync($"/api/projects/{Guid.NewGuid()}/scans", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Http.GetAsync("/api/does-not-exist")).StatusCode);
    }

    [Fact]
    public async Task Health_check_and_session_state_are_public()
    {
        var client = app.NewClient();

        Assert.Equal(HttpStatusCode.OK, (await client.Http.GetAsync("/healthz")).StatusCode);

        var session = await client.StartSessionAsync();
        Assert.True(session.SetupRequired);
        Assert.Null(session.User);
        Assert.NotNull(client.Cookie(AccountServices.RequestTokenCookieName));
    }

    [Fact]
    public void Only_setup_sign_in_single_sign_on_session_state_theme_colour_invitations_and_digest_unsubscribe_skip_the_session_check()
    {
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true)
            .ToList();

        Assert.NotEmpty(endpoints);

        var anonymous = endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null
                || endpoint.Metadata.GetMetadata<IAuthorizeData>() is null)
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .Order()
            .ToList();

        // The theme colour is public so the sign-in page shows it too; changing it needs a session.
        // Accepting an invitation is how an invited user gets a password; the link itself is the proof.
        // Single sign-on starts signed out and comes back from the provider before there is a session.
        // The weekly digest's unsubscribe link carries a token signed for one user; it only turns that user's digest off.
        Assert.Equal(["/api/appearance", "/api/auth/login", "/api/auth/saml/acs", "/api/auth/saml/metadata", "/api/auth/saml/start", "/api/auth/sso/callback", "/api/auth/sso/start", "/api/digest/unsubscribe", "/api/invitations/accept", "/api/invitations/lookup", "/api/session", "/api/setup"], anonymous);
    }

    [Fact]
    public async Task Setup_creates_the_first_administrator_once()
    {
        var first = app.NewClient();
        await first.StartSessionAsync();

        var created = await first.PostAsync("/api/setup", new { email = EqlioApp.AdminEmail, password = EqlioApp.AdminPassword });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        // Setup signs the administrator in.
        Assert.Equal(HttpStatusCode.OK, (await first.Http.GetAsync("/api/scans")).StatusCode);
        var session = await first.StartSessionAsync();
        Assert.False(session.SetupRequired);
        Assert.Equal(EqlioApp.AdminEmail, session.User?.Email);

        var second = app.NewClient();
        Assert.False((await second.StartSessionAsync()).SetupRequired);
        var again = await second.PostAsync("/api/setup", new { email = "other@example.org", password = "another long password" });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        // A signed-in user cannot run setup a second time either.
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await first.PostAsync("/api/setup", new { email = "other@example.org", password = "another long password" })).StatusCode);

        using var scope = app.Services.CreateScope();
        Assert.Equal(1, scope.ServiceProvider.GetRequiredService<UserManager<EqlioUser>>().Users.Count());
    }

    [Fact]
    public async Task Simultaneous_setup_requests_create_one_administrator()
    {
        var clients = Enumerable.Range(0, 5).Select(_ => app.NewClient()).ToList();
        foreach (var client in clients)
        {
            await client.StartSessionAsync();
        }

        var responses = await Task.WhenAll(clients.Select((client, index) =>
            client.PostAsync("/api/setup", new { email = $"admin{index}@example.org", password = EqlioApp.AdminPassword })));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(
            responses.Where(response => response.StatusCode != HttpStatusCode.Created),
            response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
    }

    [Theory]
    [InlineData("not-an-address", "correct horse battery", "email")]
    [InlineData("admin@example.org", "short", "password")]
    [InlineData("admin@example.org", "", "password")]
    public async Task Setup_rejects_invalid_input(string email, string password, string field)
    {
        var client = app.NewClient();
        await client.StartSessionAsync();

        var response = await client.PostAsync("/api/setup", new { email, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblem>();
        Assert.Contains(field, problem!.Errors.Keys);
        Assert.True((await client.StartSessionAsync()).SetupRequired);
    }

    [Fact]
    public async Task Sign_in_and_sign_out()
    {
        await app.AdminClientAsync();

        var client = app.NewClient();
        await client.StartSessionAsync();

        var login = await client.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.Http.GetAsync("/api/scans")).StatusCode);

        var logout = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Http.GetAsync("/api/scans")).StatusCode);
    }

    [Fact]
    public async Task Session_cookie_is_http_only_and_same_site_strict()
    {
        var client = app.NewClient();
        await client.StartSessionAsync();

        var response = await client.PostAsync("/api/setup", new { email = EqlioApp.AdminEmail, password = EqlioApp.AdminPassword });

        var cookie = Assert.Single(
            response.Headers.GetValues("Set-Cookie"),
            header => header.StartsWith(AccountServices.SessionCookieName + "=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_address_get_the_same_answer()
    {
        await app.AdminClientAsync();
        var client = app.NewClient();
        await client.StartSessionAsync();

        var wrongPassword = await client.LoginAsync(EqlioApp.AdminEmail, "not the password at all");
        var unknownAddress = await client.LoginAsync("nobody@example.org", "not the password at all");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownAddress.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await unknownAddress.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_out_that_address_but_not_the_owner()
    {
        await app.AdminClientAsync();
        var attacker = app.NewClient("203.0.113.7");
        await attacker.StartSessionAsync();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await attacker.LoginAsync(EqlioApp.AdminEmail, $"wrong password {attempt}")).StatusCode);
        }

        // Even the right password is refused from that address while the lock lasts, with the same answer.
        var refused = await attacker.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await attacker.Http.GetAsync("/api/scans")).StatusCode);

        // The owner, from another address, can still sign in, and the account itself is not locked.
        var owner = app.NewClient("198.51.100.20");
        await owner.StartSessionAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);

        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<EqlioUser>>();
        Assert.False(await users.IsLockedOutAsync((await users.FindByEmailAsync(EqlioApp.AdminEmail))!));
    }

    [Fact]
    public async Task Sign_out_ends_copies_of_the_session_cookie()
    {
        await using var quick = new EqlioApp(postgres.NewDatabase())
        {
            TestServices = services => services.Configure<SecurityStampValidatorOptions>(validator => validator.ValidationInterval = TimeSpan.Zero),
        };
        var admin = await quick.AdminClientAsync();
        var copy = quick.NewClient();
        copy.SetCookie(AccountServices.SessionCookieName, admin.Cookie(AccountServices.SessionCookieName)!);
        Assert.Equal(HttpStatusCode.OK, (await copy.Http.GetAsync("/api/scans")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync("/api/auth/logout", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.Http.GetAsync("/api/scans")).StatusCode);
    }

    [Fact]
    public async Task Changes_without_a_request_token_are_refused()
    {
        var admin = await app.AdminClientAsync();

        var project = new { name = "Example", baseUrl = "https://example.com" };
        var created = await admin.PostAsync("/api/projects", project, withToken: false);
        Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);

        var forged = new HttpRequestMessage(HttpMethod.Post, "/api/projects")
        {
            Content = JsonContent.Create(project),
        };
        forged.Headers.Add(AccountServices.AntiforgeryHeaderName, "forged");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Http.SendAsync(forged)).StatusCode);

        var login = app.NewClient();
        await login.StartSessionAsync();
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await login.PostAsync("/api/auth/login", new { email = EqlioApp.AdminEmail, password = EqlioApp.AdminPassword }, withToken: false)).StatusCode);

        // With the token the same request goes through.
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync("/api/projects", project)).StatusCode);
    }

    [Fact]
    public async Task Change_password()
    {
        var admin = await app.AdminClientAsync();
        const string newPassword = "a different long passphrase";

        var wrong = await admin.PostAsync("/api/auth/password", new { currentPassword = "not the password at all", newPassword });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Contains("currentPassword", (await wrong.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);

        var weak = await admin.PostAsync("/api/auth/password", new { currentPassword = EqlioApp.AdminPassword, newPassword = "short" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Contains("newPassword", (await weak.Content.ReadFromJsonAsync<ValidationProblem>())!.Errors.Keys);

        var changed = await admin.PostAsync("/api/auth/password", new { currentPassword = EqlioApp.AdminPassword, newPassword });
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);

        // The session that changed the password stays signed in.
        Assert.Equal(HttpStatusCode.OK, (await admin.Http.GetAsync("/api/scans")).StatusCode);

        var client = app.NewClient();
        await client.StartSessionAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(EqlioApp.AdminEmail, newPassword)).StatusCode);
    }

    [Fact]
    public async Task Change_password_needs_a_session()
    {
        var client = app.NewClient();
        await client.StartSessionAsync();

        var response = await client.PostAsync("/api/auth/password", new { currentPassword = "x", newPassword = "a different long passphrase" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Passwords_are_stored_as_hashes()
    {
        await app.AdminClientAsync();

        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<EqlioUser>>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<EqlioUser>>();
        var user = await users.FindByEmailAsync(EqlioApp.AdminEmail);

        Assert.NotNull(user!.PasswordHash);
        Assert.DoesNotContain(EqlioApp.AdminPassword, user.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, user.PasswordHash, EqlioApp.AdminPassword));

        // Format marker 0x01 is the current PBKDF2 scheme.
        Assert.Equal(0x01, Convert.FromBase64String(user.PasswordHash)[0]);
    }

    [Fact]
    public async Task Logs_contain_no_passwords_or_cookie_values()
    {
        const string newPassword = "a different long passphrase";
        var admin = await app.AdminClientAsync();
        await admin.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.com" });
        await admin.PostAsync("/api/auth/password", new { currentPassword = EqlioApp.AdminPassword, newPassword });

        var client = app.NewClient();
        await client.StartSessionAsync();
        await client.LoginAsync(EqlioApp.AdminEmail, "not the password at all");
        await client.LoginAsync(EqlioApp.AdminEmail, newPassword);
        await client.Http.GetAsync("/api/scans");

        var secrets = new List<string> { EqlioApp.AdminPassword, newPassword, "not the password at all" };
        foreach (var name in new[] { AccountServices.SessionCookieName, AccountServices.AntiforgeryCookieName, AccountServices.RequestTokenCookieName })
        {
            secrets.AddRange(new[] { admin.Cookie(name), client.Cookie(name) }.OfType<string>());
        }

        Assert.Contains(secrets, secret => secret.Length > 40);
        Assert.NotEmpty(app.Logs);
        foreach (var line in app.Logs)
        {
            foreach (var secret in secrets)
            {
                Assert.DoesNotContain(secret, line);
            }
        }
    }

    private sealed record ValidationProblem(Dictionary<string, string[]> Errors);
}
