using System.Text.Json;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Accounts;

/// <summary>Sign-in through an OpenID Connect provider, and its settings (see docs/single-sign-on.md).</summary>
public static class SingleSignOnEndpoints
{
    public const string FlowCookieName = "eqlio.sso";
    public const string CallbackPath = "/api/auth/sso/callback";
    private const string FlowCookiePath = "/api/auth/sso";
    private const string FlowPurpose = "Eqlio.SingleSignOn.Flow.v1";

    public static void MapSingleSignOnEndpoints(this RouteGroupBuilder api)
    {
        // Browser navigations, not API calls: they answer with redirects, and the sign-in page shows any error.
        var sso = api.MapGroup("/auth/sso").WithTags("Account").AllowAnonymous().ExcludeFromDescription();
        sso.MapGet("/start", Start);
        sso.MapGet("/callback", Callback);

        // Role mapping can make administrators, and local sign-in can be turned off, so only owners change these.
        var settings = api.MapGroup("/settings/sso").WithTags("Single sign-on").RequireRole(UserRole.Owner);
        settings.MapGet("/", Get)
            .WithSummary("The OpenID Connect provider users may sign in with; the client secret is never sent back")
            .Produces<SingleSignOnSettingsDto>();
        settings.MapPut("/", Update)
            .WithSummary("Set the provider. A client secret left out keeps the stored one, an empty one removes it")
            .Produces<SingleSignOnSettingsDto>()
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        settings.MapDelete("/", Delete)
            .WithSummary("Remove the provider; signing in with a password works again. Linked accounts stay linked")
            .Produces(StatusCodes.Status204NoContent);
        settings.MapPost("/test", Test)
            .WithSummary("Read the stored provider's discovery document")
            .Produces<SingleSignOnTestDto>()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
    }

    /// <summary>The address the provider sends the browser back to; it must be registered at the provider.</summary>
    public static string RedirectUri(HttpContext context)
    {
        var publicUrl = context.RequestServices.GetRequiredService<PublicAddress>().Url;
        var origin = string.IsNullOrWhiteSpace(publicUrl)
            ? $"{context.Request.Scheme}://{context.Request.Host}{context.Request.PathBase}"
            : publicUrl.TrimEnd('/');
        return origin + CallbackPath;
    }

    private sealed record Flow(string State, string Nonce, string Verifier, string DiscoveryUrl, string ClientId, string RedirectUri, string ReturnUrl);

    private static async Task<IResult> Start(
        string? redirect,
        HttpContext context,
        EqlioDbContext db,
        OidcProvider provider,
        IDataProtectionProvider protection,
        IOptions<SingleSignOnOptions> options,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var settings = await db.SingleSignOnSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is not { Enabled: true })
        {
            return Failed("notConfigured");
        }

        Microsoft.IdentityModel.Protocols.OpenIdConnect.OpenIdConnectConfiguration configuration;
        try
        {
            configuration = await provider.GetConfigurationAsync(settings.DiscoveryUrl, cancellationToken);
        }
        catch (OidcException exception)
        {
            loggers.CreateLogger(typeof(SingleSignOnEndpoints)).LogWarning("Single sign-on could not start: {Error}", exception.Message);
            return Failed("provider");
        }

        var flow = new Flow(
            OidcProvider.NewSecret(),
            OidcProvider.NewSecret(),
            OidcProvider.NewSecret(),
            settings.DiscoveryUrl,
            settings.ClientId,
            RedirectUri(context),
            SafeReturnUrl(redirect));

        // The flow's secrets travel in an encrypted cookie only this browser has, which ties the provider's answer to
        // the browser that started the sign-in. It must reach the callback, a top-level navigation from the provider's
        // site, hence SameSite=Lax rather than Strict.
        var lifetime = options.Value.FlowLifetime;
        var cipher = protection.CreateProtector(FlowPurpose).ToTimeLimitedDataProtector()
            .Protect(JsonSerializer.Serialize(flow), lifetime);
        context.Response.Cookies.Append(FlowCookieName, cipher, new CookieOptions
        {
            HttpOnly = true,
            Secure = context.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = FlowCookiePath,
            MaxAge = lifetime,
        });

