using System.Net;
using System.Net.Http.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Novell.Directory.Ldap;

namespace Eqlio.Tests.Accounts.Ldap;

/// <summary>Signing in with directory accounts against a real OpenLDAP server, over LDAPS and StartTLS.</summary>
[Collection(OpenLdapCollection.Name)]
public sealed class LdapTests(OpenLdapFixture ldap, PostgresFixture postgres)
{
    private const string AdminsGroup = "cn=eqlio-admins,ou=groups,dc=example,dc=org";
    private const string WebGroup = "cn=web-team,ou=groups,dc=example,dc=org";
    private const string UserFilter = "(&(objectClass=inetOrgPerson)(uid={username})(!(employeeType=disabled)))";

    private EqlioApp NewApp(IDictionary<string, string?>? settings = null) => new(postgres.NewDatabase(), settings);

    private Dictionary<string, object?> Settings(
        string security = "ldaps",
        bool verifyCertificate = true,
        bool trustCa = true,
        string groupSource = "attribute",
        string signUp = "open",
        object[]? roleMappings = null,
        bool localSignInDisabled = false,
        string? bindPassword = OpenLdapFixture.ServicePassword) => new()
    {
        ["enabled"] = true,
        ["host"] = ldap.Host,
        ["port"] = security == "ldaps" ? ldap.LdapsPort : ldap.LdapPort,
        ["security"] = security,
        ["verifyCertificate"] = verifyCertificate,
        ["trustedCertificate"] = trustCa ? ldap.CaCertificate : null,
        ["bindDn"] = OpenLdapFixture.ServiceDn,
        ["bindPassword"] = bindPassword,
        ["searchBase"] = "ou=people," + OpenLdapFixture.BaseDn,
        ["userFilter"] = UserFilter,
        ["emailAttribute"] = "mail",
        ["nameAttribute"] = "cn",
        ["groupSource"] = groupSource,
        ["groupAttribute"] = "memberOf",
        ["groupSearchBase"] = "ou=groups," + OpenLdapFixture.BaseDn,
        ["groupFilter"] = "(&(objectClass=groupOfUniqueNames)(uniqueMember={dn}))",
        ["signUp"] = signUp,
        ["allowedDomains"] = Array.Empty<string>(),
        ["roleMappings"] = roleMappings ?? [new { value = "eqlio-admins", role = "admin" }],
        ["localSignInDisabled"] = localSignInDisabled,
    };

    private static async Task<HttpResponseMessage> SignInAsync(TestClient client, string userName, string password)
    {
        await client.StartSessionAsync();
        return await client.PostAsync("/api/auth/ldap/login", new { userName, password });
    }

    private static async Task<List<SecurityEventDto>> EventsAsync(TestClient owner) =>
        (await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", TestClient.JsonOptions))!;

    [Fact]
    public async Task Signs_in_maps_groups_to_roles_and_teams_and_reads_them_again_at_every_sign_in()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        Assert.False((await app.NewClient().StartSessionAsync()).SignIn.Ldap);
        Assert.Equal(HttpStatusCode.Conflict, (await SignInAsync(app.NewClient(), "ada", "ada-password-1")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings())).StatusCode);
        Assert.True((await app.NewClient().StartSessionAsync()).SignIn.Ldap);
        var team = await owner.PostAsync("/api/teams", new { name = "Web", singleSignOnGroup = WebGroup, singleSignOnRole = "manager" });
        Assert.Equal(HttpStatusCode.Created, team.StatusCode);
        var teamId = (await team.Content.ReadFromJsonAsync<Eqlio.Api.Teams.TeamDto>(TestClient.JsonOptions))!.Id;

