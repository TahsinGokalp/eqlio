using System.Security.Cryptography.X509Certificates;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Accounts;

/// <summary>Sign-in with an LDAP directory account (Active Directory, OpenLDAP …), and its settings (see docs/ldap.md).</summary>
public static class LdapEndpoints
{
    /// <summary>The name of the directory in the user's external logins; one directory per installation.</summary>
    public const string LoginProvider = "ldap";

    /// <summary>How the directory is named in the security log and in the user's external logins.</summary>
    public const string Issuer = "LDAP";

    public static void MapLdapEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/ldap/login", Login).WithTags("Account").AllowAnonymous().RequireRateLimiting(AccountServices.AttemptsPolicy)
            .WithSummary("Sign in with a directory user name and password; sets the session cookie. The password is checked by the directory and not stored")
            .Produces<AccountUser>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // Role mapping can make administrators, and local sign-in can be turned off, so only owners change these.
        var settings = api.MapGroup("/settings/ldap").WithTags("Single sign-on").RequireRole(UserRole.Owner);
        settings.MapGet("/", Get)
            .WithSummary("The LDAP directory users may sign in with; the service account's password is never sent back")
            .Produces<LdapSettingsDto>();
        settings.MapPut("/", Update)
            .WithSummary("Set the directory. A service account password left out keeps the stored one")
            .Produces<LdapSettingsDto>()
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        settings.MapDelete("/", Delete)
            .WithSummary("Remove the directory. Linked accounts stay linked")
            .Produces(StatusCodes.Status204NoContent);
        settings.MapPost("/test", Test)
            .WithSummary("Connect to the stored directory and sign in with the service account")
            .Produces<LdapTestDto>()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        settings.MapPost("/test-user", TestUser).RequireRateLimiting(AccountServices.AttemptsPolicy)
            .WithSummary("Look a user up in the stored directory and show their e-mail address, groups and the role they would get; with a password, check it too")
            .Produces<LdapUserTestDto>()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> Login(
        LdapLoginRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SignInManager<EqlioUser> signIn,
        LdapDirectory directory,
        SecretProtector secrets,
        AttemptTracker attempts,
        IOptions<AccountOptions> options,
        TimeProvider time,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var logger = loggers.CreateLogger(typeof(LdapEndpoints));
        var settings = await db.LdapSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is not { Enabled: true })
        {
            return Results.Problem(
                title: "Signing in with a directory account is not set up.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "notConfigured" });
        }

        var userName = request.UserName?.Trim() ?? string.Empty;
        var password = request.Password ?? string.Empty;
        if (!LdapDirectory.IsValidUserName(userName) || password.Length is 0 or > LdapSettings.PasswordMaxLength)
        {
            // An empty password is never sent: the directory would take it as an anonymous bind and say yes.
            await RecordFailureAsync(context, db, password.Length == 0 ? "empty password" : "user name or password not allowed", cancellationToken);
            return AccountEndpoints.SignInFailedResult();
        }

        // The same limits as a password sign-in: failures from one client address lock it out of the user name for a
        // while, and failures from any address lock the user name after many more.
        var limits = options.Value;
        var name = userName.ToLowerInvariant();
        var addressKey = $"ldap-sign-in:{context.Connection.RemoteIpAddress}:{name}";
        var accountKey = $"ldap-account:{name}";
        if (attempts.IsBlocked(addressKey, limits.MaxFailedAttempts) || attempts.IsBlocked(accountKey, limits.AccountLockoutAttempts))
        {
            await RecordFailureAsync(context, db, "too many attempts", cancellationToken);
            return AccountEndpoints.SignInFailedResult();
        }

        if (Connection(settings, secrets) is not { } connection)
        {
            logger.LogWarning("The LDAP service account's password cannot be read (it is missing or the key ring was lost); enter it again.");
            await RecordFailureAsync(context, db, "directory", cancellationToken);
            return DirectoryUnavailable();
        }

        LdapUser found;
        try
        {
            found = await directory.AuthenticateAsync(connection, userName, password, cancellationToken);
        }
        catch (LdapDirectoryException exception) when (exception.Failure == LdapFailure.Directory)
        {
            logger.LogWarning("Directory sign-in could not be checked: {Error}", exception.Message);
            await RecordFailureAsync(context, db, "directory", cancellationToken);
            return DirectoryUnavailable();
        }
        catch (LdapDirectoryException exception)
        {
            attempts.RecordFailure(addressKey, limits.MaxFailedAttempts, limits.LockoutDuration, limits.LockoutDuration);
            attempts.RecordFailure(accountKey, limits.AccountLockoutAttempts, limits.LockoutDuration, limits.LockoutDuration);
            await RecordFailureAsync(
                context, db, exception.Failure == LdapFailure.AccountDisabled ? "account disabled in the directory" : "wrong user name or password", cancellationToken);
            return AccountEndpoints.SignInFailedResult();
        }

        attempts.Reset(addressKey);
        attempts.Reset(accountKey);
        var identity = Identity(settings, found);
        var (user, refusal) = await SingleSignOnAccounts.ResolveAsync(context, db, users, settings, identity, time.GetUtcNow());
        if (user is null)
        {
            logger.LogInformation("Directory sign-in of {Dn} ({Name}) was refused: {Refusal}", found.Dn, found.Name, refusal);
            db.ChangeTracker.Clear();
            var refused = db.Record(context, SecurityEventKind.SignInFailed, $"LDAP: {SingleSignOnEndpoints.Code(refusal!.Value)}");
            refused.TargetEmail = identity.Email is { Length: <= SecurityEvent.EmailMaxLength } address ? address : null;
            await db.SaveChangesAsync(cancellationToken);
            var code = SingleSignOnEndpoints.Code(refusal.Value);
            return Results.Problem(
                title: "The directory account cannot sign in to Eqlio.",
                statusCode: StatusCodes.Status403Forbidden,
                extensions: new Dictionary<string, object?> { ["code"] = code });
        }

        db.Record(context, SecurityEventKind.SignedIn, "LDAP", target: user, actor: user);
        await db.SaveChangesAsync(cancellationToken);
        await AccountEndpoints.SignInAsync(context, signIn, user, "ldap");
        return Results.Ok(AccountUser.From(user));
    }

