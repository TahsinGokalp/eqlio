using System.Collections.Specialized;
using System.Text.Json;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Accounts;

/// <summary>Sign-in through a SAML 2.0 identity provider, and its settings (see docs/saml.md).</summary>
public static class SamlEndpoints
{
    public const string FlowCookieName = "eqlio.saml";
    private const string FlowCookiePath = "/api/auth/saml";
    private const string FlowPurpose = "Eqlio.Saml.Flow.v1";

    /// <summary>Metadata read from an address is read again when it is older than this, so a new certificate is picked up.</summary>
    public static readonly TimeSpan MetadataRefreshAfter = TimeSpan.FromHours(24);

    public static void MapSamlEndpoints(this RouteGroupBuilder api)
    {
        // Browser navigations, not API calls: they answer with redirects, and the sign-in page shows any error.
        var saml = api.MapGroup("/auth/saml").WithTags("Account").AllowAnonymous().ExcludeFromDescription();
        saml.MapGet("/start", Start);
        saml.MapGet("/metadata", Metadata);

        // Role mapping can make administrators, and local sign-in can be turned off, so only owners change these.
        var settings = api.MapGroup("/settings/saml").WithTags("Single sign-on").RequireRole(UserRole.Owner);
        settings.MapGet("/", Get)
            .WithSummary("The SAML 2.0 identity provider users may sign in with")
            .Produces<SamlSettingsDto>();
        settings.MapPut("/", Update)
            .WithSummary("Set the identity provider from its metadata address or file. Without either the stored metadata stays")
            .Produces<SamlSettingsDto>()
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        settings.MapDelete("/", Delete)
            .WithSummary("Remove the identity provider. Linked accounts stay linked")
            .Produces(StatusCodes.Status204NoContent);
        settings.MapPost("/refresh", Refresh)
            .WithSummary("Read the identity provider's metadata again from its address, for example after a certificate change")
            .Produces<SamlSettingsDto>()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
    }

    /// <summary>
    /// The assertion consumer service. The identity provider's page posts the response here from its own site, so this
    /// endpoint takes no request token; the encrypted flow cookie and the request ID tie the response to this browser.
    /// </summary>
    public static void MapSamlAssertionConsumer(this IEndpointRouteBuilder app) =>
        app.MapPost(SamlProvider.AcsPath, Acs).AllowAnonymous().DisableAntiforgery().ExcludeFromDescription();

    private static string Origin(HttpContext context)
    {
        var publicUrl = context.RequestServices.GetRequiredService<PublicAddress>().Url;
        return string.IsNullOrWhiteSpace(publicUrl)
            ? $"{context.Request.Scheme}://{context.Request.Host}{context.Request.PathBase}"
            : publicUrl.TrimEnd('/');
    }

    /// <summary>Eqlio's entity ID: the address of its metadata.</summary>
    public static string ServiceProviderEntityId(HttpContext context) => Origin(context) + SamlProvider.MetadataPath;

    /// <summary>The address the identity provider posts responses to.</summary>
    public static string AcsUrl(HttpContext context) => Origin(context) + SamlProvider.AcsPath;

    private sealed record Flow(string RequestId, string IdpEntityId, string SpEntityId, string AcsUrl, string ReturnUrl);

    private static IResult Metadata(HttpContext context) =>
        Results.Content(SamlProvider.ServiceProviderMetadata(ServiceProviderEntityId(context), AcsUrl(context)), "application/samlmetadata+xml");

    private static async Task<IResult> Start(
        string? redirect,
        HttpContext context,
        EqlioDbContext db,
        SamlProvider provider,
        IDataProtectionProvider protection,
        IOptions<SingleSignOnOptions> options,
        TimeProvider time,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var logger = loggers.CreateLogger(typeof(SamlEndpoints));
        var settings = await db.SamlSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is not { Enabled: true })
        {
            return SingleSignOnEndpoints.Failed("notConfigured");
        }

