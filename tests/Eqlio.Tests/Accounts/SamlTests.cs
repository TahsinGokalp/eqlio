using System.Net;
using System.Net.Http.Json;
using System.Xml;
using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Eqlio.Tests.Accounts.FakeSamlIdp;

namespace Eqlio.Tests.Accounts;

/// <summary>SAML 2.0 sign-in against a provider in the test that signs (or does not sign) its own responses.</summary>
[Collection(PostgresCollection.Name)]
public sealed class SamlTests(PostgresFixture postgres) : IDisposable
{
    private readonly FakeSamlIdp idp = new();

    public void Dispose() => idp.Dispose();

    private EqlioApp NewApp() => new(postgres.NewDatabase(), new Dictionary<string, string?> { ["SingleSignOn:RequireHttps"] = "false" });

    private object Settings(
        string signUp = "open",
        bool trustEmail = true,
        bool localSignInDisabled = false,
        string? metadataXml = null,
        object[]? roleMappings = null) => new
    {
        enabled = true,
        metadataXml = metadataXml ?? idp.Metadata(),
        emailAttribute = "email",
        roleAttribute = "groups",
        trustEmail,
        signUp,
        allowedDomains = Array.Empty<string>(),
        roleMappings = roleMappings ?? new object[] { new { value = "admins", role = "admin" }, new { value = "members", role = "member" } },
        localSignInDisabled,
    };

    private static async Task<string> StartAsync(TestClient client, string path = "/api/auth/saml/start")
    {
        var start = await client.Http.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var location = start.Headers.Location!;
        Assert.StartsWith(SsoUrl + "?", location.OriginalString, StringComparison.Ordinal);
        Assert.NotNull(client.Cookie(SamlEndpoints.FlowCookieName, SamlProvider.AcsPath));
        return RequestId(location);
    }