    private static ProviderIdentity Identity(LdapSettings settings, LdapUser user) =>
        new(Issuer, user.Id, user.Email, settings.TrustEmail, user.Groups, LoginProvider);

    private static IResult DirectoryUnavailable() => Results.Problem(
        title: "The directory could not be reached; try again later.",
        statusCode: StatusCodes.Status503ServiceUnavailable,
        extensions: new Dictionary<string, object?> { ["code"] = "directoryUnavailable" });

    /// <summary>A failed directory sign-in for the security log. Neither the user name nor the password is kept: either may hold the other.</summary>
    private static async Task RecordFailureAsync(HttpContext context, EqlioDbContext db, string reason, CancellationToken cancellationToken)
    {
        db.Record(context, SecurityEventKind.SignInFailed, $"LDAP: {reason}");
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The stored settings with the service account's password decrypted; null when it cannot be read.</summary>
    private static LdapConnectionSettings? Connection(LdapSettings settings, SecretProtector secrets) =>
        settings.BindPasswordCipher is { } cipher && secrets.TryUnprotect(cipher, SecretProtector.LdapBindPassword) is { Length: > 0 } password
            ? LdapConnectionSettings.From(settings, password)
            : null;

    private static async Task<IResult> Get(EqlioDbContext db, SecretProtector secrets, CancellationToken cancellationToken)
    {
        var settings = await db.LdapSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return Results.Ok(LdapSettingsDto.From(settings, secrets));
    }

    private static async Task<IResult> Update(
        LdapSettingsRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SecretProtector secrets,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var settings = await db.LdapSettings.FirstOrDefaultAsync(cancellationToken);
        if (!request.TryValidate(settings?.BindPasswordCipher is not null, out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        if (valid.LocalSignInDisabled && !(settings?.LocalSignInDisabled ?? false))
        {
            // Turning password sign-in off is only allowed to an owner who has just shown that the directory lets them in.
            if (!valid.Enabled)
            {
                return Results.Conflict(new ErrorCodeDto("notEnabled"));
            }

            var me = await users.FindByIdAsync(context.CurrentUser().Id.ToString());
            if (me is null || !(await users.GetLoginsAsync(me)).Any(login => login.LoginProvider == LoginProvider))
            {
                return Results.Conflict(new ErrorCodeDto("linkFirst"));
            }
        }

        var now = time.GetUtcNow();
        if (settings is null)
        {
            settings = new LdapSettings { Host = valid.Host, BindDn = valid.BindDn, SearchBase = valid.SearchBase };
            db.LdapSettings.Add(settings);
        }

        var changes = new List<string> { "LDAP" };
        if (settings.Enabled != valid.Enabled)
        {
            changes.Add(valid.Enabled ? "turned on" : "turned off");
        }

        if (settings.LocalSignInDisabled != valid.LocalSignInDisabled)
        {
            changes.Add(valid.LocalSignInDisabled ? "password sign-in turned off" : "password sign-in turned on");
        }

        if (valid.BindPassword is not null)
        {
            changes.Add("service account password changed");
            settings.BindPasswordCipher = secrets.Protect(valid.BindPassword, SecretProtector.LdapBindPassword);
        }

        if (valid.Security == LdapSecurity.None && settings.Security != LdapSecurity.None)
        {
            changes.Add("encryption turned off");
        }

        if (!valid.VerifyCertificate && settings.VerifyCertificate)
        {
            changes.Add("certificate check turned off");
        }

        settings.Enabled = valid.Enabled;
        settings.Host = valid.Host;
        settings.Port = valid.Port;
        settings.Security = valid.Security;
        settings.VerifyCertificate = valid.VerifyCertificate;
        settings.TrustedCertificate = valid.TrustedCertificate;
        settings.BindDn = valid.BindDn;
        settings.SearchBase = valid.SearchBase;
        settings.UserFilter = valid.UserFilter;
        settings.EmailAttribute = valid.EmailAttribute;
        settings.NameAttribute = valid.NameAttribute;
        settings.TrustEmail = valid.TrustEmail;
        settings.GroupSource = valid.GroupSource;
        settings.GroupAttribute = valid.GroupAttribute;
        settings.GroupSearchBase = valid.GroupSearchBase;
        settings.GroupFilter = valid.GroupFilter;
        settings.SignUp = valid.SignUp;
        settings.AllowedDomains = valid.AllowedDomains;
        settings.RoleMappings = valid.RoleMappings;
        settings.LocalSignInDisabled = valid.LocalSignInDisabled;
        settings.UpdatedAt = now;
        db.Record(context, SecurityEventKind.SingleSignOnChanged, string.Join(", ", [.. changes, $"{valid.Host}:{valid.Port}"]));
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(LdapSettingsDto.From(settings, secrets));
    }

    private static async Task<IResult> Delete(HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (await db.LdapSettings.ExecuteDeleteAsync(cancellationToken) > 0)
        {
            db.Record(context, SecurityEventKind.SingleSignOnDeleted, "LDAP");
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> Test(EqlioDbContext db, LdapDirectory directory, SecretProtector secrets, CancellationToken cancellationToken)
    {
        var settings = await db.LdapSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return Results.Conflict(new ErrorCodeDto("notConfigured"));
        }

        if (Connection(settings, secrets) is not { } connection)
        {
            return Results.Ok(new LdapTestDto(false, "The service account's password cannot be read; enter it again."));
        }

        try
        {
            await directory.TestConnectionAsync(connection, cancellationToken);
            return Results.Ok(new LdapTestDto(true, null));
        }
        catch (LdapDirectoryException exception)
        {
            return Results.Ok(new LdapTestDto(false, exception.Message));
        }
    }

    private static async Task<IResult> TestUser(
        LdapUserTestRequest request, EqlioDbContext db, LdapDirectory directory, SecretProtector secrets, CancellationToken cancellationToken)
    {
        var settings = await db.LdapSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return Results.Conflict(new ErrorCodeDto("notConfigured"));
        }

        var userName = request.UserName?.Trim() ?? string.Empty;
        if (!LdapDirectory.IsValidUserName(userName))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["userName"] = ["Enter a user name."] });
        }

        if (Connection(settings, secrets) is not { } connection)
        {
            return Results.Ok(LdapUserTestDto.Failed("directory", "The service account's password cannot be read; enter it again."));
        }

        var checkPassword = !string.IsNullOrEmpty(request.Password);
        LdapUser user;
        try
        {
            user = checkPassword
                ? await directory.AuthenticateAsync(connection, userName, request.Password!, cancellationToken)
                : await directory.LookUpAsync(connection, userName, cancellationToken);
        }
        catch (LdapDirectoryException exception)
        {
            var code = exception.Failure switch
            {
                LdapFailure.Directory => "directory",
                LdapFailure.AccountDisabled => "disabled",
                _ => checkPassword && exception.Message.StartsWith("The password", StringComparison.Ordinal) ? "wrongPassword" : "notFound",
            };
            return Results.Ok(LdapUserTestDto.Failed(code, exception.Message));
        }

        var identity = Identity(settings, user);
        var role = SingleSignOnAccounts.MappedRole(settings, identity);
        var teams = settings.GroupSource == LdapGroupSource.None
            ? []
            : (await db.Teams.AsNoTracking().Where(t => t.SingleSignOnGroup != null).Select(t => new { t.Name, t.SingleSignOnGroup }).ToListAsync(cancellationToken))
                .Where(t => user.Groups.Contains(t.SingleSignOnGroup!, StringComparer.Ordinal))
                .Select(t => t.Name)
                .Order(StringComparer.CurrentCulture)
                .ToList();
        return Results.Ok(new LdapUserTestDto(true, checkPassword, null, null, user.Dn, user.Email, user.Name, user.Groups, role, teams));
    }
}