        return Results.Redirect(OidcProvider.AuthorizationUrl(
            configuration, settings.ClientId, flow.RedirectUri, settings.Scopes, flow.State, flow.Nonce, flow.Verifier));
    }

    private static async Task<IResult> Callback(
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SignInManager<EqlioUser> signIn,
        OidcProvider provider,
        IDataProtectionProvider protection,
        SecretProtector secrets,
        TimeProvider time,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var logger = loggers.CreateLogger(typeof(SingleSignOnEndpoints));
        var query = context.Request.Query;
        var flow = ReadFlow(context, protection);
        context.Response.Cookies.Delete(FlowCookieName, new CookieOptions { Path = FlowCookiePath, Secure = context.Request.IsHttps, SameSite = SameSiteMode.Lax });

        if (flow is null || !OidcProvider.FixedTimeEquals(query["state"].ToString(), flow.State))
        {
            // Started too long ago, in another browser, or not by us at all.
            return Failed("expired");
        }

        if (query["error"].ToString() is { Length: > 0 } error)
        {
            logger.LogInformation("The provider ended the sign-in with {Error}: {Description}", error, query["error_description"].ToString());
            await RecordFailureAsync(context, db, error == "access_denied" ? "cancelled" : "provider", cancellationToken);
            return Failed(error == "access_denied" ? "cancelled" : "provider", flow.ReturnUrl);
        }

        var settings = await db.SingleSignOnSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is not { Enabled: true } || settings.DiscoveryUrl != flow.DiscoveryUrl || settings.ClientId != flow.ClientId)
        {
            return Failed("notConfigured");
        }

        string? clientSecret = null;
        if (settings.ClientSecretCipher is { } cipher && (clientSecret = secrets.TryUnprotect(cipher, SecretProtector.SingleSignOnClientSecret)) is null)
        {
            logger.LogWarning("The single sign-on client secret cannot be read (the key ring was lost); enter it again.");
            return Failed("provider", flow.ReturnUrl);
        }

        ProviderIdentity identity;
        try
        {
            identity = await provider.RedeemAsync(
                settings.DiscoveryUrl, settings.ClientId, clientSecret, flow.RedirectUri, query["code"].ToString(), flow.Verifier, flow.Nonce,
                settings.RoleClaim, cancellationToken);
        }
        catch (OidcException exception)
        {
            logger.LogWarning("Single sign-on failed: {Error}", exception.Message);
            await RecordFailureAsync(context, db, "provider", cancellationToken);
            return Failed("provider", flow.ReturnUrl);
        }

        var (user, refusal) = await SingleSignOnAccounts.ResolveAsync(context, db, users, settings, identity, time.GetUtcNow());
        if (user is null)
        {
            logger.LogInformation("Single sign-on of {Subject} at {Issuer} was refused: {Refusal}", identity.Subject, identity.Issuer, refusal);
            db.ChangeTracker.Clear();
            var refused = db.Record(context, SecurityEventKind.SignInFailed, $"single sign-on: {Code(refusal!.Value)}");
            refused.TargetEmail = identity.Email is { Length: <= SecurityEvent.EmailMaxLength } address ? address : null;
            await db.SaveChangesAsync(cancellationToken);
            return Failed(Code(refusal!.Value), flow.ReturnUrl);
        }

        db.Record(context, SecurityEventKind.SignedIn, "single sign-on", target: user, actor: user);
        await db.SaveChangesAsync(cancellationToken);
        await signIn.SignInAsync(user, isPersistent: false, authenticationMethod: "oidc");
        return Results.Redirect(flow.ReturnUrl);
    }

    private static async Task RecordFailureAsync(HttpContext context, EqlioDbContext db, string code, CancellationToken cancellationToken)
    {
        db.Record(context, SecurityEventKind.SignInFailed, $"single sign-on: {code}");
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Flow? ReadFlow(HttpContext context, IDataProtectionProvider protection)
    {
        if (context.Request.Cookies[FlowCookieName] is not { Length: > 0 } cipher)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Flow>(protection.CreateProtector(FlowPurpose).ToTimeLimitedDataProtector().Unprotect(cipher));
        }
        catch (Exception exception) when (exception is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }

    /// <summary>A path in this interface, never another site; the start page otherwise.</summary>
    internal static string SafeReturnUrl(string? redirect) =>
        redirect is { Length: > 0 and <= 2000 } path
        && path[0] == '/'
        && !path.StartsWith("//", StringComparison.Ordinal)
        && !path.Contains('\\')
        && !path.Any(char.IsControl)
        && !path.StartsWith("/login", StringComparison.Ordinal)
        && !path.StartsWith("/api/", StringComparison.Ordinal)
            ? path
            : "/";

    private static IResult Failed(string code, string? returnUrl = null) =>
        Results.Redirect(Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/login", new Dictionary<string, string?>
        {
            ["ssoError"] = code,
            ["redirect"] = returnUrl is null or "/" ? null : returnUrl,
        }));

    private static string Code(SingleSignOnRefusal refusal) => refusal switch
    {
        SingleSignOnRefusal.EmailMissing => "emailMissing",
        SingleSignOnRefusal.EmailNotVerified => "emailNotVerified",
        SingleSignOnRefusal.NoAccount => "noAccount",
        SingleSignOnRefusal.DomainNotAllowed => "domainNotAllowed",
        SingleSignOnRefusal.Disabled => "disabled",
        SingleSignOnRefusal.LinkedElsewhere => "linkedElsewhere",
        _ => "invitationExpired",
    };

    private static async Task<IResult> Get(HttpContext context, EqlioDbContext db, SecretProtector secrets, CancellationToken cancellationToken)
    {
        var settings = await db.SingleSignOnSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return Results.Ok(SingleSignOnSettingsDto.From(settings, secrets, RedirectUri(context)));
    }

    private static async Task<IResult> Update(
        SingleSignOnSettingsRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SecretProtector secrets,
        OidcProvider provider,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (!request.TryValidate(provider.RequireHttps, out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.SingleSignOnSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings?.ClientSecretCipher is not null && valid.ClientSecret is null
            && (settings.DiscoveryUrl != valid.DiscoveryUrl || settings.ClientId != valid.ClientId))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["clientSecret"] = ["Enter the client secret again or remove it: a stored secret is only sent to the provider and client it was entered for."],
            });
        }

        if (valid.LocalSignInDisabled && !(settings?.LocalSignInDisabled ?? false))
        {
            // Turning password sign-in off is only allowed to an owner who has just shown that the provider lets them in.
            if (!valid.Enabled)
            {
                return Results.Conflict(new ErrorCodeDto("notEnabled"));
            }

            string issuer;
            try
            {
                issuer = (await provider.GetConfigurationAsync(valid.DiscoveryUrl, cancellationToken)).Issuer;
            }
            catch (OidcException)
            {
                return Results.Conflict(new ErrorCodeDto("provider"));
            }

            var me = await users.FindByIdAsync(context.CurrentUser().Id.ToString());
            if (me is null || !(await users.GetLoginsAsync(me)).Any(login => login.LoginProvider == SingleSignOnAccounts.LoginProvider(issuer)))
            {
                return Results.Conflict(new ErrorCodeDto("linkFirst"));
            }
        }

        if (settings is null)
        {
            settings = new SingleSignOnSettings { DiscoveryUrl = valid.DiscoveryUrl, ClientId = valid.ClientId };
            db.SingleSignOnSettings.Add(settings);
        }

        var changes = new List<string>();
        if (settings.Enabled != valid.Enabled)
        {
            changes.Add(valid.Enabled ? "turned on" : "turned off");
        }

        if (settings.LocalSignInDisabled != valid.LocalSignInDisabled)
        {
            changes.Add(valid.LocalSignInDisabled ? "password sign-in turned off" : "password sign-in turned on");
        }

        if (valid.ClientSecret is not null)
        {
            changes.Add("client secret changed");
        }

        settings.Enabled = valid.Enabled;
        settings.DiscoveryUrl = valid.DiscoveryUrl;
        settings.ClientId = valid.ClientId;
        settings.Scopes = valid.Scopes;
        settings.SignUp = valid.SignUp;
        settings.AllowedDomains = valid.AllowedDomains;
        settings.RoleClaim = valid.RoleClaim;
        settings.RoleMappings = valid.RoleMappings;
        settings.LocalSignInDisabled = valid.LocalSignInDisabled;
        if (valid.ClientSecret is { } secret)
        {
            settings.ClientSecretCipher = secret.Length == 0 ? null : secrets.Protect(secret, SecretProtector.SingleSignOnClientSecret);
        }

        settings.UpdatedAt = time.GetUtcNow();
        db.Record(context, SecurityEventKind.SingleSignOnChanged, string.Join(", ", [new Uri(valid.DiscoveryUrl).Host, .. changes]));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(SingleSignOnSettingsDto.From(settings, secrets, RedirectUri(context)));
    }

    private static async Task<IResult> Delete(HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (await db.SingleSignOnSettings.ExecuteDeleteAsync(cancellationToken) > 0)
        {
            db.Record(context, SecurityEventKind.SingleSignOnDeleted);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> Test(EqlioDbContext db, OidcProvider provider, CancellationToken cancellationToken)
    {
        var settings = await db.SingleSignOnSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return Results.Conflict(new ErrorCodeDto("notConfigured"));
        }

        try
        {
            var configuration = await provider.GetConfigurationAsync(settings.DiscoveryUrl, cancellationToken, refresh: true);
            return Results.Ok(new SingleSignOnTestDto(true, configuration.Issuer, null));
        }
        catch (OidcException exception)
        {
            return Results.Ok(new SingleSignOnTestDto(false, null, exception.Message));
        }
    }
}

