using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Accounts.Keycloak;

/// <summary>Single sign-on against a real Keycloak, through its own sign-in form.</summary>
[Collection(KeycloakCollection.Name)]
public sealed class SingleSignOnTests(KeycloakFixture keycloak, PostgresFixture postgres)
{
    private const string Password = "a long enough password";

    private static readonly JsonSerializerOptions Json = TestClient.JsonOptions;

    private EqlioApp NewApp() => new(postgres.NewDatabase(), new Dictionary<string, string?> { ["SingleSignOn:RequireHttps"] = "false" });

    private object Settings(
        string signUp = "open",
        bool localSignInDisabled = false,
        string? clientSecret = KeycloakFixture.ClientSecret,
        string[]? allowedDomains = null,
        object[]? roleMappings = null) => new
    {
        enabled = true,
        discoveryUrl = keycloak.Issuer,
        clientId = KeycloakFixture.ClientId,
        clientSecret,
        scopes = "openid profile email",
        signUp,
        allowedDomains = allowedDomains ?? [],
        roleClaim = "groups",
        roleMappings = roleMappings ?? new object[]
        {
            new { value = "eqlio-admins", role = "admin" },
            new { value = "eqlio-members", role = "member" },
        },
        localSignInDisabled,
    };

    [Fact]
    public async Task Signs_in_creates_accounts_on_first_sign_in_and_maps_groups_to_roles()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();