        // Ada is in eqlio-admins (mapped by its common name) and web-team (a team's group, by its DN).
        var ada = app.NewClient();
        var signedIn = await SignInAsync(ada, "ada", "ada-password-1");
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
        var adaUser = (await ada.StartSessionAsync()).User!;
        Assert.Equal("ada@example.org", adaUser.Email);
        Assert.Equal(UserRole.Admin, adaUser.Role);
        Assert.False(adaUser.HasPassword);
        Assert.Equal(HttpStatusCode.Created, (await ada.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.com" })).StatusCode);
        var member = Assert.Single((await TeamAsync(owner, teamId)).Members);
        Assert.Equal(adaUser.Id, member.UserId);
        Assert.True(member.FromSingleSignOn);

        // Bob is in no mapped group: a viewer.
        var bob = app.NewClient();
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(bob, "bob", "bob-password-2")).StatusCode);
        Assert.Equal(UserRole.Viewer, (await bob.StartSessionAsync()).User!.Role);

        // Out of both groups in the directory: the next sign-in takes the role and the team membership away.
        try
        {
            await ldap.ModifyAsync(AdminsGroup, new LdapModification(LdapModification.Delete, new LdapAttribute("uniqueMember", "uid=ada,ou=people,dc=example,dc=org")));
            await ldap.ModifyAsync(WebGroup, new LdapModification(LdapModification.Delete, new LdapAttribute("uniqueMember", "uid=ada,ou=people,dc=example,dc=org")));
            var again = app.NewClient();
            Assert.Equal(HttpStatusCode.OK, (await SignInAsync(again, "ADA", "ada-password-1")).StatusCode);
            var adaAgain = (await again.StartSessionAsync()).User!;
            Assert.Equal(adaUser.Id, adaAgain.Id);
            Assert.Equal(UserRole.Viewer, adaAgain.Role);
            Assert.Empty((await TeamAsync(owner, teamId)).Members);
        }
        finally
        {
            await ldap.RestoreAsync(AdminsGroup, new LdapModification(LdapModification.Add, new LdapAttribute("uniqueMember", "uid=ada,ou=people,dc=example,dc=org")));
            await ldap.RestoreAsync(WebGroup, new LdapModification(LdapModification.Add, new LdapAttribute("uniqueMember", "uid=ada,ou=people,dc=example,dc=org")));
        }

