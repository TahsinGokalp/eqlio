using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Eqlio.Api.Accounts;

/// <summary>Settings of single sign-on that come from the configuration rather than the database.</summary>
public sealed class SingleSignOnOptions
{
    public const string Section = "SingleSignOn";

    /// <summary>The provider's addresses must use HTTPS. Turn off only for a provider on a trusted local network.</summary>
    public bool RequireHttps { get; set; } = true;

    /// <summary>How long a started sign-in may take at the provider.</summary>
    public TimeSpan FlowLifetime { get; set; } = TimeSpan.FromMinutes(10);
}

/// <summary>A user as the provider reported them, after the ID token or SAML response was checked.</summary>
/// <param name="Issuer">The provider's issuer or SAML entity ID; with <paramref name="Subject"/> it names the user for good.</param>
/// <param name="RoleValues">The values of the configured group or role claim.</param>
/// <param name="LoginProvider">The name of the provider in the user's external logins.</param>
public sealed record ProviderIdentity(string Issuer, string Subject, string? Email, bool EmailVerified, IReadOnlyList<string> RoleValues, string LoginProvider)
{
    public ProviderIdentity(string issuer, string subject, string? email, bool emailVerified, IReadOnlyList<string> roleValues)
        : this(issuer, subject, email, emailVerified, roleValues, SingleSignOnAccounts.LoginProvider(issuer))
    {
    }
}

/// <summary>Something went wrong between Eqlio and the provider; the message is for the log, never for the user.</summary>
public sealed class OidcException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// The OpenID Connect relying party: reads the provider's discovery document, builds the authorization request with
/// PKCE and redeems the code for a checked ID token. The provider is configured at run time, which the framework's
/// handler does not support, so the protocol steps are done here with the identity model libraries.
/// </summary>
public sealed class OidcProvider(IHttpClientFactory httpClients, Microsoft.Extensions.Options.IOptions<SingleSignOnOptions> options)
{
    public const string HttpClientName = "single-sign-on";

    private readonly ConcurrentDictionary<string, ConfigurationManager<OpenIdConnectConfiguration>> configurations = new(StringComparer.Ordinal);

    public bool RequireHttps => options.Value.RequireHttps;

    /// <summary>The provider's discovery document, cached for a while; <paramref name="refresh"/> reads it again.</summary>
    public async Task<OpenIdConnectConfiguration> GetConfigurationAsync(string discoveryUrl, CancellationToken cancellationToken, bool refresh = false)
    {
        var manager = configurations.GetOrAdd(discoveryUrl, url => new ConfigurationManager<OpenIdConnectConfiguration>(
            url,
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever(httpClients.CreateClient(HttpClientName)) { RequireHttps = RequireHttps })
        {
            AutomaticRefreshInterval = TimeSpan.FromHours(12),
            RefreshInterval = TimeSpan.FromSeconds(30),
        });

        if (refresh)
        {
            manager.RequestRefresh();
        }

        try
        {
            var configuration = await manager.GetConfigurationAsync(cancellationToken);
            if (string.IsNullOrEmpty(configuration.Issuer) || string.IsNullOrEmpty(configuration.AuthorizationEndpoint) || string.IsNullOrEmpty(configuration.TokenEndpoint))
            {
                throw new OidcException("The discovery document has no issuer, authorization endpoint or token endpoint.");
            }

            return configuration;
        }
        catch (Exception exception) when (exception is not OidcException and not OperationCanceledException)
        {
            configurations.TryRemove(discoveryUrl, out _);
            throw new OidcException("The discovery document could not be read: " + exception.Message, exception);
        }
    }