    private static async Task<string> PostAsync(TestClient client, string samlResponse)
    {
        var response = await client.Http.PostAsync(SamlProvider.AcsPath, new FormUrlEncodedContent(new Dictionary<string, string> { ["SAMLResponse"] = samlResponse }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.Location!.OriginalString;
    }

    private async Task<string> SignInAsync(TestClient client, Func<string, ResponseOptions> options)
    {
        var requestId = await StartAsync(client);
        return await PostAsync(client, idp.Response(options(requestId)));
    }

    [Fact]
    public async Task Signs_in_creates_accounts_and_maps_groups_to_roles()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();

        Assert.False((await app.NewClient().StartSessionAsync()).SignIn.Saml);
        Assert.Equal("/login?ssoError=notConfigured", (await app.NewClient().Http.GetAsync("/api/auth/saml/start")).Headers.Location!.OriginalString);

        var saved = await owner.PutAsync("/api/settings/saml", Settings());
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var dto = (await saved.Content.ReadFromJsonAsync<SamlSettingsDto>(TestClient.JsonOptions))!;
        Assert.Equal(EntityId, dto.IdpEntityId);
        Assert.Equal(SsoUrl, dto.SingleSignOnUrl);
        Assert.Equal(SpEntityId, dto.ServiceProviderEntityId);
        Assert.Equal(AcsUrl, dto.AcsUrl);
        Assert.Equal(idp.Certificate.Thumbprint, Assert.Single(dto.Certificates).Thumbprint);
        Assert.True((await app.NewClient().StartSessionAsync()).SignIn.Saml);

        // Eqlio's metadata names its entity ID and the address responses are posted to.
        var metadata = await app.NewClient().Http.GetAsync(SamlProvider.MetadataPath);
        Assert.Equal("application/samlmetadata+xml", metadata.Content.Headers.ContentType!.MediaType);
        var document = new XmlDocument();
        document.LoadXml(await metadata.Content.ReadAsStringAsync());
        Assert.Equal(SpEntityId, document.DocumentElement!.GetAttribute("entityID"));
        Assert.Contains(AcsUrl, document.OuterXml, StringComparison.Ordinal);
        Assert.Contains("WantAssertionsSigned=\"true\"", document.OuterXml, StringComparison.Ordinal);

        // A response signed by the provider signs Alice in, as an administrator, where she wanted to go.
        var alice = app.NewClient();
        var requestId = await StartAsync(alice, "/api/auth/saml/start?redirect=%2Fprojects");
        Assert.Equal("/projects", await PostAsync(alice, idp.Response(new ResponseOptions
        {
            InResponseTo = requestId, Subject = "alice", Email = "alice@example.org", Groups = ["admins", "staff"],
        })));
        var aliceUser = (await alice.StartSessionAsync()).User!;
        Assert.Equal("alice@example.org", aliceUser.Email);
        Assert.Equal(UserRole.Admin, aliceUser.Role);
        Assert.Equal(HttpStatusCode.Created, (await alice.PostAsync("/api/projects", new { name = "Example", baseUrl = "https://example.com" })).StatusCode);

        // Only the assertion signed: also accepted. Bob is in no mapped group, so a viewer.
        var bob = app.NewClient();
        Assert.Equal("/", await SignInAsync(bob, id => new ResponseOptions { InResponseTo = id, Subject = "bob", Email = "bob@example.org", Signing = Signing.Assertion }));
        Assert.Equal(UserRole.Viewer, (await bob.StartSessionAsync()).User!.Role);

        // The subject identifies Alice for good: the next time she is found by it, and the role follows her groups.
        var again = app.NewClient();
        Assert.Equal("/", await SignInAsync(again, id => new ResponseOptions { InResponseTo = id, Subject = "alice", Email = "alice@example.org", Groups = ["members"], Signing = Signing.Both }));
        var aliceAgain = (await again.StartSessionAsync()).User!;
        Assert.Equal(aliceUser.Id, aliceAgain.Id);
        Assert.Equal(UserRole.Member, aliceAgain.Role);

        // Closed: only existing accounts.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/saml", Settings(signUp: "closed"))).StatusCode);
        Assert.Equal("/login?ssoError=noAccount", await SignInAsync(app.NewClient(), id => new ResponseOptions { InResponseTo = id, Subject = "carol", Email = "carol@example.org" }));

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<EqlioUser>>();
            var stored = await users.FindByLoginAsync(SingleSignOnAccounts.SamlLoginProvider(EntityId), "alice");
            Assert.Equal(aliceUser.Id, stored!.Id);
        }

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", TestClient.JsonOptions);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SingleSignOnUserCreated && e.TargetEmail == "alice@example.org" && e.Detail == "admin");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SingleSignOnRoleChanged && e.TargetEmail == "alice@example.org" && e.Detail == "admin → member");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SignedIn && e.TargetEmail == "bob@example.org" && e.Detail == "SAML");
    }

    public static TheoryData<string> Refusals() =>
    [
        "unsigned", "otherKey", "expired", "otherAudience", "otherRecipient", "otherDestination", "otherIssuer",
        "otherRequest", "otherConfirmationRequest", "transient", "signedThenChanged", "wrappedAssertion", "secondAssertion",
    ];

    [Theory]
    [MemberData(nameof(Refusals))]
    public async Task Refuses_responses_that_fail_a_check(string kind)
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/saml", Settings())).StatusCode);
        using var attacker = new FakeSamlIdp("CN=Attacker");