        // Without settings the sign-in page does not offer it, and starting it goes back with an error.
        Assert.False((await app.NewClient().StartSessionAsync()).SignIn.SingleSignOn);
        Assert.Equal("/login?ssoError=notConfigured", await keycloak.SignInAsync(app.NewClient(), "alice", "alice-password"));

        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings())).StatusCode);
        var anonymous = await app.NewClient().StartSessionAsync();
        Assert.True(anonymous.SignIn.SingleSignOn);
        Assert.True(anonymous.SignIn.Local);

        // Alice is in eqlio-admins: a new account, an administrator, and she lands where she wanted to go.
        var alice = app.NewClient();
        Assert.Equal("/projects?tab=1", await keycloak.SignInAsync(alice, "alice", "alice-password", "/api/auth/sso/start?redirect=%2Fprojects%3Ftab%3D1"));
        var aliceUser = (await alice.StartSessionAsync()).User!;
        Assert.Equal("alice@example.org", aliceUser.Email);
        Assert.Equal(UserRole.Admin, aliceUser.Role);
        Assert.False(aliceUser.HasPassword);
        Assert.Equal(HttpStatusCode.OK, (await alice.Http.GetAsync("/api/settings/mail")).StatusCode);
        // The session works for changes too: the request token was issued for her.
        Assert.Equal(HttpStatusCode.Created, (await alice.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.com" })).StatusCode);

        // Bob is in no mapped group: a viewer.
        var bob = app.NewClient();
        Assert.Equal("/", await keycloak.SignInAsync(bob, "bob", "bob-password"));
        Assert.Equal(UserRole.Viewer, (await bob.StartSessionAsync()).User!.Role);

        // The provider decides the role at every sign-in: without the admins mapping Alice is a viewer the next time.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings(roleMappings: [new { value = "eqlio-members", role = "member" }]))).StatusCode);
        var aliceAgain = app.NewClient();
        Assert.Equal("/", await keycloak.SignInAsync(aliceAgain, "alice", "alice-password"));
        Assert.Equal(UserRole.Viewer, (await aliceAgain.StartSessionAsync()).User!.Role);
        Assert.Equal(aliceUser.Id, (await aliceAgain.StartSessionAsync()).User!.Id);

        // Closed: only existing accounts. Allowed domains: only those domains.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings(signUp: "closed"))).StatusCode);
        Assert.Equal("/login?ssoError=noAccount", await keycloak.SignInAsync(app.NewClient(), "carol", "carol-password"));
        Assert.Equal("/", await keycloak.SignInAsync(app.NewClient(), "bob", "bob-password"));
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings(signUp: "allowedDomains", allowedDomains: ["example.org"]))).StatusCode);
        Assert.Equal("/login?ssoError=domainNotAllowed", await keycloak.SignInAsync(app.NewClient(), "carol", "carol-password"));

        // A disabled account stays out.
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/users/{aliceUser.Id}/disable", null)).StatusCode);
        Assert.Equal("/login?ssoError=disabled", await keycloak.SignInAsync(app.NewClient(), "alice", "alice-password"));

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", Json);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SingleSignOnUserCreated && e.TargetEmail == "alice@example.org" && e.Detail == "admin");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SingleSignOnUserCreated && e.TargetEmail == "bob@example.org" && e.Detail == "viewer");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SingleSignOnRoleChanged && e.TargetEmail == "alice@example.org" && e.Detail == "admin → viewer");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SingleSignOnChanged && e.ActorEmail == EqlioApp.AdminEmail);
    }

    [Fact]
    public async Task An_unverified_address_neither_links_to_an_existing_account_nor_creates_one()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        await AcceptAsync(app, await InviteAsync(owner, "victim@example.org", "admin"));
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings())).StatusCode);

        // Mallory's Keycloak account claims victim@example.org without having verified it.
        var mallory = app.NewClient();
        Assert.Equal("/login?ssoError=emailNotVerified", await keycloak.SignInAsync(mallory, "mallory", "mallory-password"));
        Assert.Null((await mallory.StartSessionAsync()).User);
        Assert.Equal(HttpStatusCode.Unauthorized, (await mallory.Http.GetAsync("/api/projects")).StatusCode);

        // An unverified address that has no account gets none either, even with sign-up open.
        Assert.Equal("/login?ssoError=emailNotVerified", await keycloak.SignInAsync(app.NewClient(), "dave", "dave-password"));

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<EqlioUser>>();
            var victim = await users.FindByEmailAsync("victim@example.org");
            Assert.Empty(await users.GetLoginsAsync(victim!));
            Assert.Null(await users.FindByEmailAsync("dave@example.org"));
        }

        // A verified address links: Erin's open invitation is accepted by signing in, with the invited role.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings(signUp: "closed", roleMappings: []))).StatusCode);
        await InviteAsync(owner, "erin@example.org", "member");
        var erin = app.NewClient();
        Assert.Equal("/", await keycloak.SignInAsync(erin, "erin", "erin-password"));
        var erinUser = (await erin.StartSessionAsync()).User!;
        Assert.Equal(UserRole.Member, erinUser.Role);
        var listed = await owner.Http.GetFromJsonAsync<List<UserDto>>("/api/users", Json);
        Assert.Equal(UserStatus.Active, listed!.Single(u => u.Email == "erin@example.org").Status);
    }

    [Fact]
    public async Task The_client_secret_is_stored_encrypted_and_never_returned()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        var update = await owner.PutAsync("/api/settings/sso", Settings(clientSecret: "a-very-secret-value"));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.DoesNotContain("a-very-secret-value", await update.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var read = await owner.Http.GetAsync("/api/settings/sso");
        var text = await read.Content.ReadAsStringAsync();
        Assert.DoesNotContain("a-very-secret-value", text, StringComparison.Ordinal);
        var dto = JsonSerializer.Deserialize<SingleSignOnSettingsDto>(text, Json)!;
        Assert.True(dto.HasClientSecret);
        Assert.False(dto.ClientSecretUnreadable);
        Assert.Equal("http://localhost/api/auth/sso/callback", dto.RedirectUri);
        Assert.Equal(keycloak.Issuer + "/.well-known/openid-configuration", dto.DiscoveryUrl);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var stored = await db.SingleSignOnSettings.AsNoTracking().SingleAsync();
            Assert.DoesNotContain("a-very-secret-value", stored.ClientSecretCipher!, StringComparison.Ordinal);
            var secrets = scope.ServiceProvider.GetRequiredService<SecretProtector>();
            Assert.Equal("a-very-secret-value", secrets.TryUnprotect(stored.ClientSecretCipher!, SecretProtector.SingleSignOnClientSecret));
            // A cipher made for another purpose does not open it.
            Assert.Null(secrets.TryUnprotect(stored.ClientSecretCipher!, SecretProtector.MailPassword));
            Assert.DoesNotContain(await db.SecurityEvents.Select(e => e.Detail).ToListAsync(), d => d != null && d.Contains("a-very-secret-value"));
        }

        // Left out, the secret stays; with another provider it must be entered again; empty removes it.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings(clientSecret: null))).StatusCode);
        Assert.True((await owner.Http.GetFromJsonAsync<SingleSignOnSettingsDto>("/api/settings/sso", Json))!.HasClientSecret);
        var moved = await owner.PutAsync("/api/settings/sso", new { enabled = true, discoveryUrl = "http://other.example/realms/x", clientId = "eqlio" });
        Assert.Equal(HttpStatusCode.BadRequest, moved.StatusCode);
        Assert.Contains("clientSecret", await moved.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings(clientSecret: ""))).StatusCode);
        Assert.False((await owner.Http.GetFromJsonAsync<SingleSignOnSettingsDto>("/api/settings/sso", Json))!.HasClientSecret);

        // The stored provider's document can be read.
        var test = await (await owner.PostAsync("/api/settings/sso/test", null)).Content.ReadFromJsonAsync<SingleSignOnTestDto>(Json);
        Assert.True(test!.Ok, test.Error);
        Assert.Equal(keycloak.Issuer, test.Issuer);

        // Only owners see or change the settings.
        var admin = await AcceptAsync(app, await InviteAsync(owner, "second-admin@example.org", "admin"));
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.Http.GetAsync("/api/settings/sso")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsync("/api/settings/sso", Settings())).StatusCode);
    }

    [Fact]
    public async Task Local_sign_in_turned_off_comes_back_with_the_documented_commands()
    {
        var database = postgres.NewDatabase();
        await using var app = new EqlioApp(database, new Dictionary<string, string?> { ["SingleSignOn:RequireHttps"] = "false" });
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", Settings())).StatusCode);

        // An owner who has not signed in through the provider cannot lock everyone out of password sign-in.
        var refused = await owner.PutAsync("/api/settings/sso", Settings(localSignInDisabled: true));
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("linkFirst", (await refused.Content.ReadFromJsonAsync<ErrorCodeDto>(Json))!.Code);

        // Signing in through Keycloak links the owner's account by its verified address; then it may.
        var linked = app.NewClient();
        Assert.Equal("/", await keycloak.SignInAsync(linked, "owner", "owner-password"));
        var ownerUser = (await linked.StartSessionAsync()).User!;
        Assert.Equal(UserRole.Owner, ownerUser.Role);
        Assert.True(ownerUser.HasPassword);
        Assert.Equal(HttpStatusCode.OK, (await linked.PutAsync("/api/settings/sso", Settings(localSignInDisabled: true))).StatusCode);

        var anonymous = app.NewClient();
        Assert.False((await anonymous.StartSessionAsync()).SignIn.Local);
        var login = await anonymous.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword);
        Assert.Equal(HttpStatusCode.Conflict, login.StatusCode);
        Assert.Contains("localSignInDisabled", await login.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Conflict, (await linked.PostAsync("/api/auth/password", new { currentPassword = EqlioApp.AdminPassword, newPassword = Password })).StatusCode);

        // An account made through the provider (Bob) has no password.
        var bob = app.NewClient();
        Assert.Equal("/", await keycloak.SignInAsync(bob, "bob", "bob-password"));

        // The provider is gone: the owner runs the commands from docs/single-sign-on.md on the server.
        var (code, output) = await RunApiAsync(app, database, "enable-local-sign-in");
        Assert.True(code == 0, output);
        var local = app.NewClient();
        Assert.True((await local.StartSessionAsync()).SignIn.Local);
        Assert.Equal(HttpStatusCode.OK, (await local.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);

        (code, output) = await RunApiAsync(app, database, "reset-password", "bob@example.org");
        Assert.True(code == 0, output);
        var password = output.Split('\n').Single(line => line.StartsWith("New password for bob@example.org: ", StringComparison.Ordinal))
            .Split(": ")[1].Trim();
        var bobLocal = app.NewClient();
        await bobLocal.StartSessionAsync();
        Assert.Equal(HttpStatusCode.OK, (await bobLocal.LoginAsync("bob@example.org", password)).StatusCode);

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", Json);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SingleSignOnLinked && e.TargetEmail == EqlioApp.AdminEmail);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.LocalSignInEnabledFromCommandLine);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.PasswordResetFromCommandLine && e.TargetEmail == "bob@example.org");
    }

    /// <summary>Runs the built API with arguments, as <c>dotnet Eqlio.Api.dll …</c> does in the container.</summary>
    private static async Task<(int Code, string Output)> RunApiAsync(EqlioApp app, string database, params string[] args)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = AppContext.BaseDirectory,
        };
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Eqlio.Api.dll"));
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        start.Environment["ConnectionStrings__Default"] = database;
        start.Environment["Secrets__KeysPath"] = Path.Combine(app.StoragePath, "keys");
        start.Environment["DOTNET_ENVIRONMENT"] = "Testing";
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";
        using var process = Process.Start(start)!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var error = process.StandardError.ReadToEndAsync(timeout.Token);
        await process.WaitForExitAsync(timeout.Token);
        return (process.ExitCode, await output + await error);
    }

    private static async Task<InvitationDto> InviteAsync(TestClient inviter, string email, string role)
    {
        var response = await inviter.PostAsync("/api/users", new { email, role });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<InvitationDto>(Json))!;
    }

    private static async Task<TestClient> AcceptAsync(EqlioApp app, InvitationDto invitation)
    {
        var client = app.NewClient();
        await client.StartSessionAsync();
        var secret = invitation.Link![(invitation.Link.IndexOf('#') + 1)..];
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/invitations/accept", new { token = secret, password = Password })).StatusCode);
        return client;
    }
}
