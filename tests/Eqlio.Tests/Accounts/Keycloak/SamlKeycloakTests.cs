using System.Net;
using System.Net.Http.Json;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;

namespace Eqlio.Tests.Accounts.Keycloak;

/// <summary>SAML 2.0 sign-in against a real Keycloak, through its own sign-in form and HTTP-POST binding page.</summary>
[Collection(KeycloakCollection.Name)]
public sealed class SamlKeycloakTests(KeycloakFixture keycloak, PostgresFixture postgres)
{
    private object Settings(string signUp = "open") => new
    {
        enabled = true,
        metadataUrl = keycloak.SamlMetadataUrl,
        emailAttribute = "email",
        roleAttribute = "groups",
        trustEmail = true,
        signUp,
        roleMappings = new object[]
        {
            new { value = "eqlio-admins", role = "admin" },
            new { value = "eqlio-members", role = "member" },
        },
    };

    [Fact]
    public async Task Signs_in_through_keycloak_next_to_openid_connect()
    {
        await using var app = new EqlioApp(postgres.NewDatabase(), new Dictionary<string, string?> { ["SingleSignOn:RequireHttps"] = "false" });
        var owner = await app.AdminClientAsync();

        // The metadata is read from Keycloak's address.
        var saved = await owner.PutAsync("/api/settings/saml", Settings());
        Assert.True(saved.StatusCode == HttpStatusCode.OK, await saved.Content.ReadAsStringAsync());
        var dto = (await saved.Content.ReadFromJsonAsync<SamlSettingsDto>(TestClient.JsonOptions))!;
        Assert.Equal(keycloak.Issuer, dto.IdpEntityId);
        Assert.Equal(keycloak.SamlMetadataUrl, dto.MetadataUrl);
        Assert.NotEmpty(dto.Certificates);

        // OpenID Connect is on at the same time; both are offered.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/sso", new
        {
            enabled = true,
            discoveryUrl = keycloak.Issuer,
            clientId = KeycloakFixture.ClientId,
            clientSecret = KeycloakFixture.ClientSecret,
            signUp = "open",
        })).StatusCode);
        var methods = (await app.NewClient().StartSessionAsync()).SignIn;
        Assert.True(methods.Saml);
        Assert.True(methods.SingleSignOn);

        // Alice is in eqlio-admins: a new administrator, where she wanted to go.
        var alice = app.NewClient();
        Assert.Equal("/projects", await keycloak.SamlSignInAsync(alice, "alice", "alice-password", "/api/auth/saml/start?redirect=%2Fprojects"));
        var aliceUser = (await alice.StartSessionAsync()).User!;
        Assert.Equal("alice@example.org", aliceUser.Email);
        Assert.Equal(UserRole.Admin, aliceUser.Role);

        // Erin is in eqlio-members; Bob in no mapped group.
        var erin = app.NewClient();
        Assert.Equal("/", await keycloak.SamlSignInAsync(erin, "erin", "erin-password"));
        Assert.Equal(UserRole.Member, (await erin.StartSessionAsync()).User!.Role);
        var bob = app.NewClient();
        Assert.Equal("/", await keycloak.SamlSignInAsync(bob, "bob", "bob-password"));
        Assert.Equal(UserRole.Viewer, (await bob.StartSessionAsync()).User!.Role);

        // The same Keycloak user signing in through OpenID Connect too gets the same account, linked by the address.
        var aliceOidc = app.NewClient();
        Assert.Equal("/", await keycloak.SignInAsync(aliceOidc, "alice", "alice-password"));
        Assert.Equal(aliceUser.Id, (await aliceOidc.StartSessionAsync()).User!.Id);

        // Closed: only existing accounts.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/saml", Settings(signUp: "closed"))).StatusCode);
        Assert.Equal("/login?ssoError=noAccount", await keycloak.SamlSignInAsync(app.NewClient(), "carol", "carol-password"));
        Assert.Equal("/", await keycloak.SamlSignInAsync(app.NewClient(), "alice", "alice-password"));

        // Reading the metadata again keeps the provider.
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync("/api/settings/saml/refresh", null)).StatusCode);

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", TestClient.JsonOptions);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SingleSignOnUserCreated && e.TargetEmail == "alice@example.org" && e.Detail == "admin");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SignedIn && e.TargetEmail == "erin@example.org" && e.Detail == "SAML");
    }
}