        var events = await EventsAsync(owner);
        Assert.Contains(events, e => e.Kind == SecurityEventKind.SignedIn && e.Detail == "LDAP" && e.TargetEmail == "ada@example.org");
        Assert.Contains(events, e => e.Kind == SecurityEventKind.SingleSignOnRoleChanged && e.Detail == "admin → viewer");
        Assert.Contains(events, e => e.Kind == SecurityEventKind.TeamMembershipChanged && e.Detail == "Web: manager → —");
    }

    [Fact]
    public async Task Group_search_escapes_the_users_dn_and_works_over_starttls()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings(security: "startTls", groupSource: "search"))).StatusCode);

        // Sam's DN has parentheses, which would break the group filter unless escaped.
        var sam = app.NewClient();
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(sam, "sam", "sam-password-4")).StatusCode);
        Assert.Equal(UserRole.Admin, (await sam.StartSessionAsync()).User!.Role);

        var test = await owner.PostAsync("/api/settings/ldap/test-user", new { userName = "sam" });
        var result = (await test.Content.ReadFromJsonAsync<LdapUserTestDto>(TestClient.JsonOptions))!;
        Assert.True(result.Found);
        Assert.False(result.PasswordChecked);
        Assert.Equal("cn=Sam (Ops),ou=people,dc=example,dc=org", result.Dn);
        Assert.Equal("Sam (Ops)", result.Name);
        Assert.Contains(AdminsGroup, result.Groups);
        Assert.Contains("eqlio-admins", result.Groups);
        Assert.Equal(UserRole.Admin, result.Role);
    }

    [Fact]
    public async Task Filter_injection_empty_and_wrong_passwords_are_refused()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings())).StatusCode);

        // Unescaped, "ad*" would find Ada alone and her password would sign in; "*)(uid=*" would widen the filter.
        foreach (var userName in new[] { "ad*", "*", "ada)(uid=*", "*)(|(uid=*", "ada\\", "ada)" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient($"10.0.0.{userName.Length}"), userName, "ada-password-1")).StatusCode);
        }

        // An empty password is never sent to the directory, where it would be an anonymous bind.
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient("10.0.1.1"), "ada", "")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient("10.0.1.2"), "ada", "wrong")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient("10.0.1.3"), "nobody", "ada-password-1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient("10.0.1.4"), "", "ada-password-1")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(app.NewClient("10.0.1.5"), "ada", "ada-password-1")).StatusCode);

        var events = await EventsAsync(owner);
        Assert.Contains(events, e => e.Kind == SecurityEventKind.SignInFailed && e.Detail == "LDAP: empty password");
        Assert.Contains(events, e => e.Kind == SecurityEventKind.SignInFailed && e.Detail == "LDAP: wrong user name or password");
        Assert.DoesNotContain(events, e => e.Detail?.Contains("ada-password-1", StringComparison.Ordinal) ?? false);
    }

    [Fact]
    public async Task Users_turned_off_in_the_directory_cannot_sign_in()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings())).StatusCode);

        // The user filter leaves out turned off entries (in Active Directory: the userAccountControl bit).
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient(), "carol", "carol-password-3")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(app.NewClient(), "bob", "bob-password-2")).StatusCode);
        try
        {
            await ldap.ModifyAsync("uid=bob,ou=people,dc=example,dc=org", new LdapModification(LdapModification.Add, new LdapAttribute("employeeType", "disabled")));
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient(), "bob", "bob-password-2")).StatusCode);
        }
        finally
        {
            await ldap.RestoreAsync("uid=bob,ou=people,dc=example,dc=org", new LdapModification(LdapModification.Delete, new LdapAttribute("employeeType", "disabled")));
        }

        // An account turned off in Eqlio stays off, whatever the directory says.
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            await db.Users.Where(u => u.Email == "bob@example.org").ExecuteUpdateAsync(set => set.SetProperty(u => u.DisabledAt, DateTimeOffset.UtcNow));
        }

        var refused = await SignInAsync(app.NewClient(), "bob", "bob-password-2");
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.Contains("\"disabled\"", await refused.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Failed_passwords_lock_the_user_name_like_a_password_sign_in()
    {
        await using var app = NewApp(new Dictionary<string, string?> { ["Accounts:MaxFailedAttempts"] = "3", ["Accounts:AccountLockoutAttempts"] = "5" });
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings())).StatusCode);

        var attacker = app.NewClient("192.0.2.10");
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(attacker, "bob", $"guess-{i}")).StatusCode);
        }

        // Locked from this address, even with the right password; another address still signs in.
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(attacker, "bob", "bob-password-2")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(app.NewClient("192.0.2.20"), "bob", "bob-password-2")).StatusCode);

        // Many failures from many addresses lock the user name everywhere.
        for (var i = 0; i < 5; i++)
        {
            await SignInAsync(app.NewClient($"198.51.100.{i + 1}"), "Bob", $"guess-{i}");
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient("192.0.2.30"), "bob", "bob-password-2")).StatusCode);
        Assert.Contains(await EventsAsync(owner), e => e.Kind == SecurityEventKind.SignInFailed && e.Detail == "LDAP: too many attempts");

        // The sign-in endpoint shares the per-address request limit of the other sign-in endpoints.
        var flood = app.NewClient("192.0.2.40");
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 12; i++)
        {
            statuses.Add((await flood.PostAsync("/api/auth/ldap/login", new { userName = "x" + i, password = "y" })).StatusCode);
        }

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
    }

    [Fact]
    public async Task The_service_account_password_is_encrypted_and_never_sent_back_or_logged()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();

        // Without a password the service account would bind anonymously.
        var missing = await owner.PutAsync("/api/settings/ldap", Settings(bindPassword: null));
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Contains("bindPassword", await missing.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var saved = await owner.PutAsync("/api/settings/ldap", Settings());
        var body = await saved.Content.ReadAsStringAsync();
        Assert.DoesNotContain(OpenLdapFixture.ServicePassword, body, StringComparison.Ordinal);
        var dto = (await saved.Content.ReadFromJsonAsync<LdapSettingsDto>(TestClient.JsonOptions))!;
        Assert.True(dto.HasBindPassword);
        Assert.False(dto.BindPasswordUnreadable);
        Assert.DoesNotContain(OpenLdapFixture.ServicePassword, await owner.Http.GetStringAsync("/api/settings/ldap"), StringComparison.Ordinal);

        // Left out, the stored password stays.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings(bindPassword: null))).StatusCode);
        await AssertConnectsAsync(owner);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            var stored = await db.LdapSettings.AsNoTracking().SingleAsync();
            Assert.NotNull(stored.BindPasswordCipher);
            Assert.DoesNotContain(OpenLdapFixture.ServicePassword, stored.BindPasswordCipher, StringComparison.Ordinal);
        }

        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(app.NewClient(), "ada", "ada-password-1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app.NewClient(), "ada", "wrong-password-x")).StatusCode);

        var events = await owner.Http.GetStringAsync("/api/security-events");
        Assert.Contains("service account password changed", events, StringComparison.Ordinal);
        foreach (var secret in new[] { OpenLdapFixture.ServicePassword, "ada-password-1", "wrong-password-x" })
        {
            Assert.DoesNotContain(secret, events, StringComparison.Ordinal);
            Assert.DoesNotContain(app.Logs, line => line.Contains(secret, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task The_certificate_is_checked_unless_turned_off_and_the_test_buttons_say_why()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();

        // The server's certificate comes from its own CA: not trusted until that CA is given.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings(trustCa: false))).StatusCode);
        var untrusted = (await (await owner.PostAsync("/api/settings/ldap/test", null)).Content.ReadFromJsonAsync<LdapTestDto>(TestClient.JsonOptions))!;
        Assert.False(untrusted.Ok);
        Assert.NotNull(untrusted.Error);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await SignInAsync(app.NewClient(), "ada", "ada-password-1")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings(trustCa: false, verifyCertificate: false))).StatusCode);
        await AssertConnectsAsync(owner);
        Assert.Contains("certificate check turned off", await owner.Http.GetStringAsync("/api/security-events"), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings())).StatusCode);
        await AssertConnectsAsync(owner);

        async Task<LdapUserTestDto> TestUserAsync(object body) =>
            (await (await owner.PostAsync("/api/settings/ldap/test-user", body)).Content.ReadFromJsonAsync<LdapUserTestDto>(TestClient.JsonOptions))!;

        var ada = await TestUserAsync(new { userName = "ada", password = "ada-password-1" });
        Assert.True(ada.Found);
        Assert.True(ada.PasswordChecked);
        Assert.Equal("ada@example.org", ada.Email);
        Assert.Equal(UserRole.Admin, ada.Role);
        Assert.Equal("wrongPassword", (await TestUserAsync(new { userName = "ada", password = "nope" })).Failure);
        Assert.Equal("notFound", (await TestUserAsync(new { userName = "carol" })).Failure);

        // A wrong service password is a directory problem, not a user's.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings(bindPassword: "not-the-password"))).StatusCode);
        var refused = (await (await owner.PostAsync("/api/settings/ldap/test", null)).Content.ReadFromJsonAsync<LdapTestDto>(TestClient.JsonOptions))!;
        Assert.False(refused.Ok);
        Assert.Contains("service account", refused.Error, StringComparison.Ordinal);
        Assert.Equal("directory", (await TestUserAsync(new { userName = "ada" })).Failure);
    }

    [Fact]
    public async Task Password_sign_in_goes_off_only_for_an_owner_linked_to_the_directory()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings(signUp: "closed"))).StatusCode);

        var linkFirst = await owner.PutAsync("/api/settings/ldap", Settings(signUp: "closed", localSignInDisabled: true));
        Assert.Equal(HttpStatusCode.Conflict, linkFirst.StatusCode);
        Assert.Contains("linkFirst", await linkFirst.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // Closed: Bob has no account. The owner's directory entry carries the owner's address, so it links.
        var bob = await SignInAsync(app.NewClient(), "bob", "bob-password-2");
        Assert.Equal(HttpStatusCode.Forbidden, bob.StatusCode);
        Assert.Contains("noAccount", await bob.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        var root = app.NewClient();
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(root, "root", "root-password-5")).StatusCode);
        Assert.Equal(UserRole.Owner, (await root.StartSessionAsync()).User!.Role);

        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/ldap", Settings(signUp: "closed", localSignInDisabled: true))).StatusCode);
        var session = await app.NewClient().StartSessionAsync();
        Assert.False(session.SignIn.Local);
        Assert.True(session.SignIn.Ldap);
        var password = app.NewClient();
        await password.StartSessionAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await password.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(app.NewClient(), "root", "root-password-5")).StatusCode);

        // Removing the directory leaves password sign-in to the other settings.
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync("/api/settings/ldap")).StatusCode);
        Assert.True((await app.NewClient().StartSessionAsync()).SignIn.Local);
    }

    [Fact]
    public async Task Settings_are_checked()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();

        async Task<string> ErrorsAsync(Action<Dictionary<string, object?>> change)
        {
            var settings = Settings();
            change(settings);
            var response = await owner.PutAsync("/api/settings/ldap", settings);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            return await response.Content.ReadAsStringAsync();
        }

        Assert.Contains("\"host\"", await ErrorsAsync(s => s["host"] = "ldap://example.org"));
        Assert.Contains("\"port\"", await ErrorsAsync(s => s["port"] = 70000));
        Assert.Contains("\"security\"", await ErrorsAsync(s => s["security"] = "ssl"));
        Assert.Contains("\"userFilter\"", await ErrorsAsync(s => s["userFilter"] = "(uid=ada)"));
        Assert.Contains("\"userFilter\"", await ErrorsAsync(s => s["userFilter"] = "(uid={username}))(x=y"));
        Assert.Contains("\"groupFilter\"", await ErrorsAsync(s => { s["groupSource"] = "search"; s["groupFilter"] = "(objectClass=group)"; }));
        Assert.Contains("\"groupSource\"", await ErrorsAsync(s => s["groupSource"] = "none"));
        Assert.Contains("\"emailAttribute\"", await ErrorsAsync(s => s["emailAttribute"] = "mail)(x"));
        Assert.Contains("\"trustedCertificate\"", await ErrorsAsync(s => s["trustedCertificate"] = "not a certificate"));
        Assert.Contains("\"searchBase\"", await ErrorsAsync(s => s["searchBase"] = " "));

        // Only owners see or change the directory.
        var member = await AddUserAsync(app, owner, "member");
        Assert.Equal(HttpStatusCode.Forbidden, (await member.Http.GetAsync("/api/settings/ldap")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PostAsync("/api/settings/ldap/test-user", new { userName = "ada" })).StatusCode);
    }

    private static async Task AssertConnectsAsync(TestClient owner)
    {
        var result = (await (await owner.PostAsync("/api/settings/ldap/test", null)).Content.ReadFromJsonAsync<LdapTestDto>(TestClient.JsonOptions))!;
        Assert.True(result.Ok, result.Error);
    }

    private static async Task<TestClient> AddUserAsync(EqlioApp app, TestClient owner, string role)
    {
        var email = $"{role}-{Guid.NewGuid():N}@example.org";
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<EqlioUser>>();
            var user = new EqlioUser { Id = Guid.CreateVersion7(), UserName = email, Email = email, CreatedAt = DateTimeOffset.UtcNow, Role = UserRole.Member };
            Assert.True((await users.CreateAsync(user, EqlioApp.AdminPassword)).Succeeded);
        }

        var client = app.NewClient();
        await client.StartSessionAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(email, EqlioApp.AdminPassword)).StatusCode);
        return client;
    }

    private static async Task<Eqlio.Api.Teams.TeamDto> TeamAsync(TestClient owner, Guid id) =>
        (await owner.Http.GetFromJsonAsync<List<Eqlio.Api.Teams.TeamDto>>("/api/teams", TestClient.JsonOptions))!.Single(t => t.Id == id);
}
