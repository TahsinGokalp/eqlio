using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Eqlio.Tests.Accounts;

[Collection(PostgresCollection.Name)]
public sealed partial class RoleTests(PostgresFixture postgres)
{
    private const string Password = "a long enough password";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    // Signing out and changing the password would end the session the sweep goes on with; they are tested below.
    private static readonly HashSet<string> NotSwept = ["POST /api/auth/logout", "POST /api/auth/password"];

    // Endpoints that take a form; a JSON body would not reach them.
    private static readonly HashSet<string> Multipart =
    [
        "POST /api/projects/{id:guid}/audits/{auditId:guid}/criteria/{criterion}/evidence",
        "POST /api/projects/{id:guid}/audits/{auditId:guid}/user-tests/{sessionId:long}/files",
        "POST /api/projects/{id:guid}/sign-language",
        "POST /api/projects/{id:guid}/audio-versions",
    ];

    [Fact]
    public async Task Every_endpoint_allows_exactly_the_roles_of_the_permission_table()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var clients = await RoleClientsAsync(app);

        var failures = new List<string>();
        foreach (var (method, route, minimum) in PermissionTable(app))
        {
            if (NotSwept.Contains($"{method} {route}"))
            {
                continue;
            }

            var path = RouteParameter().Replace(route, match => match.Groups["constraint"].Value switch
            {
                "guid" => Guid.NewGuid().ToString(),
                "long" or "int" => "987654",
                _ => "x",
            });

            var multipart = Multipart.Contains($"{method} {route}");
            foreach (var role in Enum.GetValues<UserRole>())
            {
                var body = method is "GET" or "HEAD" or "DELETE" ? null : new { };
                var response = multipart
                    ? await SendFormAsync(clients[role], path)
                    : await clients[role].SendAsync(new HttpMethod(method), path, body);
                var allowed = role >= minimum;
                if (allowed && response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
                {
                    failures.Add($"{role} got {(int)response.StatusCode} for {method} {route}");
                }
                else if (!allowed && response.StatusCode != HttpStatusCode.Forbidden)
                {
                    failures.Add($"{role} got {(int)response.StatusCode} instead of 403 for {method} {route}");
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public async Task The_permission_table_in_the_documentation_matches_the_endpoints()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var documented = File.ReadAllLines(Path.Combine(RepositoryRoot(), "docs", "roles.md"))
            .Select(line => DocumentedEndpoint().Match(line))
            .Where(match => match.Success)
            .Select(match => $"{match.Groups["method"].Value} {match.Groups["route"].Value} {match.Groups["role"].Value.ToLowerInvariant()}")
            .Order(StringComparer.Ordinal)
            .ToList();

        var actual = PermissionTable(app)
            .Select(entry => $"{entry.Method} {entry.Route} {entry.Minimum.ToString().ToLowerInvariant()}")
            .Order(StringComparer.Ordinal)
            .ToList();

        // Prints the rows to paste into the table when they differ.
        Assert.True(actual.SequenceEqual(documented), string.Join(Environment.NewLine, PermissionTable(app)
            .Select(entry => $"| `{entry.Method}` | `{entry.Route}` | {entry.Minimum} |")));
    }

    [Fact]
    public async Task Viewers_change_nothing_and_members_reach_no_settings_or_secrets()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var clients = await RoleClientsAsync(app);
        var owner = clients[UserRole.Owner];

        var project = await (await owner.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.com" }))
            .Content.ReadFromJsonAsync<JsonElement>(Json);
        var projectId = project.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/projects/{projectId}/authentication", new
        {
            basic = new { userName = "user", password = "secret" },
        })).StatusCode);

        foreach (var role in new[] { UserRole.Viewer, UserRole.Member })
        {
            var client = clients[role];
            Assert.Equal(HttpStatusCode.OK, (await client.Http.GetAsync($"/api/projects/{projectId}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.Http.GetAsync($"/api/projects/{projectId}/authentication")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.Http.GetAsync("/api/settings/mail")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.Http.GetAsync("/api/ai")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.Http.GetAsync($"/api/projects/{projectId}/webhooks")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.Http.GetAsync("/api/users")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync($"/api/projects/{projectId}", new { name = "Renamed", baseUrl = "https://example.com" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync("/api/appearance", new { palette = "teal" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.Http.GetAsync("/api/storage")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync("/api/storage/retention", new { keepScans = 1 })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"/api/projects/{projectId}/scans")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"/api/projects/{projectId}")).StatusCode);
        }

        // A viewer cannot start a scan, change an issue or open an audit; a member can.
        var viewer = clients[UserRole.Viewer];
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync($"/api/projects/{projectId}/scans", new { url = "https://example.com/" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync($"/api/projects/{projectId}/audits", new { name = "Audit" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.SendAsync(HttpMethod.Patch, "/api/issues/1", new { status = "fixed" })).StatusCode);

        var member = clients[UserRole.Member];
        Assert.Equal(HttpStatusCode.Created, (await member.PostAsync($"/api/projects/{projectId}/scans", new { url = "https://example.com/" })).StatusCode);

        // The viewer's session itself still works for their own account.
        Assert.Equal(HttpStatusCode.NoContent, (await viewer.PostAsync("/api/auth/password", new { currentPassword = Password, newPassword = "another long password" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await viewer.PostAsync("/api/auth/logout", null)).StatusCode);
    }

    [Fact]
    public async Task The_last_owner_cannot_be_demoted_disabled_or_deleted()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var clients = await RoleClientsAsync(app);
        var owner = clients[UserRole.Owner];
        var ownerId = (await owner.StartSessionAsync()).User!.Id;
        var adminId = (await clients[UserRole.Admin].StartSessionAsync()).User!.Id;

        var demoted = await owner.PutAsync($"/api/users/{ownerId}/role", new { role = "admin" });
        Assert.Equal(HttpStatusCode.Conflict, demoted.StatusCode);
        Assert.Equal("lastOwner", (await demoted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/users/{ownerId}/disable", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.DeleteAsync($"/api/users/{ownerId}")).StatusCode);

        // An invited owner who has not chosen a password yet does not count.
        var invited = await InviteAsync(owner, "pending-owner@example.org", "owner");
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsync($"/api/users/{ownerId}/role", new { role = "admin" })).StatusCode);

        // Administrators cannot change roles; owners can, and with a second owner the first may step down.
        Assert.Equal(HttpStatusCode.Forbidden, (await clients[UserRole.Admin].PutAsync($"/api/users/{adminId}/role", new { role = "owner" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/users/{adminId}/role", new { role = "owner" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/users/{ownerId}/role", new { role = "member" })).StatusCode);

        // Roles are read on every request: the former owner is a member at once.
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.Http.GetAsync("/api/users")).StatusCode);
        Assert.Equal("member", (await owner.Http.GetFromJsonAsync<JsonElement>("/api/session")).GetProperty("user").GetProperty("role").GetString());

        var newOwner = clients[UserRole.Admin];
        Assert.Equal(HttpStatusCode.Conflict, (await newOwner.PutAsync($"/api/users/{adminId}/role", new { role = "viewer" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await newOwner.DeleteAsync($"/api/users/{invited.User.Id}")).StatusCode);

        var events = await newOwner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", Json);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.RoleChanged && e.Detail == "owner → member" && e.TargetEmail == EqlioApp.AdminEmail);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.UserDeleted && e.TargetEmail == "pending-owner@example.org");
    }

    [Fact]
    public async Task A_viewers_token_cannot_write_and_no_token_does_more_than_its_user()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var clients = await RoleClientsAsync(app);
        var owner = clients[UserRole.Owner];
        var viewer = clients[UserRole.Viewer];
        var member = clients[UserRole.Member];

        Assert.Equal(HttpStatusCode.BadRequest, (await viewer.PostAsync("/api/tokens", new { name = "Write", scope = "readWrite" })).StatusCode);
        var viewerToken = await (await viewer.PostAsync("/api/tokens", new { name = "Read" })).Content.ReadFromJsonAsync<CreatedApiTokenDto>(Json);
        Assert.Equal(ApiTokenScope.Read, viewerToken!.Token.Scope);

        var memberToken = await (await member.PostAsync("/api/tokens", new { name = "Write", scope = "readWrite" })).Content.ReadFromJsonAsync<CreatedApiTokenDto>(Json);
        var project = await (await owner.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.com" })).Content.ReadFromJsonAsync<JsonElement>();
        var scans = $"/api/projects/{project.GetProperty("id").GetString()}/scans";

        var viewerApi = Bearer(app, viewerToken.Secret);
        Assert.Equal(HttpStatusCode.OK, (await viewerApi.GetAsync("/api/projects")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewerApi.PostAsJsonAsync(scans, new { url = "https://example.com/" })).StatusCode);

        var memberApi = Bearer(app, memberToken!.Secret);
        Assert.Equal(HttpStatusCode.Created, (await memberApi.PostAsJsonAsync(scans, new { url = "https://example.com/" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await memberApi.PostAsJsonAsync("/api/projects", new { name = "Other", baseUrl = "https://example.net" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await memberApi.GetAsync("/api/settings/mail")).StatusCode);

        // The member becomes a viewer: the same token can no longer write.
        var memberId = (await member.StartSessionAsync()).User!.Id;
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/users/{memberId}/role", new { role = "viewer" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await memberApi.PostAsJsonAsync(scans, new { url = "https://example.com/" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await memberApi.GetAsync("/api/projects")).StatusCode);
    }

    [Fact]
    public async Task A_disabled_user_loses_sessions_sign_in_and_tokens_at_once()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var clients = await RoleClientsAsync(app);
        var owner = clients[UserRole.Owner];
        var member = clients[UserRole.Member];
        var token = await (await member.PostAsync("/api/tokens", new { name = "Mine" })).Content.ReadFromJsonAsync<CreatedApiTokenDto>(Json);
        var memberId = (await member.StartSessionAsync()).User!.Id;

        var disabled = await owner.PostAsync($"/api/users/{memberId}/disable", null);
        Assert.Equal(HttpStatusCode.OK, disabled.StatusCode);
        Assert.Equal(UserStatus.Disabled, (await disabled.Content.ReadFromJsonAsync<UserDto>(Json))!.Status);

        Assert.Equal(HttpStatusCode.Unauthorized, (await member.Http.GetAsync("/api/projects")).StatusCode);
        Assert.Null((await member.StartSessionAsync()).User);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Bearer(app, token!.Secret).GetAsync("/api/projects")).StatusCode);

        var again = app.NewClient();
        await again.StartSessionAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await again.LoginAsync("member@example.org", Password)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/users/{memberId}/enable", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await again.LoginAsync("member@example.org", Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Bearer(app, token.Secret).GetAsync("/api/projects")).StatusCode);
    }

    [Fact]
    public async Task Invitations_are_single_use_and_administrators_cannot_invite_owners()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();
        var admin = await AcceptAsync(app, await InviteAsync(owner, "admin@example.net", "admin"));

        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsync("/api/users", new { email = "boss@example.net", role = "owner" })).StatusCode);
        var invitation = await InviteAsync(admin, "viewer@example.net", "viewer");
        Assert.False(invitation.Mailed);
        Assert.Equal(UserStatus.Invited, invitation.User.Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/users", new { email = "viewer@example.net", role = "viewer" })).StatusCode);

        // An invited user cannot sign in before choosing a password.
        var signIn = app.NewClient();
        await signIn.StartSessionAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await signIn.LoginAsync("viewer@example.net", string.Empty)).StatusCode);

        var secret = invitation.Link![(invitation.Link.IndexOf('#') + 1)..];
        var anonymous = app.NewClient();
        await anonymous.StartSessionAsync();
        var lookup = await (await anonymous.PostAsync("/api/invitations/lookup", new { token = secret })).Content.ReadFromJsonAsync<InvitationLookupDto>(Json);
        Assert.Equal(new InvitationLookupDto("viewer@example.net", UserRole.Viewer), lookup);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.PostAsync("/api/invitations/accept", new { token = secret, password = "short" })).StatusCode);

        var viewer = await AcceptAsync(app, invitation);
        Assert.Equal("viewer", (await viewer.Http.GetFromJsonAsync<JsonElement>("/api/session")).GetProperty("user").GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.PostAsync("/api/invitations/accept", new { token = secret, password = Password })).StatusCode);

        // A renewed invitation replaces the old link.
        var second = await InviteAsync(owner, "late@example.net", "member");
        var renewed = await (await owner.PostAsync($"/api/users/{second.User.Id}/invitation", null)).Content.ReadFromJsonAsync<InvitationDto>(Json);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.PostAsync("/api/invitations/lookup", new { token = second.Link![(second.Link.IndexOf('#') + 1)..] })).StatusCode);
        await AcceptAsync(app, renewed!);

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", Json);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.UserInvited && e.ActorEmail == "admin@example.net" && e.TargetEmail == "viewer@example.net" && e.Detail == "viewer");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.InvitationAccepted && e.TargetEmail == "late@example.net");
    }

    [Fact]
    public async Task Changes_to_stored_secrets_are_recorded_without_the_secrets()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var owner = await app.AdminClientAsync();

        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/mail", new
        {
            host = "mail.example.org", port = 587, userName = "eqlio", password = "mail-password-123", fromAddress = "eqlio@example.org",
        })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync("/api/settings/mail")).StatusCode);

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", Json);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.MailSettingsChanged && e.Detail == "mail.example.org (password changed)" && e.ActorEmail == EqlioApp.AdminEmail);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.MailSettingsDeleted);
        Assert.DoesNotContain(events!, e => e.Detail?.Contains("mail-password", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task Accounts_from_before_roles_become_owners()
    {
        var options = new DbContextOptionsBuilder<EqlioDbContext>().UseNpgsql(postgres.NewDatabase()).Options;
        await using var db = new EqlioDbContext(options);
        var migrator = db.GetService<IMigrator>();
        var migrations = db.Database.GetMigrations().ToList();
        await migrator.MigrateAsync(migrations[migrations.FindIndex(m => m.EndsWith("_UserRoles", StringComparison.Ordinal)) - 1]);

        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "AspNetUsers" ("Id", "CreatedAt", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "EmailConfirmed",
              "PasswordHash", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
            VALUES ('0193b0e0-0000-7000-8000-000000000001', '2026-11-01T10:00:00Z', 'a@example.org', 'A@EXAMPLE.ORG', 'a@example.org',
              'A@EXAMPLE.ORG', false, 'hash', false, false, true, 0);
            """);
        await migrator.MigrateAsync();

        var user = await db.Users.SingleAsync();
        Assert.Equal(UserRole.Owner, user.Role);
        Assert.Null(user.DisabledAt);
    }

    /// <summary>Every endpoint that needs a signed-in user, with the lowest role it is open to.</summary>
    private static List<(string Method, string Route, UserRole Minimum)> PermissionTable(EqlioApp app) =>
        app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true
                && endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null
                && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null
                && endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is not null)
            .SelectMany(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods
                .Select(method => (method, Normalize(endpoint.RoutePattern.RawText!), Roles.Minimum(endpoint, method))))
            .Distinct()
            .OrderBy(entry => entry.Item2, StringComparer.Ordinal)
            .ThenBy(entry => entry.method, StringComparer.Ordinal)
            .ToList();

    private static string Normalize(string route) => route.Length > 4 && route.EndsWith('/') ? route[..^1] : route;

    private static async Task<Dictionary<UserRole, TestClient>> RoleClientsAsync(EqlioApp app)
    {
        var owner = await app.AdminClientAsync();
        return new Dictionary<UserRole, TestClient>
        {
            [UserRole.Owner] = owner,
            [UserRole.Admin] = await AcceptAsync(app, await InviteAsync(owner, "second-admin@example.org", "admin")),
            [UserRole.Member] = await AcceptAsync(app, await InviteAsync(owner, "member@example.org", "member")),
            [UserRole.Viewer] = await AcceptAsync(app, await InviteAsync(owner, "viewer@example.org", "viewer")),
        };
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
        var response = await client.PostAsync("/api/invitations/accept", new { token = secret, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static Task<HttpResponseMessage> SendFormAsync(TestClient client, string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new MultipartFormDataContent { { new StringContent("https://example.com/"), "url" } },
        };
        request.Headers.Add(AccountServices.AntiforgeryHeaderName, client.Cookie(AccountServices.RequestTokenCookieName));
        return client.Http.SendAsync(request);
    }

    private static HttpClient Bearer(EqlioApp app, string secret)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        return client;
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Eqlio.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found.");
    }

    [GeneratedRegex(@"\{\*?\w+(?::(?<constraint>\w+))?\}")]
    private static partial Regex RouteParameter();

    /// <summary>A row of the permission table: <c>| `GET` | `/api/…` | Viewer |</c>.</summary>
    [GeneratedRegex(@"^\|\s*`(?<method>[A-Z]+)`\s*\|\s*`(?<route>/api[^`]*)`\s*\|\s*(?<role>Viewer|Member|Admin|Owner)\s*\|")]
    private static partial Regex DocumentedEndpoint();
}