    public static string NewSecret() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public static string CodeChallenge(string verifier) => Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    /// <summary>The address to send the browser to: the authorization code flow with PKCE (S256).</summary>
    public static string AuthorizationUrl(
        OpenIdConnectConfiguration configuration, string clientId, string redirectUri, string scopes, string state, string nonce, string codeVerifier) =>
        Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(configuration.AuthorizationEndpoint, new Dictionary<string, string?>
        {
            ["response_type"] = "code",
            ["client_id"] = clientId,
            ["redirect_uri"] = redirectUri,
            ["scope"] = scopes,
            ["state"] = state,
            ["nonce"] = nonce,
            ["code_challenge"] = CodeChallenge(codeVerifier),
            ["code_challenge_method"] = "S256",
        });

    /// <summary>Redeems the code and checks the ID token: signature, issuer, audience, lifetime and nonce.</summary>
    public async Task<ProviderIdentity> RedeemAsync(
        string discoveryUrl,
        string clientId,
        string? clientSecret,
        string redirectUri,
        string code,
        string codeVerifier,
        string nonce,
        string? roleClaim,
        CancellationToken cancellationToken)
    {
        var configuration = await GetConfigurationAsync(discoveryUrl, cancellationToken);
        var http = httpClients.CreateClient(HttpClientName);

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = redirectUri,
            ["code_verifier"] = codeVerifier,
            ["client_id"] = clientId,
        };
        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, configuration.TokenEndpoint);
        if (clientSecret is not null)
        {
            var methods = configuration.TokenEndpointAuthMethodsSupported;
            if (methods.Count == 0 || methods.Contains("client_secret_basic"))
            {
                // RFC 6749 2.3.1: both parts are form-encoded before they are joined.
                var basic = Uri.EscapeDataString(clientId) + ":" + Uri.EscapeDataString(clientSecret);
                tokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(basic)));
            }
            else
            {
                form["client_secret"] = clientSecret;
            }
        }

        tokenRequest.Content = new FormUrlEncodedContent(form);
        EnsureAllowed(configuration.TokenEndpoint);
        using var tokenResponse = await http.SendAsync(tokenRequest, cancellationToken);
        var body = await tokenResponse.Content.ReadAsStringAsync(cancellationToken);
        if (!tokenResponse.IsSuccessStatusCode)
        {
            throw new OidcException($"The token endpoint answered {(int)tokenResponse.StatusCode}: {Shorten(body)}");
        }

        string? idToken, accessToken;
        try
        {
            using var tokens = JsonDocument.Parse(body);
            idToken = tokens.RootElement.TryGetProperty("id_token", out var id) ? id.GetString() : null;
            accessToken = tokens.RootElement.TryGetProperty("access_token", out var access) ? access.GetString() : null;
        }
        catch (JsonException exception)
        {
            throw new OidcException("The token endpoint did not answer with JSON.", exception);
        }

        if (string.IsNullOrEmpty(idToken))
        {
            throw new OidcException("The token endpoint sent no ID token; is the openid scope allowed for this client?");
        }

        var token = await ValidateAsync(discoveryUrl, configuration, clientId, idToken, cancellationToken);
        if (!token.TryGetPayloadValue<string>("nonce", out var tokenNonce) || !FixedTimeEquals(tokenNonce, nonce))
        {
            throw new OidcException("The ID token's nonce does not match the sign-in that was started.");
        }

        if (token.Audiences.Count() > 1 && (!token.TryGetPayloadValue<string>("azp", out var azp) || azp != clientId))
        {
            throw new OidcException("The ID token has several audiences but is not issued to this client (azp).");
        }

        using var claims = JsonDocument.Parse(Base64UrlEncoder.Decode(token.EncodedPayload));
        var email = ReadString(claims.RootElement, "email");
        var verified = ReadVerified(claims.RootElement);
        var roles = roleClaim is null ? [] : ReadValues(claims.RootElement, roleClaim);

        // Some providers put the e-mail address or the groups only into the user info.
        if ((email is null || (roleClaim is not null && roles.Count == 0)) && !string.IsNullOrEmpty(configuration.UserInfoEndpoint) && accessToken is not null)
        {
            using var info = await UserInfoAsync(http, configuration.UserInfoEndpoint, accessToken, cancellationToken);
            if (info is not null && ReadString(info.RootElement, "sub") == token.Subject)
            {
                if (email is null && ReadString(info.RootElement, "email") is { } infoEmail)
                {
                    email = infoEmail;
                    verified = ReadVerified(info.RootElement);
                }

                if (roleClaim is not null && roles.Count == 0)
                {
                    roles = ReadValues(info.RootElement, roleClaim);
                }
            }
        }

        return new ProviderIdentity(configuration.Issuer, token.Subject, email?.Trim(), verified, roles);
    }

    private async Task<JsonWebToken> ValidateAsync(
        string discoveryUrl, OpenIdConnectConfiguration configuration, string clientId, string idToken, CancellationToken cancellationToken)
    {
        var handler = new JsonWebTokenHandler();
        var result = await handler.ValidateTokenAsync(idToken, Parameters(configuration, clientId));
        if (!result.IsValid && result.Exception is SecurityTokenSignatureKeyNotFoundException)
        {
            // The provider may have rolled its keys since the document was read.
            configuration = await GetConfigurationAsync(discoveryUrl, cancellationToken, refresh: true);
            result = await handler.ValidateTokenAsync(idToken, Parameters(configuration, clientId));
        }

        if (!result.IsValid || result.SecurityToken is not JsonWebToken token || string.IsNullOrEmpty(token.Subject))
        {
            throw new OidcException("The ID token is not valid: " + result.Exception?.Message, result.Exception);
        }

        return token;
    }

    private static TokenValidationParameters Parameters(OpenIdConnectConfiguration configuration, string clientId) => new()
    {
        ValidIssuer = configuration.Issuer,
        ValidAudience = clientId,
        IssuerSigningKeys = configuration.SigningKeys,
        ValidateIssuerSigningKey = true,
        RequireSignedTokens = true,
        RequireExpirationTime = true,
        ClockSkew = TimeSpan.FromMinutes(2),
    };

    private async Task<JsonDocument?> UserInfoAsync(HttpClient http, string endpoint, string accessToken, CancellationToken cancellationToken)
    {
        EnsureAllowed(endpoint);
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "application/json")
        {
            // A signed (JWT) answer or an error: the ID token's claims are used as they are.
            return null;
        }

        try
        {
            return JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void EnsureAllowed(string address)
    {
        if (RequireHttps && !address.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            throw new OidcException($"The provider's endpoint {address} does not use HTTPS.");
        }
    }

    /// <summary>
    /// Whether the provider vouches for the e-mail address: <c>email_verified</c>, or Microsoft Entra ID's
    /// <c>xms_edov</c> (the domain of the address is verified by its owner). Either may be a boolean or a string.
    /// </summary>
    internal static bool ReadVerified(JsonElement claims) =>
        IsTrue(claims, "email_verified") || IsTrue(claims, "xms_edov");

    private static bool IsTrue(JsonElement claims, string name) =>
        claims.TryGetProperty(name, out var value)
        && (value.ValueKind == JsonValueKind.True
            || (value.ValueKind == JsonValueKind.String && string.Equals(value.GetString(), "true", StringComparison.OrdinalIgnoreCase)));

    private static string? ReadString(JsonElement claims, string name) =>
        claims.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;

    /// <summary>The string values at <paramref name="path"/>: a claim name, or a dotted path into nested objects.</summary>
    internal static List<string> ReadValues(JsonElement claims, string path)
    {
        var current = claims;
        foreach (var part in claims.TryGetProperty(path, out _) ? [path] : path.Split('.'))
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(part, out current))
            {
                return [];
            }
        }

        return current.ValueKind switch
        {
            JsonValueKind.String => [current.GetString()!],
            JsonValueKind.Array => current.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()!).ToList(),
            _ => [],
        };
    }

    public static bool FixedTimeEquals(string? a, string? b) =>
        a is not null && b is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));

    private static string Shorten(string text) => text.Length > 300 ? text[..300] + "…" : text;
}