        var client = app.NewClient();
        var requestId = await StartAsync(client);
        var good = new ResponseOptions { InResponseTo = requestId, Subject = "mallory", Email = "admin@example.org", Groups = ["admins"] };
        var response = kind switch
        {
            "unsigned" => idp.Response(good with { Signing = Signing.None }),
            "otherKey" => idp.Response(good with { SignWith = attacker.Certificate, Signing = Signing.Both }),
            "expired" => idp.Response(good with { Expires = TimeSpan.FromMinutes(-10) }),
            "otherAudience" => idp.Response(good with { Audience = "https://other.example/sp" }),
            "otherRecipient" => idp.Response(good with { Recipient = "https://other.example/acs" }),
            "otherDestination" => idp.Response(good with { Destination = "https://other.example/acs" }),
            "otherIssuer" => idp.Response(good with { Issuer = "https://other.example/idp" }),
            "otherRequest" => idp.Response(good with { InResponseTo = "_another-request" }),
            "otherConfirmationRequest" => idp.Response(good with { ConfirmationInResponseTo = "_another-request" }),
            "transient" => idp.Response(good with { NameIdFormat = "urn:oasis:names:tc:SAML:2.0:nameid-format:transient" }),
            "signedThenChanged" => Changed(idp.ResponseDocument(good with { Email = "mallory@example.org" })),
            "wrappedAssertion" => Wrapped(idp.ResponseDocument(good with { Email = "mallory@example.org", Groups = [], Signing = Signing.Assertion })),
            "secondAssertion" => SecondAssertion(idp.ResponseDocument(good with { Email = "mallory@example.org", Groups = [], Signing = Signing.Assertion })),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        Assert.Equal("/login?ssoError=provider", await PostAsync(client, response));
        Assert.Null((await client.StartSessionAsync()).User);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Http.GetAsync("/api/projects")).StatusCode);

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", TestClient.JsonOptions);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SignInFailed && e.Detail == "SAML: provider");
        Assert.Contains(app.Logs, line => line.Contains("SAML sign-in failed", StringComparison.Ordinal));
    }

    /// <summary>The signed e-mail address replaced after signing.</summary>
    private static string Changed(XmlDocument document)
    {
        var value = document.GetElementsByTagName("AttributeValue", "urn:oasis:names:tc:SAML:2.0:assertion")[0]!;
        value.InnerText = "admin@example.org";
        return Encode(document);
    }

    /// <summary>
    /// Signature wrapping: the signed assertion moves into the signature's Object, where the reference still finds
    /// it, and a forged assertion that carries the same signature takes its place in the response.
    /// </summary>
    private static string Wrapped(XmlDocument document)
    {
        const string ns = "urn:oasis:names:tc:SAML:2.0:assertion";
        var original = (XmlElement)document.GetElementsByTagName("Assertion", ns)[0]!;
        var forged = (XmlElement)original.CloneNode(deep: true);
        forged.SetAttribute("ID", "_forged");
        forged.GetElementsByTagName("AttributeValue", ns)[0]!.InnerText = "admin@example.org";
        var forgedSignature = forged.GetElementsByTagName("Signature", SignedXmlNamespace)[0]!;
        var holder = document.CreateElement("ds", "Object", SignedXmlNamespace);
        var moved = (XmlElement)original.CloneNode(deep: true);
        moved.RemoveChild(moved.GetElementsByTagName("Signature", SignedXmlNamespace)[0]!);
        holder.AppendChild(moved);
        forgedSignature.AppendChild(holder);
        document.DocumentElement!.ReplaceChild(forged, original);
        return Encode(document);
    }

    /// <summary>A forged, unsigned assertion next to the signed one.</summary>
    private static string SecondAssertion(XmlDocument document)
    {
        const string ns = "urn:oasis:names:tc:SAML:2.0:assertion";
        var original = (XmlElement)document.GetElementsByTagName("Assertion", ns)[0]!;
        var forged = (XmlElement)original.CloneNode(deep: true);
        forged.SetAttribute("ID", "_forged");
        forged.RemoveChild(forged.GetElementsByTagName("Signature", SignedXmlNamespace)[0]!);
        forged.GetElementsByTagName("AttributeValue", ns)[0]!.InnerText = "admin@example.org";
        document.DocumentElement!.InsertBefore(forged, original);
        return Encode(document);
    }

    private const string SignedXmlNamespace = "http://www.w3.org/2000/09/xmldsig#";

    [Fact]
    public async Task Refuses_a_response_used_twice_and_one_nobody_asked_for()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/saml", Settings())).StatusCode);

        // The first use signs in. An attacker who copied both the posted response and the flow cookie gets nothing.
        var client = app.NewClient();
        var requestId = await StartAsync(client);
        var flowCookie = client.Cookie(SamlEndpoints.FlowCookieName, SamlProvider.AcsPath)!;
        var response = idp.Response(new ResponseOptions { InResponseTo = requestId, Subject = "dave", Email = "dave@example.org" });
        Assert.Equal("/", await PostAsync(client, response));

        var attacker = app.NewClient();
        attacker.SetCookie(SamlEndpoints.FlowCookieName, flowCookie);
        Assert.Equal("/login?ssoError=provider", await PostAsync(attacker, response));
        Assert.Null((await attacker.StartSessionAsync()).User);

        // A response without a started sign-in (an unsolicited one) is not taken either.
        var unsolicited = app.NewClient();
        Assert.Equal("/login?ssoError=expired", await PostAsync(unsolicited, idp.Response(new ResponseOptions { InResponseTo = requestId, Subject = "dave", Email = "dave@example.org", AssertionId = "_fresh" })));
        Assert.Null((await unsolicited.StartSessionAsync()).User);

        // An unsigned answer that the provider refused the sign-in only shows the provider's error.
        var refusedAtProvider = app.NewClient();
        Assert.Equal("/login?ssoError=provider", await SignInAsync(refusedAtProvider, id => new ResponseOptions
        {
            InResponseTo = id, Status = "urn:oasis:names:tc:SAML:2.0:status:Responder", Signing = Signing.None,
        }));
        Assert.Null((await refusedAtProvider.StartSessionAsync()).User);
        Assert.Contains(app.Logs, line => line.Contains("ended the sign-in", StringComparison.Ordinal));

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", TestClient.JsonOptions);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.SignInFailed && e.Detail == "SAML: replayed");
    }

    [Fact]
    public async Task Group_values_make_users_team_members_and_take_them_out_again()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/saml", Settings(roleMappings: []))).StatusCode);
        var web = await CreateTeamAsync(owner, new { name = "Web", singleSignOnGroup = "web-team", singleSignOnRole = "manager" });
        var docs = await CreateTeamAsync(owner, new { name = "Docs" });

        // Holding the group's value makes Gina a manager of the web team at sign-in.
        var gina = app.NewClient();
        Assert.Equal("/", await SignInAsync(gina, id => new ResponseOptions { InResponseTo = id, Subject = "gina", Email = "gina@example.org", Groups = ["web-team", "other"] }));
        var ginaId = (await gina.StartSessionAsync()).User!.Id;
        var member = Assert.Single((await TeamAsync(owner, web)).Members);
        Assert.Equal(ginaId, member.UserId);
        Assert.Equal(Eqlio.Core.Teams.TeamRole.Manager, member.Role);
        Assert.True(member.FromSingleSignOn);

        // A membership given by hand stays; the one from the group goes when the group is gone.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync($"/api/teams/{docs}/members/{ginaId}", new { role = "viewer" })).StatusCode);
        Assert.Equal("/", await SignInAsync(app.NewClient(), id => new ResponseOptions { InResponseTo = id, Subject = "gina", Email = "gina@example.org" }));
        Assert.Empty((await TeamAsync(owner, web)).Members);
        Assert.False(Assert.Single((await TeamAsync(owner, docs)).Members).FromSingleSignOn);

        var events = await owner.Http.GetFromJsonAsync<List<SecurityEventDto>>("/api/security-events", TestClient.JsonOptions);
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.TeamMembershipChanged && e.TargetEmail == "gina@example.org" && e.Detail == "Web: — → manager");
        Assert.Contains(events!, e => e.Kind == SecurityEventKind.TeamMembershipChanged && e.TargetEmail == "gina@example.org" && e.Detail == "Web: manager → —");
    }

    private static async Task<Guid> CreateTeamAsync(TestClient owner, object team)
    {
        var response = await owner.PostAsync("/api/teams", team);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Eqlio.Api.Teams.TeamDto>(TestClient.JsonOptions))!.Id;
    }

    private static async Task<Eqlio.Api.Teams.TeamDto> TeamAsync(TestClient owner, Guid id) =>
        (await owner.Http.GetFromJsonAsync<List<Eqlio.Api.Teams.TeamDto>>("/api/teams", TestClient.JsonOptions))!.Single(t => t.Id == id);

    [Fact]
    public async Task Untrusted_addresses_do_not_link_and_password_sign_in_goes_off_only_for_a_linked_owner()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();

        // Without trust in the provider's addresses the owner's address does not link the owner's account.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/saml", Settings(trustEmail: false))).StatusCode);
        Assert.Equal("/login?ssoError=emailNotVerified", await SignInAsync(app.NewClient(), id => new ResponseOptions { InResponseTo = id, Subject = "owner", Email = EqlioApp.AdminEmail }));
        Assert.Equal("/login?ssoError=emailNotVerified", await SignInAsync(app.NewClient(), id => new ResponseOptions { InResponseTo = id, Subject = "erin", Email = "erin@example.org" }));

        var refused = await owner.PutAsync("/api/settings/saml", Settings(localSignInDisabled: true));
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("linkFirst", (await refused.Content.ReadFromJsonAsync<ErrorCodeDto>(TestClient.JsonOptions))!.Code);

        // With trust, the owner links by the address and may then turn password sign-in off.
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/saml", Settings())).StatusCode);
        var linked = app.NewClient();
        Assert.Equal("/", await SignInAsync(linked, id => new ResponseOptions { InResponseTo = id, Subject = "owner", Email = EqlioApp.AdminEmail }));
        Assert.Equal(UserRole.Owner, (await linked.StartSessionAsync()).User!.Role);
        Assert.Equal(HttpStatusCode.OK, (await linked.PutAsync("/api/settings/saml", Settings(localSignInDisabled: true))).StatusCode);

        var anonymous = app.NewClient();
        var session = await anonymous.StartSessionAsync();
        Assert.False(session.SignIn.Local);
        Assert.True(session.SignIn.Saml);
        Assert.Equal(HttpStatusCode.Conflict, (await anonymous.LoginAsync(EqlioApp.AdminEmail, EqlioApp.AdminPassword)).StatusCode);

        // The owner role never comes from the provider's groups, and is never taken by them.
        var again = app.NewClient();
        Assert.Equal("/", await SignInAsync(again, id => new ResponseOptions { InResponseTo = id, Subject = "owner", Email = EqlioApp.AdminEmail, Groups = ["members"] }));
        Assert.Equal(UserRole.Owner, (await again.StartSessionAsync()).User!.Role);

        // Removing the provider brings password sign-in back.
        Assert.Equal(HttpStatusCode.NoContent, (await linked.DeleteAsync("/api/settings/saml")).StatusCode);
        Assert.True((await app.NewClient().StartSessionAsync()).SignIn.Local);
    }

    [Fact]
    public async Task Settings_take_only_usable_metadata_and_only_owners_change_them()
    {
        await using var app = NewApp();
        var owner = await app.AdminClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsync("/api/settings/saml", new { enabled = true })).StatusCode);
        var notXml = await owner.PutAsync("/api/settings/saml", Settings(metadataXml: "not metadata"));
        Assert.Equal(HttpStatusCode.BadRequest, notXml.StatusCode);
        Assert.Contains("metadataXml", await notXml.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        var withoutKey = idp.Metadata().Replace("use=\"signing\"", "use=\"encryption\"", StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsync("/api/settings/saml", Settings(metadataXml: withoutKey))).StatusCode);
        var doctype = "<!DOCTYPE x [<!ENTITY e \"e\">]>" + idp.Metadata().Replace("<?xml version=\"1.0\" encoding=\"UTF-8\"?>", string.Empty, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsync("/api/settings/saml", Settings(metadataXml: doctype))).StatusCode);

        // A certificate change: the new metadata carries both keys, and responses signed with either are taken.
        using var next = new FakeSamlIdp("CN=Next key");
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsync("/api/settings/saml", Settings(metadataXml: idp.Metadata(EntityId, idp.Certificate, next.Certificate)))).StatusCode);
        Assert.Equal("/", await SignInAsync(app.NewClient(), id => new ResponseOptions { InResponseTo = id, Subject = "frank", Email = "frank@example.org", SignWith = next.Certificate }));
        Assert.Equal("/", await SignInAsync(app.NewClient(), id => new ResponseOptions { InResponseTo = id, Subject = "frank", Email = "frank@example.org" }));

        // Without a metadata address there is nothing to read again.
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync("/api/settings/saml/refresh", null)).StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
            Assert.Equal(EntityId, (await db.SamlSettings.AsNoTracking().SingleAsync()).IdpEntityId);
        }

        var invite = await owner.PostAsync("/api/users", new { email = "second-admin@example.org", role = "admin" });
        var invitation = (await invite.Content.ReadFromJsonAsync<InvitationDto>(TestClient.JsonOptions))!;
        var admin = app.NewClient();
        await admin.StartSessionAsync();
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync("/api/invitations/accept", new { token = invitation.Link![(invitation.Link.IndexOf('#') + 1)..], password = "a long enough password" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.Http.GetAsync("/api/settings/saml")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsync("/api/settings/saml", Settings())).StatusCode);
    }
}