public record LdapLoginRequest(string? UserName, string? Password);

public record LdapUserTestRequest(string? UserName, string? Password);

public record LdapTestDto(bool Ok, string? Error);

/// <param name="Found">The user was found (and, with a password, signed in to the directory).</param>
/// <param name="PasswordChecked">A password was given and the directory accepted it.</param>
/// <param name="Failure">notFound, wrongPassword, disabled or directory; null when the user was found.</param>
/// <param name="Error">Why it did not work, in English.</param>
/// <param name="Groups">The group DNs and their common names, as mappings and teams compare them.</param>
/// <param name="Role">The role the groups map to; null when roles are not taken from the directory.</param>
/// <param name="Teams">The teams whose directory group the user holds.</param>
public record LdapUserTestDto(
    bool Found,
    bool PasswordChecked,
    string? Failure,
    string? Error,
    string? Dn,
    string? Email,
    string? Name,
    IReadOnlyList<string> Groups,
    UserRole? Role,
    IReadOnlyList<string> Teams)
{
    public static LdapUserTestDto Failed(string failure, string error) => new(false, false, failure, error, null, null, null, [], null, []);
}

/// <param name="HasBindPassword">A service account password is stored; it is never sent back.</param>
/// <param name="BindPasswordUnreadable">A password is stored but cannot be decrypted any more (the key ring was lost); it must be entered again.</param>
/// <param name="Security">ldaps, startTls or none.</param>
/// <param name="GroupSource">none, attribute or search.</param>
public record LdapSettingsDto(
    bool Configured,
    bool Enabled,
    string? Host,
    int Port,
    LdapSecurity Security,
    bool VerifyCertificate,
    string? TrustedCertificate,
    string? BindDn,
    bool HasBindPassword,
    bool BindPasswordUnreadable,
    string? SearchBase,
    string UserFilter,
    string EmailAttribute,
    string? NameAttribute,
    bool TrustEmail,
    LdapGroupSource GroupSource,
    string GroupAttribute,
    string? GroupSearchBase,
    string GroupFilter,
    SingleSignOnSignUp SignUp,
    IReadOnlyList<string> AllowedDomains,
    IReadOnlyList<SingleSignOnRoleMappingDto> RoleMappings,
    bool LocalSignInDisabled,
    DateTimeOffset? UpdatedAt)
{
    public static LdapSettingsDto From(LdapSettings? settings, SecretProtector secrets)
    {
        if (settings is null)
        {
            var defaults = new LdapSettings { Host = string.Empty, BindDn = string.Empty, SearchBase = string.Empty };
            return new LdapSettingsDto(false, false, null, defaults.Port, defaults.Security, true, null, null, false, false, null, defaults.UserFilter,
                defaults.EmailAttribute, defaults.NameAttribute, true, defaults.GroupSource, defaults.GroupAttribute, null, defaults.GroupFilter,
                SingleSignOnSignUp.Closed, [], [], false, null);
        }

        var unreadable = settings.BindPasswordCipher is { } cipher && secrets.TryUnprotect(cipher, SecretProtector.LdapBindPassword) is null;
        return new LdapSettingsDto(
            true,
            settings.Enabled,
            settings.Host,
            settings.Port,
            settings.Security,
            settings.VerifyCertificate,
            settings.TrustedCertificate,
            settings.BindDn,
            settings.BindPasswordCipher is not null,
            unreadable,
            settings.SearchBase,
            settings.UserFilter,
            settings.EmailAttribute,
            settings.NameAttribute,
            settings.TrustEmail,
            settings.GroupSource,
            settings.GroupAttribute,
            settings.GroupSearchBase,
            settings.GroupFilter,
            settings.SignUp,
            settings.AllowedDomains,
            settings.RoleMappings.Select(m => new SingleSignOnRoleMappingDto(m.Value, m.Role)).ToList(),
            settings.LocalSignInDisabled,
            settings.UpdatedAt);
    }
}