        await RefreshWhenOldAsync(settings, db, provider, time, logger, cancellationToken);

        SamlIdentityProvider idp;
        try
        {
            idp = provider.ReadMetadata(settings.MetadataXml);
        }
        catch (SamlException exception)
        {
            logger.LogWarning("SAML sign-in could not start: {Error}", exception.Message);
            return SingleSignOnEndpoints.Failed("provider");
        }

        var spEntityId = ServiceProviderEntityId(context);
        var acsUrl = AcsUrl(context);
        var (location, requestId) = SamlProvider.AuthenticationRequest(idp, spEntityId, acsUrl);
        var flow = new Flow(requestId, idp.EntityId, spEntityId, acsUrl, SingleSignOnEndpoints.SafeReturnUrl(redirect));

        // The identity provider posts the response from its own site, and browsers send a cookie with a cross-site
        // POST only when it is SameSite=None, which they accept only with Secure. Over plain HTTP (a local test
        // provider) the cookie is Lax, which only works when the provider is on the same site.
        var lifetime = options.Value.FlowLifetime;
        var cipher = protection.CreateProtector(FlowPurpose).ToTimeLimitedDataProtector()
            .Protect(JsonSerializer.Serialize(flow), lifetime);
        context.Response.Cookies.Append(FlowCookieName, cipher, FlowCookie(context, lifetime));
        return Results.Redirect(location.OriginalString);
    }

    private static CookieOptions FlowCookie(HttpContext context, TimeSpan? lifetime = null) => new()
    {
        HttpOnly = true,
        Secure = context.Request.IsHttps,
        SameSite = context.Request.IsHttps ? SameSiteMode.None : SameSiteMode.Lax,
        Path = FlowCookiePath,
        MaxAge = lifetime,
    };

    private static async Task<IResult> Acs(
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SignInManager<EqlioUser> signIn,
        SamlProvider provider,
        IDataProtectionProvider protection,
        TimeProvider time,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var logger = loggers.CreateLogger(typeof(SamlEndpoints));
        var flow = ReadFlow(context, protection);
        context.Response.Cookies.Delete(FlowCookieName, FlowCookie(context));
        if (flow is null)
        {
            // Started too long ago, in another browser, or not by us at all (Eqlio does not take unsolicited responses).
            return SingleSignOnEndpoints.Failed("expired");
        }

        var settings = await db.SamlSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is not { Enabled: true } || settings.IdpEntityId != flow.IdpEntityId)
        {
            return SingleSignOnEndpoints.Failed("notConfigured");
        }

        if (!context.Request.HasFormContentType)
        {
            return SingleSignOnEndpoints.Failed("provider", flow.ReturnUrl);
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var fields = new NameValueCollection();
        foreach (var (key, values) in form)
        {
            foreach (var value in values)
            {
                fields.Add(key, value);
            }
        }

        var now = time.GetUtcNow();
        SamlSignIn result;
        try
        {
            var idp = provider.ReadMetadata(settings.MetadataXml);
            result = SamlProvider.ReadResponse(
                fields, idp, flow.SpEntityId, flow.AcsUrl, flow.RequestId,
                new SamlAttributeNames(settings.EmailAttribute, settings.NameAttribute, settings.RoleAttribute, settings.TrustEmail), now);
        }
        catch (SamlStatusException exception)
        {
            logger.LogInformation("The SAML identity provider ended the sign-in: {Status}", exception.Status);
            await RecordFailureAsync(context, db, "provider", cancellationToken);
            return SingleSignOnEndpoints.Failed("provider", flow.ReturnUrl);
        }
        catch (SamlException exception)
        {
            logger.LogWarning("SAML sign-in failed: {Error}", exception.Message);
            await RecordFailureAsync(context, db, "provider", cancellationToken);
            return SingleSignOnEndpoints.Failed("provider", flow.ReturnUrl);
        }

        // Each assertion signs in once, on every copy of the API: its ID is kept until it would be refused as expired.
        await db.SamlAssertionUses.Where(u => u.ExpiresAt < now).ExecuteDeleteAsync(cancellationToken);
        db.SamlAssertionUses.Add(new SamlAssertionUse { Id = SamlProvider.AssertionKey(settings.IdpEntityId, result.AssertionId), ExpiresAt = result.ExpiresAt });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            logger.LogWarning("A SAML assertion from {Issuer} was used again and refused.", settings.IdpEntityId);
            db.ChangeTracker.Clear();
            await RecordFailureAsync(context, db, "replayed", cancellationToken);
            return SingleSignOnEndpoints.Failed("provider", flow.ReturnUrl);
        }

        var identity = result.Identity;
        var (user, refusal) = await SingleSignOnAccounts.ResolveAsync(context, db, users, settings, identity, now);
        if (user is null)
        {
            logger.LogInformation("SAML sign-in of {Subject} ({Name}) at {Issuer} was refused: {Refusal}", identity.Subject, result.Name, identity.Issuer, refusal);
            db.ChangeTracker.Clear();
            var refused = db.Record(context, SecurityEventKind.SignInFailed, $"SAML: {SingleSignOnEndpoints.Code(refusal!.Value)}");
            refused.TargetEmail = identity.Email is { Length: <= SecurityEvent.EmailMaxLength } address ? address : null;
            await db.SaveChangesAsync(cancellationToken);
            return SingleSignOnEndpoints.Failed(SingleSignOnEndpoints.Code(refusal!.Value), flow.ReturnUrl);
        }

        db.Record(context, SecurityEventKind.SignedIn, "SAML", target: user, actor: user);
        await db.SaveChangesAsync(cancellationToken);
        await signIn.SignInAsync(user, isPersistent: false, authenticationMethod: "saml");
        return Results.Redirect(flow.ReturnUrl);
    }

    private static async Task RecordFailureAsync(HttpContext context, EqlioDbContext db, string code, CancellationToken cancellationToken)
    {
        db.Record(context, SecurityEventKind.SignInFailed, $"SAML: {code}");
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

    /// <summary>Reads metadata from its address again once a day; when that fails the stored metadata keeps working.</summary>
    private static async Task RefreshWhenOldAsync(
        SamlSettings settings, EqlioDbContext db, SamlProvider provider, TimeProvider time, ILogger logger, CancellationToken cancellationToken)
    {
        if (settings.MetadataUrl is not { } url || time.GetUtcNow() - settings.MetadataReadAt < MetadataRefreshAfter)
        {
            return;
        }

        try
        {
            var xml = await provider.FetchMetadataAsync(url, cancellationToken);
            var idp = provider.ReadMetadata(xml);
            if (idp.EntityId != settings.IdpEntityId)
            {
                throw new SamlException($"The metadata now names another entity ID ({idp.EntityId}); change it under Single sign-on.");
            }

            settings.MetadataXml = xml;
            settings.MetadataReadAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (SamlException exception)
        {
            logger.LogWarning("The SAML metadata could not be read again; the stored metadata is used: {Error}", exception.Message);
        }
    }

    private static async Task<IResult> Get(HttpContext context, EqlioDbContext db, SamlProvider provider, CancellationToken cancellationToken)
    {
        var settings = await db.SamlSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return Results.Ok(SamlSettingsDto.From(settings, provider, context));
    }

    private static async Task<IResult> Update(
        SamlSettingsRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SamlProvider provider,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (!request.TryValidate(provider.RequireHttps, out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.SamlSettings.FirstOrDefaultAsync(cancellationToken);
        string? metadataXml = null;
        if (valid.MetadataXml is not null)
        {
            metadataXml = valid.MetadataXml;
        }
        else if (valid.MetadataUrl is not null && (settings is null || settings.MetadataUrl != valid.MetadataUrl))
        {
            try
            {
                metadataXml = await provider.FetchMetadataAsync(valid.MetadataUrl, cancellationToken);
            }
            catch (SamlException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["metadataUrl"] = [exception.Message] });
            }
        }
        else if (settings is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["metadataUrl"] = ["Enter the identity provider's metadata address or upload its metadata file."],
            });
        }

        SamlIdentityProvider idp;
        try
        {
            idp = provider.ReadMetadata(metadataXml ?? settings!.MetadataXml);
        }
        catch (SamlException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [valid.MetadataXml is not null ? "metadataXml" : "metadataUrl"] = [exception.Message],
            });
        }

        if (idp.EntityId.Length > SamlSettings.EntityIdMaxLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["metadataUrl"] = ["The identity provider's entity ID is too long."] });
        }

        if (valid.LocalSignInDisabled && !(settings?.LocalSignInDisabled ?? false))
        {
            // Turning password sign-in off is only allowed to an owner who has just shown that the provider lets them in.
            if (!valid.Enabled)
            {
                return Results.Conflict(new ErrorCodeDto("notEnabled"));
            }

            var me = await users.FindByIdAsync(context.CurrentUser().Id.ToString());
            if (me is null || !(await users.GetLoginsAsync(me)).Any(login => login.LoginProvider == SingleSignOnAccounts.SamlLoginProvider(idp.EntityId)))
            {
                return Results.Conflict(new ErrorCodeDto("linkFirst"));
            }
        }

        var now = time.GetUtcNow();
        if (settings is null)
        {
            settings = new SamlSettings { MetadataXml = metadataXml!, IdpEntityId = idp.EntityId };
            db.SamlSettings.Add(settings);
        }

        var changes = new List<string> { "SAML" };
        if (settings.Enabled != valid.Enabled)
        {
            changes.Add(valid.Enabled ? "turned on" : "turned off");
        }

        if (settings.LocalSignInDisabled != valid.LocalSignInDisabled)
        {
            changes.Add(valid.LocalSignInDisabled ? "password sign-in turned off" : "password sign-in turned on");
        }

        if (metadataXml is not null && metadataXml != settings.MetadataXml)
        {
            changes.Add("metadata changed");
        }

        if (metadataXml is not null)
        {
            settings.MetadataXml = metadataXml;
            settings.MetadataReadAt = now;
            settings.MetadataUrl = valid.MetadataXml is not null ? null : valid.MetadataUrl;
        }

        settings.IdpEntityId = idp.EntityId;
        settings.Enabled = valid.Enabled;
        settings.EmailAttribute = valid.EmailAttribute;
        settings.NameAttribute = valid.NameAttribute;
        settings.RoleAttribute = valid.RoleAttribute;
        settings.TrustEmail = valid.TrustEmail;
        settings.SignUp = valid.SignUp;
        settings.AllowedDomains = valid.AllowedDomains;
        settings.RoleMappings = valid.RoleMappings;
        settings.LocalSignInDisabled = valid.LocalSignInDisabled;
        settings.UpdatedAt = now;
        db.Record(context, SecurityEventKind.SingleSignOnChanged, string.Join(", ", [.. changes, idp.EntityId.Length > 200 ? idp.EntityId[..200] : idp.EntityId]));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(SamlSettingsDto.From(settings, provider, context));
    }

    private static async Task<IResult> Refresh(
        HttpContext context, EqlioDbContext db, SamlProvider provider, TimeProvider time, CancellationToken cancellationToken)
    {
        var settings = await db.SamlSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return Results.Conflict(new ErrorCodeDto("notConfigured"));
        }

        if (settings.MetadataUrl is null)
        {
            return Results.Conflict(new ErrorCodeDto("noAddress"));
        }

        try
        {
            var xml = await provider.FetchMetadataAsync(settings.MetadataUrl, cancellationToken);
            var idp = provider.ReadMetadata(xml);
            if (idp.EntityId != settings.IdpEntityId)
            {
                // Another entity ID would be another provider, whose users are other users; the owner saves that on purpose.
                return Results.Conflict(new ErrorCodeDto("entityIdChanged"));
            }

            if (xml != settings.MetadataXml)
            {
                db.Record(context, SecurityEventKind.SingleSignOnChanged, "SAML, metadata changed");
            }

            settings.MetadataXml = xml;
            settings.MetadataReadAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (SamlException)
        {
            return Results.Conflict(new ErrorCodeDto("provider"));
        }

        return Results.Ok(SamlSettingsDto.From(settings, provider, context));
    }

    private static async Task<IResult> Delete(HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (await db.SamlSettings.ExecuteDeleteAsync(cancellationToken) > 0)
        {
            db.Record(context, SecurityEventKind.SingleSignOnDeleted, "SAML");
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.NoContent();
    }
}