/// <param name="Issuer">The provider's issuer, when the document could be read.</param>
/// <param name="Error">Why it could not, in English.</param>
public record SingleSignOnTestDto(bool Ok, string? Issuer, string? Error);

/// <param name="Configured">A provider is set; without one the other fields are empty.</param>
/// <param name="HasClientSecret">A client secret is stored. The secret itself is never sent back.</param>
/// <param name="ClientSecretUnreadable">A secret is stored but cannot be decrypted (the key ring was lost).</param>
/// <param name="SignUp">closed, open or allowedDomains.</param>
/// <param name="RedirectUri">The address to register at the provider as the redirect (callback) URI.</param>
public record SingleSignOnSettingsDto(
    bool Configured,
    bool Enabled,
    string? DiscoveryUrl,
    string? ClientId,
    bool HasClientSecret,
    bool ClientSecretUnreadable,
    string Scopes,
    SingleSignOnSignUp SignUp,
    IReadOnlyList<string> AllowedDomains,
    string? RoleClaim,
    IReadOnlyList<SingleSignOnRoleMappingDto> RoleMappings,
    bool LocalSignInDisabled,
    string RedirectUri,
    DateTimeOffset? UpdatedAt)
{
    public static SingleSignOnSettingsDto From(SingleSignOnSettings? settings, SecretProtector secrets, string redirectUri) => settings is null
        ? new SingleSignOnSettingsDto(false, false, null, null, false, false, "openid profile email", SingleSignOnSignUp.Closed, [], null, [], false, redirectUri, null)
        : new SingleSignOnSettingsDto(
            true,
            settings.Enabled,
            settings.DiscoveryUrl,
            settings.ClientId,
            settings.ClientSecretCipher is not null,
            settings.ClientSecretCipher is { } cipher && secrets.TryUnprotect(cipher, SecretProtector.SingleSignOnClientSecret) is null,
            settings.Scopes,
            settings.SignUp,
            settings.AllowedDomains,
            settings.RoleClaim,
            settings.RoleMappings.Select(m => new SingleSignOnRoleMappingDto(m.Value, m.Role)).ToList(),
            settings.LocalSignInDisabled,
            redirectUri,
            settings.UpdatedAt);
}