/// <summary>The body of <c>PUT /api/settings/ldap</c>.</summary>
/// <param name="Port">Leave out for the usual port: 636 with ldaps, 389 otherwise.</param>
/// <param name="Security">ldaps (the default), startTls or none. With none passwords cross the network readable.</param>
/// <param name="VerifyCertificate">Check the directory's certificate (the default). Turn off only for testing.</param>
/// <param name="TrustedCertificate">A CA certificate (PEM) to trust for the directory, in addition to the system's; empty for none.</param>
/// <param name="BindPassword">The service account's password; left out keeps the stored one.</param>
/// <param name="UserFilter">Finds one user; must contain {username}, which is replaced by what the user typed, escaped.</param>
/// <param name="GroupSource">none (the default), attribute or search.</param>
/// <param name="GroupFilter">For search: finds the user's groups; {dn} is the user's DN and {username} what they typed, both escaped.</param>
/// <param name="SignUp">closed (the default), open or allowedDomains.</param>
public record LdapSettingsRequest(
    bool Enabled,
    string? Host,
    int? Port,
    string? Security,
    bool? VerifyCertificate,
    string? TrustedCertificate,
    string? BindDn,
    string? BindPassword,
    string? SearchBase,
    string? UserFilter,
    string? EmailAttribute,
    string? NameAttribute,
    bool? TrustEmail,
    string? GroupSource,
    string? GroupAttribute,
    string? GroupSearchBase,
    string? GroupFilter,
    string? SignUp,
    IReadOnlyList<string>? AllowedDomains,
    IReadOnlyList<SingleSignOnRoleMappingRequest>? RoleMappings,
    bool LocalSignInDisabled)
{
    public static readonly IReadOnlyDictionary<string, LdapSecurity> SecurityModes = new Dictionary<string, LdapSecurity>
    {
        ["ldaps"] = LdapSecurity.Ldaps,
        ["startTls"] = LdapSecurity.StartTls,
        ["none"] = LdapSecurity.None,
    };

    public static readonly IReadOnlyDictionary<string, LdapGroupSource> GroupSources = new Dictionary<string, LdapGroupSource>
    {
        ["none"] = LdapGroupSource.None,
        ["attribute"] = LdapGroupSource.Attribute,
        ["search"] = LdapGroupSource.Search,
    };

    public sealed record Valid(
        bool Enabled,
        string Host,
        int Port,
        LdapSecurity Security,
        bool VerifyCertificate,
        string? TrustedCertificate,
        string BindDn,
        string? BindPassword,
        string SearchBase,
        string UserFilter,
        string EmailAttribute,
        string? NameAttribute,
        bool TrustEmail,
        LdapGroupSource GroupSource,
        string GroupAttribute,
        string? GroupSearchBase,
        string GroupFilter,
        SingleSignOnSignUp SignUp,
        List<string> AllowedDomains,
        List<SingleSignOnRoleMapping> RoleMappings,
        bool LocalSignInDisabled);

    // Hiding the password from a printed request (for example in a log line).
    public override string ToString() => $"{nameof(LdapSettingsRequest)} {{ Host = {Host}, Port = {Port}, Security = {Security} }}";

    /// <param name="hasStoredPassword">A service account password is stored, so leaving it out keeps it.</param>
    public bool TryValidate(bool hasStoredPassword, out Valid valid, out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();
        errors = found;
        valid = null!;

        var host = Host?.Trim() ?? string.Empty;
        if (host.Length is 0 or > LdapSettings.HostMaxLength || Uri.CheckHostName(host) == UriHostNameType.Unknown)
        {
            found["host"] = ["Enter the directory server's host name or IP address, without ldap:// or a port."];
        }

        var security = LdapSecurity.Ldaps;
        if (Security is not null && !SecurityModes.TryGetValue(Security.Trim(), out security))
        {
            found["security"] = [$"Choose one of: {string.Join(", ", SecurityModes.Keys)}."];
        }

        var port = Port ?? (security == LdapSecurity.Ldaps ? 636 : 389);
        if (port is < 1 or > 65535)
        {
            found["port"] = ["Enter a port between 1 and 65535."];
        }

        var certificate = string.IsNullOrWhiteSpace(TrustedCertificate) ? null : TrustedCertificate.Trim();
        if (certificate is not null && !IsCertificate(certificate))
        {
            found["trustedCertificate"] = ["Paste one or more CA certificates in PEM format (-----BEGIN CERTIFICATE-----)."];
        }

        string? Dn(string? value, string field, bool required)
        {
            var dn = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if ((dn is null && required) || (dn is not null && (dn.Length > LdapSettings.DnMaxLength || dn.Any(char.IsControl))))
            {
                found[field] = [$"Enter a distinguished name of at most {LdapSettings.DnMaxLength} characters, such as dc=example,dc=org."];
            }

            return dn;
        }

        var bindDn = Dn(BindDn, "bindDn", required: true);
        var searchBase = Dn(SearchBase, "searchBase", required: true);
        var groupSearchBase = Dn(GroupSearchBase, "groupSearchBase", required: false);

        if (BindPassword is { Length: > LdapSettings.PasswordMaxLength } || (BindPassword is not null && BindPassword.Any(char.IsControl)))
        {
            found["bindPassword"] = [$"Use at most {LdapSettings.PasswordMaxLength} characters."];
        }
        else if (string.IsNullOrEmpty(BindPassword) && !hasStoredPassword)
        {
            // Without a password the service account's bind would be anonymous.
            found["bindPassword"] = ["Enter the service account's password."];
        }

        var userFilter = string.IsNullOrWhiteSpace(UserFilter) ? new LdapSettings { Host = "", BindDn = "", SearchBase = "" }.UserFilter : UserFilter.Trim();
        if (!IsFilter(userFilter) || !userFilter.Contains(LdapSettings.UserNamePlaceholder, StringComparison.Ordinal))
        {
            found["userFilter"] = [$"Enter a filter in parentheses that contains {LdapSettings.UserNamePlaceholder}, such as (&(objectClass=person)(uid={LdapSettings.UserNamePlaceholder}))."];
        }

        string? Attribute(string? value, string field, bool required, string? fallback = null)
        {
            var name = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
            if ((name is null && required) || (name is not null && !IsAttributeName(name)))
            {
                found[field] = ["Enter an attribute name, such as mail."];
            }

            return name;
        }

        var email = Attribute(EmailAttribute, "emailAttribute", true, "mail")!;
        var name = Attribute(NameAttribute, "nameAttribute", false);

        var groupSource = LdapGroupSource.None;
        if (GroupSource is not null && !GroupSources.TryGetValue(GroupSource.Trim(), out groupSource))
        {
            found["groupSource"] = [$"Choose one of: {string.Join(", ", GroupSources.Keys)}."];
        }

        var groupAttribute = Attribute(GroupAttribute, "groupAttribute", true, "memberOf")!;
        var groupFilter = string.IsNullOrWhiteSpace(GroupFilter) ? new LdapSettings { Host = "", BindDn = "", SearchBase = "" }.GroupFilter : GroupFilter.Trim();
        if (groupSource == LdapGroupSource.Search && (!IsFilter(groupFilter)
            || !(groupFilter.Contains(LdapSettings.DnPlaceholder, StringComparison.Ordinal) || groupFilter.Contains(LdapSettings.UserNamePlaceholder, StringComparison.Ordinal))))
        {
            found["groupFilter"] = [$"Enter a filter in parentheses that contains {LdapSettings.DnPlaceholder} or {LdapSettings.UserNamePlaceholder}, such as (&(objectClass=groupOfNames)(member={LdapSettings.DnPlaceholder}))."];
        }

        var (signUp, domains, _, mappings) = AccountRulesRequest.Validate(
            SignUp, AllowedDomains, groupSource == LdapGroupSource.None ? null : "groups", RoleMappings, "groupSource", errors);
        if (found.TryGetValue("groupSource", out var groupErrors) && groupErrors is ["Enter the claim or attribute that carries the groups or roles."])
        {
            found["groupSource"] = ["Choose where groups are read from before mapping them to roles."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        valid = new Valid(
            Enabled, host, port, security, VerifyCertificate ?? true, certificate, bindDn!, string.IsNullOrEmpty(BindPassword) ? null : BindPassword,
            searchBase!, userFilter, email, name, TrustEmail ?? true, groupSource, groupAttribute, groupSearchBase, groupFilter, signUp, domains, mappings,
            LocalSignInDisabled);
        return true;
    }

    /// <summary>A filter in parentheses whose parentheses balance; the directory checks the rest when it is tested.</summary>
    public static bool IsFilter(string filter)
    {
        if (filter.Length is < 3 or > LdapSettings.FilterMaxLength || filter[0] != '(' || filter[^1] != ')' || filter.Any(char.IsControl))
        {
            return false;
        }

        var depth = 0;
        for (var i = 0; i < filter.Length; i++)
        {
            switch (filter[i])
            {
                case '\\':
                    i++;
                    break;
                case '(':
                    depth++;
                    break;
                case ')':
                    if (--depth < 0)
                    {
                        return false;
                    }

                    if (depth == 0 && i != filter.Length - 1)
                    {
                        return false;
                    }

                    break;
            }
        }

        return depth == 0;
    }

    /// <summary>An attribute description: a name (<c>mail</c>, <c>sAMAccountName</c>) or an OID, with options such as <c>;binary</c>.</summary>
    public static bool IsAttributeName(string name) =>
        name.Length <= LdapSettings.AttributeMaxLength
        && System.Text.RegularExpressions.Regex.IsMatch(name, @"^([A-Za-z][A-Za-z0-9-]*|[0-9]+(\.[0-9]+)+)(;[A-Za-z0-9-]+)*$");

    private static bool IsCertificate(string pem)
    {
        if (pem.Length > LdapSettings.CertificateMaxLength)
        {
            return false;
        }

        try
        {
            var certificates = new X509Certificate2Collection();
            certificates.ImportFromPem(pem);
            return certificates.Count > 0;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return false;
        }
    }
}