/// <param name="Subject">The certificate's subject.</param>
/// <param name="NotAfter">When the certificate expires; a response signed with it is still checked against it afterwards.</param>
public record SamlCertificateDto(string Subject, string Thumbprint, DateTimeOffset NotAfter);

/// <param name="Configured">An identity provider is set; without one the provider fields are empty.</param>
/// <param name="MetadataUrl">Where the metadata is read from; null when it was uploaded.</param>
/// <param name="MetadataError">Why the stored metadata cannot be used, in English; null when it can.</param>
/// <param name="SignUp">closed, open or allowedDomains.</param>
/// <param name="ServiceProviderEntityId">Eqlio's entity ID, to enter at the identity provider.</param>
/// <param name="AcsUrl">The assertion consumer service address (HTTP-POST binding), to enter at the identity provider.</param>
/// <param name="ServiceProviderMetadataUrl">Eqlio's metadata, which most identity providers can import.</param>
public record SamlSettingsDto(
    bool Configured,
    bool Enabled,
    string? MetadataUrl,
    DateTimeOffset? MetadataReadAt,
    string? IdpEntityId,
    string? SingleSignOnUrl,
    IReadOnlyList<SamlCertificateDto> Certificates,
    bool WantsSignedRequests,
    string? MetadataError,
    string EmailAttribute,
    string? NameAttribute,
    string? RoleAttribute,
    bool TrustEmail,
    SingleSignOnSignUp SignUp,
    IReadOnlyList<string> AllowedDomains,
    IReadOnlyList<SingleSignOnRoleMappingDto> RoleMappings,
    bool LocalSignInDisabled,
    string ServiceProviderEntityId,
    string AcsUrl,
    string ServiceProviderMetadataUrl,
    DateTimeOffset? UpdatedAt)
{
    public static SamlSettingsDto From(SamlSettings? settings, SamlProvider provider, HttpContext context)
    {
        var spEntityId = SamlEndpoints.ServiceProviderEntityId(context);
        var acsUrl = SamlEndpoints.AcsUrl(context);
        if (settings is null)
        {
            return new SamlSettingsDto(false, false, null, null, null, null, [], false, null, "email", null, null, true, SingleSignOnSignUp.Closed, [], [], false,
                spEntityId, acsUrl, spEntityId, null);
        }

        SamlIdentityProvider? idp = null;
        string? error = null;
        try
        {
            idp = provider.ReadMetadata(settings.MetadataXml);
        }
        catch (SamlException exception)
        {
            error = exception.Message;
        }

        return new SamlSettingsDto(
            true,
            settings.Enabled,
            settings.MetadataUrl,
            settings.MetadataReadAt,
            settings.IdpEntityId,
            idp?.SingleSignOnUrl.OriginalString,
            idp?.SigningCertificates.Select(c => new SamlCertificateDto(c.Subject, c.Thumbprint, c.NotAfter.ToUniversalTime())).ToList() ?? [],
            idp?.WantsSignedRequests ?? false,
            error,
            settings.EmailAttribute,
            settings.NameAttribute,
            settings.RoleAttribute,
            settings.TrustEmail,
            settings.SignUp,
            settings.AllowedDomains,
            settings.RoleMappings.Select(m => new SingleSignOnRoleMappingDto(m.Value, m.Role)).ToList(),
            settings.LocalSignInDisabled,
            spEntityId,
            acsUrl,
            spEntityId,
            settings.UpdatedAt);
    }
}

