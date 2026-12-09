using System.Net;
using System.Text.RegularExpressions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Eqlio.Tests.Accounts.Keycloak;

/// <summary>
/// A Keycloak server with the realm in <c>eqlio-realm.json</c>: a confidential client <c>eqlio</c> that requires PKCE,
/// a <c>groups</c> claim, and users with verified and unverified e-mail addresses.
/// </summary>
public sealed partial class KeycloakFixture : IAsyncLifetime
{
    public const string ClientId = "eqlio";
    public const string ClientSecret = "keycloak-test-secret";

    private readonly IContainer container = new ContainerBuilder("quay.io/keycloak/keycloak:26.4")
        .WithResourceMapping(new FileInfo(Path.Combine(AppContext.BaseDirectory, "Accounts", "Keycloak", "eqlio-realm.json")), "/opt/keycloak/data/import/")
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", "admin")
        .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", "admin")
        .WithCommand("start-dev", "--import-realm")
        .WithPortBinding(8080, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request
            .ForPort(8080)
            .ForPath("/realms/eqlio/.well-known/openid-configuration")))
        .Build();

    /// <summary>The realm's issuer; Eqlio and the test's browser both reach Keycloak at this address.</summary>
    public string Issuer => $"http://{container.Hostname}:{container.GetMappedPublicPort(8080)}/realms/eqlio";

    /// <summary>The realm's SAML 2.0 identity provider metadata.</summary>
    public string SamlMetadataUrl => Issuer + "/protocol/saml/descriptor";

    public Task InitializeAsync() => container.StartAsync();

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    /// <summary>
    /// Signs in through Keycloak's own sign-in form the way a browser would: starts at Eqlio, follows the redirect to
    /// Keycloak, submits the form and brings the code back to Eqlio's callback. Returns where Eqlio sent the browser
    /// in the end (the start page, or the sign-in page with an error).
    /// </summary>
    public async Task<string> SignInAsync(TestClient eqlio, string userName, string password, string startPath = "/api/auth/sso/start")
    {
        var start = await eqlio.Http.GetAsync(startPath);
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var authorize = start.Headers.Location!;
        if (!authorize.IsAbsoluteUri)
        {
            // Eqlio refused before sending the browser to the provider.
            return authorize.OriginalString;
        }

        using var browser = new HttpClient(new CookieJar(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }));
        var form = await browser.GetAsync(authorize);
        Assert.Equal(HttpStatusCode.OK, form.StatusCode);
        var html = await form.Content.ReadAsStringAsync();
        var action = WebUtility.HtmlDecode(FormAction().Match(html).Groups["action"].Value);
        Assert.False(string.IsNullOrEmpty(action), "Keycloak's sign-in form was not found.");

        var submitted = await browser.PostAsync(action, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = userName,
            ["password"] = password,
            ["credentialId"] = string.Empty,
        }));
        Assert.True(submitted.StatusCode == HttpStatusCode.Found, $"Keycloak answered {(int)submitted.StatusCode}: {await submitted.Content.ReadAsStringAsync()}");

        var callback = submitted.Headers.Location!;
        Assert.Equal("/api/auth/sso/callback", callback.AbsolutePath);
        var back = await eqlio.Http.GetAsync(callback.PathAndQuery);
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        return back.Headers.Location!.OriginalString;
    }

    /// <summary>
    /// Signs in through SAML the way a browser would: starts at Eqlio, follows the HTTP-Redirect binding to Keycloak,
    /// submits its sign-in form and posts the response from Keycloak's auto-submitting page to Eqlio's assertion
    /// consumer service. Returns where Eqlio sent the browser in the end.
    /// </summary>
    public async Task<string> SamlSignInAsync(TestClient eqlio, string userName, string password, string startPath = "/api/auth/saml/start")
    {
        var start = await eqlio.Http.GetAsync(startPath);
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var authenticate = start.Headers.Location!;
        if (!authenticate.IsAbsoluteUri)
        {
            return authenticate.OriginalString;
        }

        using var browser = new HttpClient(new CookieJar(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }));
        var form = await browser.GetAsync(authenticate);
        var html = await form.Content.ReadAsStringAsync();
        Assert.True(form.StatusCode == HttpStatusCode.OK, $"Keycloak answered {(int)form.StatusCode}: {html}");
        var action = WebUtility.HtmlDecode(FormAction().Match(html).Groups["action"].Value);
        Assert.False(string.IsNullOrEmpty(action), "Keycloak's sign-in form was not found: " + html);

        var submitted = await browser.PostAsync(action, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = userName,
            ["password"] = password,
            ["credentialId"] = string.Empty,
        }));
        var page = await submitted.Content.ReadAsStringAsync();
        Assert.True(submitted.StatusCode == HttpStatusCode.OK, $"Keycloak answered {(int)submitted.StatusCode}: {page}");

        // The HTTP-POST binding: a page whose form posts SAMLResponse (and RelayState) to the assertion consumer service.
        var post = PostBindingAction().Match(page);
        Assert.True(post.Success, "Keycloak's SAML response page was not found: " + page);
        Assert.Equal("http://localhost/api/auth/saml/acs", WebUtility.HtmlDecode(post.Groups["action"].Value));
        var fields = HiddenField().Matches(page).ToDictionary(m => m.Groups["name"].Value, m => WebUtility.HtmlDecode(m.Groups["value"].Value));
        var back = await eqlio.Http.PostAsync("/api/auth/saml/acs", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.Redirect, back.StatusCode);
        return back.Headers.Location!.OriginalString;
    }

    /// <summary>
    /// Keeps Keycloak's cookies for one sign-in. Keycloak marks them Secure even over plain HTTP, which a cookie
    /// container would then never send back; a browser treats localhost as a secure context and does.
    /// </summary>
    private sealed class CookieJar(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        private readonly Dictionary<string, string> cookies = new(StringComparer.Ordinal);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (cookies.Count > 0)
            {
                request.Headers.Add("Cookie", string.Join("; ", cookies.Select(c => $"{c.Key}={c.Value}")));
            }

            var response = await base.SendAsync(request, cancellationToken);
            if (response.Headers.TryGetValues("Set-Cookie", out var values))
            {
                foreach (var pair in values.Select(value => value.Split(';')[0].Split('=', 2)).Where(pair => pair.Length == 2))
                {
                    cookies[pair[0].Trim()] = pair[1].Trim();
                }
            }

            return response;
        }
    }

    [GeneratedRegex("<form[^>]*id=\"kc-form-login\"[^>]*action=\"(?<action>[^\"]+)\"")]
    private static partial Regex FormAction();

    [GeneratedRegex("<form[^>]*method=\"post\"[^>]*action=\"(?<action>[^\"]+)\"", RegexOptions.IgnoreCase)]
    private static partial Regex PostBindingAction();

    [GeneratedRegex("<input[^>]*type=\"hidden\"[^>]*name=\"(?<name>SAMLResponse|RelayState)\"[^>]*value=\"(?<value>[^\"]*)\"", RegexOptions.IgnoreCase)]
    private static partial Regex HiddenField();
}

[CollectionDefinition(Name)]
public sealed class KeycloakCollection : ICollectionFixture<KeycloakFixture>, ICollectionFixture<PostgresFixture>
{
    public const string Name = "Keycloak";
}