/// <param name="Role">viewer, member or admin.</param>
public record SingleSignOnRoleMappingDto(string Value, UserRole Role);

/// <summary>
/// The body of <c>PUT /api/settings/sso</c>. <see cref="ClientSecret"/> left out (or null) keeps the stored secret,
/// an empty string removes it, any other value replaces it.
/// </summary>
/// <param name="DiscoveryUrl">The issuer or its discovery document; <c>/.well-known/openid-configuration</c> is added when missing.</param>
/// <param name="Scopes">Space-separated; <c>openid</c> is added when missing. <c>openid profile email</c> when empty.</param>
/// <param name="SignUp">closed (the default), open or allowedDomains.</param>
public record SingleSignOnSettingsRequest(
    bool Enabled,
    string? DiscoveryUrl,
    string? ClientId,
    string? ClientSecret,
    string? Scopes,
    string? SignUp,
    IReadOnlyList<string>? AllowedDomains,
    string? RoleClaim,
    IReadOnlyList<SingleSignOnRoleMappingRequest>? RoleMappings,
    bool LocalSignInDisabled)
{
    private const string WellKnown = "/.well-known/openid-configuration";

    public static readonly IReadOnlyDictionary<string, SingleSignOnSignUp> SignUps = new Dictionary<string, SingleSignOnSignUp>
    {
        ["closed"] = SingleSignOnSignUp.Closed,
        ["open"] = SingleSignOnSignUp.Open,
        ["allowedDomains"] = SingleSignOnSignUp.AllowedDomains,
    };

    public sealed record Valid(
        bool Enabled,
        string DiscoveryUrl,
        string ClientId,
        string? ClientSecret,
        string Scopes,
        SingleSignOnSignUp SignUp,
        List<string> AllowedDomains,
        string? RoleClaim,
        List<SingleSignOnRoleMapping> RoleMappings,
        bool LocalSignInDisabled);

    public bool TryValidate(bool requireHttps, out Valid valid, out Dictionary<string, string[]> errors)
    {
        errors = [];
        valid = null!;

        var discovery = DiscoveryUrl?.Trim() ?? string.Empty;
        if (discovery.Length > 0 && !discovery.EndsWith(WellKnown, StringComparison.Ordinal))
        {
            discovery = discovery.TrimEnd('/') + WellKnown;
        }

        if (!Uri.TryCreate(discovery, UriKind.Absolute, out var uri)
            || discovery.Length > SingleSignOnSettings.UrlMaxLength
            || !(uri.Scheme == Uri.UriSchemeHttps || (!requireHttps && uri.Scheme == Uri.UriSchemeHttp))
            || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
        {
            errors["discoveryUrl"] = [requireHttps
                ? "Enter the provider's issuer or discovery address, starting with https://."
                : "Enter the provider's issuer or discovery address."];
        }

        var clientId = ClientId?.Trim() ?? string.Empty;
        if (clientId.Length is 0 or > SingleSignOnSettings.ClientIdMaxLength || clientId.Any(char.IsControl))
        {
            errors["clientId"] = ["Enter the client ID the provider gave Eqlio."];
        }

        if (ClientSecret is { Length: > SingleSignOnSettings.ClientSecretMaxLength } || (ClientSecret?.Any(char.IsControl) ?? false))
        {
            errors["clientSecret"] = [$"Use at most {SingleSignOnSettings.ClientSecretMaxLength} characters, without line breaks."];
        }

        var scopes = (Scopes ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToList();
        if (scopes.Count == 0)
        {
            scopes = ["openid", "profile", "email"];
        }
        else if (!scopes.Contains("openid"))
        {
            scopes.Insert(0, "openid");
        }

        var scopeText = string.Join(' ', scopes);
        // RFC 6749 3.3: printable ASCII without the space, quote and backslash.
        if (scopeText.Length > SingleSignOnSettings.ScopesMaxLength || scopes.Any(scope => scope.Any(c => c < 0x21 || c > 0x7E || c is '"' or '\\')))
        {
            errors["scopes"] = ["Separate scopes with spaces; use letters, digits and punctuation only."];
        }

        var signUp = SingleSignOnSignUp.Closed;
        if (SignUp is not null && !SignUps.TryGetValue(SignUp.Trim(), out signUp))
        {
            errors["signUp"] = [$"Choose one of: {string.Join(", ", SignUps.Keys)}."];
        }

        var domains = (AllowedDomains ?? []).Select(d => d?.Trim().TrimStart('@').TrimEnd('.').ToLowerInvariant() ?? string.Empty)
            .Where(d => d.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (domains.Count > SingleSignOnSettings.MaxDomains || domains.Any(d => d.Length > 253 || Uri.CheckHostName(d) != UriHostNameType.Dns || !d.Contains('.')))
        {
            errors["allowedDomains"] = [$"Enter up to {SingleSignOnSettings.MaxDomains} domain names, such as example.org."];
        }
        else if (signUp == SingleSignOnSignUp.AllowedDomains && domains.Count == 0)
        {
            errors["allowedDomains"] = ["Enter at least one domain."];
        }

        var roleClaim = string.IsNullOrWhiteSpace(RoleClaim) ? null : RoleClaim.Trim();
        if (roleClaim is { Length: > SingleSignOnSettings.ClaimMaxLength } || (roleClaim?.Any(c => char.IsControl(c) || char.IsWhiteSpace(c)) ?? false))
        {
            errors["roleClaim"] = [$"Use at most {SingleSignOnSettings.ClaimMaxLength} characters, without spaces."];
        }

        var mappings = new List<SingleSignOnRoleMapping>();
        foreach (var mapping in RoleMappings ?? [])
        {
            var value = mapping.Value?.Trim() ?? string.Empty;
            if (value.Length is 0 or > SingleSignOnSettings.ClaimMaxLength || value.Any(char.IsControl)
                || mapping.Role is not (UserRole.Viewer or UserRole.Member or UserRole.Admin))
            {
                errors["roleMappings"] = ["Each mapping needs a group or role value and one of the roles viewer, member or admin; owners are made in Eqlio only."];
                break;
            }

            mappings.Add(new SingleSignOnRoleMapping { Value = value, Role = mapping.Role.Value });
        }

        if (mappings.Count > SingleSignOnSettings.MaxRoleMappings)
        {
            errors["roleMappings"] = [$"Use at most {SingleSignOnSettings.MaxRoleMappings} mappings."];
        }
        else if (mappings.Count > 0 && roleClaim is null)
        {
            errors["roleClaim"] = ["Enter the claim that carries the groups or roles."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        valid = new Valid(Enabled, discovery, clientId, ClientSecret, scopeText, signUp, domains, roleClaim, mappings, LocalSignInDisabled);
        return true;
    }
}

/// <param name="Role">viewer, member or admin.</param>
public record SingleSignOnRoleMappingRequest(string? Value, UserRole? Role);