/// <summary>
/// The body of <c>PUT /api/settings/saml</c>. Give <see cref="MetadataXml"/> to upload metadata, or
/// <see cref="MetadataUrl"/> to read it from the provider; with neither the stored metadata stays.
/// </summary>
/// <param name="EmailAttribute">The attribute with the e-mail address; <c>email</c> when empty. An e-mail name ID is used when it is missing.</param>
/// <param name="TrustEmail">The provider checks the addresses it sends; without it an address neither links nor creates an account.</param>
/// <param name="SignUp">closed (the default), open or allowedDomains.</param>
public record SamlSettingsRequest(
    bool Enabled,
    string? MetadataUrl,
    string? MetadataXml,
    string? EmailAttribute,
    string? NameAttribute,
    string? RoleAttribute,
    bool? TrustEmail,
    string? SignUp,
    IReadOnlyList<string>? AllowedDomains,
    IReadOnlyList<SingleSignOnRoleMappingRequest>? RoleMappings,
    bool LocalSignInDisabled)
{
    public sealed record Valid(
        bool Enabled,
        string? MetadataUrl,
        string? MetadataXml,
        string EmailAttribute,
        string? NameAttribute,
        string? RoleAttribute,
        bool TrustEmail,
        SingleSignOnSignUp SignUp,
        List<string> AllowedDomains,
        List<SingleSignOnRoleMapping> RoleMappings,
        bool LocalSignInDisabled);

    public bool TryValidate(bool requireHttps, out Valid valid, out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();
        errors = found;
        valid = null!;

        var url = string.IsNullOrWhiteSpace(MetadataUrl) ? null : MetadataUrl.Trim();
        if (url is not null && (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || url.Length > SamlSettings.UrlMaxLength
            || !(uri.Scheme == Uri.UriSchemeHttps || (!requireHttps && uri.Scheme == Uri.UriSchemeHttp))
            || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment)))
        {
            errors["metadataUrl"] = [requireHttps
                ? "Enter the identity provider's metadata address, starting with https://."
                : "Enter the identity provider's metadata address."];
        }

        var xml = string.IsNullOrWhiteSpace(MetadataXml) ? null : MetadataXml.Trim();
        if (xml is { Length: > SamlSettings.MetadataMaxLength })
        {
            errors["metadataXml"] = ["The metadata file is too large."];
        }

        string? Attribute(string? value, string field)
        {
            var name = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if ((name is not null && name.Length > SamlSettings.AttributeMaxLength) || (name?.Any(c => char.IsControl(c) || char.IsWhiteSpace(c)) ?? false))
            {
                found[field] = [$"Use at most {SamlSettings.AttributeMaxLength} characters, without spaces."];
            }

            return name;
        }

        var email = Attribute(EmailAttribute, "emailAttribute") ?? "email";
        var name = Attribute(NameAttribute, "nameAttribute");
        var (signUp, domains, roleAttribute, mappings) = AccountRulesRequest.Validate(
            SignUp, AllowedDomains, RoleAttribute, RoleMappings, "roleAttribute", errors, SamlSettings.AttributeMaxLength);

        if (errors.Count > 0)
        {
            return false;
        }

        valid = new Valid(Enabled, url, xml, email, name, roleAttribute, TrustEmail ?? true, signUp, domains, mappings, LocalSignInDisabled);
        return true;
    }
}
