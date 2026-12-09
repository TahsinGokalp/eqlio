using System.Security.Claims;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Accounts;

public static class AccountEndpoints
{
    // Serialises first-run setup so two simultaneous requests cannot both create an administrator.
    private const long SetupLockKey = 0x45_71_6C_69_6F_00_01;

    private const string SignInFailed = "The e-mail address or password is incorrect, or the account is temporarily locked.";

    public static void MapAccountEndpoints(this RouteGroupBuilder api)
    {
        var account = api.MapGroup("").WithTags("Account");
        account.MapGet("/session", GetSession).AllowAnonymous()
            .WithSummary("Whether first-run setup is needed, and the signed-in user; also issues the request token")
            .Produces<SessionResponse>();
        account.MapPost("/setup", Setup).AllowAnonymous().RequireRateLimiting(AccountServices.AttemptsPolicy)
            .WithSummary("Create the first user, an owner, and sign in")
            .Produces<AccountUser>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var auth = account.MapGroup("/auth");
        auth.MapPost("/login", Login).AllowAnonymous().RequireRateLimiting(AccountServices.AttemptsPolicy)
            .WithSummary("Sign in with e-mail address and password; sets the session cookie")
            .Produces<AccountUser>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        auth.MapPost("/logout", Logout).RequireRole(UserRole.Viewer)
            .WithSummary("Sign out; every session of the user ends within a minute")
            .Produces(StatusCodes.Status204NoContent);

        // A leaked API token must not be enough to take the account over.
        auth.MapPost("/password", ChangePassword).RequireRole(UserRole.Viewer).RequireRateLimiting(AccountServices.AttemptsPolicy)
            .AddEndpointFilter(ApiTokenEndpoints.SessionOnly)
            .WithSummary("Change the password (session only); other sessions end within a minute")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var notifications = account.MapGroup("/account/notifications");
        notifications.MapGet("", GetNotifications).RequireRole(UserRole.Viewer)
            .WithSummary("The signed-in user's e-mails: about issues assigned to them or comments that mention them, and the weekly digest")
            .Produces<NotificationSettingsDto>();
        notifications.MapPut("", SetNotifications).RequireRole(UserRole.Viewer)
            .WithSummary("Turn the e-mails about issues and the weekly digest on or off, and choose their language and the digest's projects")
            .Produces<NotificationSettingsDto>()
            .ProducesValidationProblem();
    }

    private static async Task<IResult> GetNotifications(HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var id = context.CurrentUser().Id;
        var user = await db.Users.AsNoTracking().FirstAsync(u => u.Id == id, cancellationToken);
        return Results.Ok(await NotificationSettingsDto.FromAsync(user, db, cancellationToken));
    }

    private static async Task<IResult> SetNotifications(
        NotificationSettingsRequest request, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Issues is null)
        {
            errors["issues"] = ["Give true or false."];
        }

        if (request.Language is not null && !Eqlio.Core.Localization.InterfaceLanguages.IsSupported(request.Language))
        {
            errors["language"] = [$"Use one of: {string.Join(", ", Eqlio.Core.Localization.InterfaceLanguages.All)}."];
        }

        var projects = request.DigestProjects?.Distinct().ToList();
        if (projects is { Count: > MaxDigestProjects })
        {
            errors["digestProjects"] = [$"Choose at most {MaxDigestProjects} projects, or none for all of them."];
        }
        else if (projects is { Count: > 0 } &&
                 await db.Projects.CountAsync(p => projects.Contains(p.Id), cancellationToken) != projects.Count)
        {
            errors["digestProjects"] = ["One of the projects does not exist."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var id = context.CurrentUser().Id;
        var user = await db.Users.FirstAsync(u => u.Id == id, cancellationToken);
        user.IssueNotifications = request.Issues!.Value;
        if (request.Language is not null)
        {
            user.MailLanguage = request.Language;
        }

        if (request.Digest is { } digest)
        {
            user.WeeklyDigest = digest;
        }

        if (request.DigestWhenQuiet is { } quiet)
        {
            user.DigestWhenQuiet = quiet;
        }

        if (projects is not null)
        {
            user.DigestProjects = projects;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await NotificationSettingsDto.FromAsync(user, db, cancellationToken));
    }

    /// <summary>The most projects a weekly digest can be limited to; more than that is close enough to all of them.</summary>
    public const int MaxDigestProjects = 200;

    /// <summary>
    /// Tells the interface whether setup is still needed and who is signed in, and hands out a request token.
    /// </summary>
    private static async Task<IResult> GetSession(
        HttpContext context,
        UserManager<EqlioUser> users,
        EqlioDbContext db,
        CancellationToken cancellationToken)
    {
        var sso = await db.SingleSignOnSettings.AsNoTracking()
            .Select(s => new { s.Enabled, s.LocalSignInDisabled })
            .FirstOrDefaultAsync(cancellationToken);
        var saml = await db.SamlSettings.AsNoTracking()
            .Select(s => new { s.Enabled, s.LocalSignInDisabled })
            .FirstOrDefaultAsync(cancellationToken);
        var ldap = await db.LdapSettings.AsNoTracking()
            .Select(s => new { s.Enabled, s.LocalSignInDisabled })
            .FirstOrDefaultAsync(cancellationToken);
        var setupRequired = !await users.Users.AnyAsync(cancellationToken);
        var user = context.User.Identity?.IsAuthenticated == true ? await users.GetUserAsync(context.User) : null;
        if (user?.DisabledAt is not null)
        {
            user = null;
        }

        context.IssueRequestToken();
        return Results.Ok(new SessionResponse(
            setupRequired,
            user is null ? null : AccountUser.From(user),
            new SignInMethods(
                !(sso?.LocalSignInDisabled ?? false) && !(saml?.LocalSignInDisabled ?? false) && !(ldap?.LocalSignInDisabled ?? false),
                sso?.Enabled ?? false,
                saml?.Enabled ?? false,
                ldap?.Enabled ?? false)));
    }

    private static async Task<IResult> Setup(
        SetupRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SignInManager<EqlioUser> signIn,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({SetupLockKey})", cancellationToken);

        if (await users.Users.AnyAsync(cancellationToken))
        {
            return Results.Problem(
                title: "Setup has already been completed.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var email = request.Email?.Trim();
        if (!IsEmail(email))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["email"] = ["Enter a valid e-mail address."],
            });
        }

        var user = new EqlioUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            CreatedAt = DateTimeOffset.UtcNow,
            Role = UserRole.Owner,
        };

        var result = await users.CreateAsync(user, request.Password ?? string.Empty);
        if (!result.Succeeded)
        {
            return ToValidationProblem(result, "password");
        }

        await transaction.CommitAsync(cancellationToken);

        await SignInAsync(context, signIn, user);
        db.Record(context, SecurityEventKind.SignedIn, "first-run setup", target: user, actor: user);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created("/api/session", AccountUser.From(user));
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SignInManager<EqlioUser> signIn,
        IPasswordHasher<EqlioUser> hasher,
        AttemptTracker attempts,
        IOptions<AccountOptions> options)
    {
        if (!await SingleSignOnAccounts.LocalSignInAllowedAsync(db, context.RequestAborted))
        {
            return SingleSignOnAccounts.LocalSignInDisabled();
        }

        var email = request.Email?.Trim();
        var password = request.Password ?? string.Empty;
        var account = string.IsNullOrEmpty(email) ? null : await users.FindByEmailAsync(email);
        var user = account;
        if (user is { DisabledAt: not null } or { PasswordHash: null })
        {
            // Disabled accounts and invitations not yet accepted cannot sign in; they get the same answer as a wrong password.
            user = null;
        }

        // Failed passwords lock this client address out of the account; other addresses are not affected.
        var limits = options.Value;
        var attemptKey = user is null ? null : $"sign-in:{context.Connection.RemoteIpAddress}:{user.Id}";
        if (user is null || attempts.IsBlocked(attemptKey!, limits.MaxFailedAttempts))
        {
            // Spend about as long as a real check, so response time does not reveal which addresses exist.
            hasher.VerifyHashedPassword(new EqlioUser(), DummyHash.Get(hasher), password);
            var reason = account switch
            {
                null => "unknown account",
                { DisabledAt: not null } => "account disabled",
                { PasswordHash: null } => "invitation not accepted",
                _ => "too many attempts",
            };
            await RecordFailedSignInAsync(context, db, account, email, reason);
            return SignInFailedResult();
        }

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            attempts.RecordFailure(attemptKey!, limits.MaxFailedAttempts, limits.LockoutDuration, limits.LockoutDuration);
            await RecordFailedSignInAsync(context, db, user, email, result.IsLockedOut ? "account locked" : "wrong password");
            return SignInFailedResult();
        }

        attempts.Reset(attemptKey!);
        await SignInAsync(context, signIn, user);
        db.Record(context, SecurityEventKind.SignedIn, "password", target: user, actor: user);
        await db.SaveChangesAsync(context.RequestAborted);
        return Results.Ok(AccountUser.From(user));
    }

    /// <summary>
    /// Records a failed sign-in. The address typed is kept only when it is an e-mail address, so a password typed into
    /// the wrong field never reaches the log; the password itself never does.
    /// </summary>
    private static async Task RecordFailedSignInAsync(HttpContext context, EqlioDbContext db, EqlioUser? account, string? email, string reason)
    {
        var entry = db.Record(context, SecurityEventKind.SignInFailed, reason, target: account);
        if (account is null)
        {
            entry.TargetEmail = IsEmail(email) ? email : null;
        }

        await db.SaveChangesAsync(context.RequestAborted);
    }

    private static async Task<IResult> Logout(HttpContext context, UserManager<EqlioUser> users, SignInManager<EqlioUser> signIn)
    {
        // A new security stamp makes every session cookie of this user invalid within a minute, including copies of
        // this one; removing the cookie from the browser alone would leave a copied cookie usable until it expires.
        if (context.User.TokenId() is null && await users.GetUserAsync(context.User) is { } user)
        {
            await users.UpdateSecurityStampAsync(user);
        }

        await signIn.SignOutAsync();
        context.User = new ClaimsPrincipal(new ClaimsIdentity());
        context.IssueRequestToken();
        return Results.NoContent();
    }

    private static async Task<IResult> ChangePassword(
        ChangePasswordRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SignInManager<EqlioUser> signIn)
    {
        if (!await SingleSignOnAccounts.LocalSignInAllowedAsync(db, context.RequestAborted))
        {
            return SingleSignOnAccounts.LocalSignInDisabled();
        }

        var user = await users.GetUserAsync(context.User);
        if (user is null)
        {
            return Results.Unauthorized();
        }

        var result = await users.ChangePasswordAsync(user, request.CurrentPassword ?? string.Empty, request.NewPassword ?? string.Empty);
        if (!result.Succeeded)
        {
            return ToValidationProblem(result, "newPassword");
        }

        // The security stamp changed; renew this session so it stays valid while other sessions end.
        await signIn.RefreshSignInAsync(user);
        db.Record(context, SecurityEventKind.PasswordChanged, target: user);
        await db.SaveChangesAsync(context.RequestAborted);
        return Results.NoContent();
    }

    internal static async Task SignInAsync(HttpContext context, SignInManager<EqlioUser> signIn, EqlioUser user, string? authenticationMethod = null)
    {
        await signIn.SignInAsync(user, isPersistent: false, authenticationMethod);

        // The request token is tied to the user, so issue one for the user who just signed in.
        context.User = await signIn.CreateUserPrincipalAsync(user);
        context.IssueRequestToken();
    }

    internal static IResult SignInFailedResult() =>
        Results.Problem(title: SignInFailed, statusCode: StatusCodes.Status401Unauthorized);

    internal static bool IsEmail(string? value) =>
        !string.IsNullOrEmpty(value)
        && value.Length <= 256
        && System.Net.Mail.MailAddress.TryCreate(value, out var address)
        && address.Address == value;

    private static IResult ToValidationProblem(IdentityResult result, string passwordField)
    {
        var errors = result.Errors
            .GroupBy(error => error.Code switch
            {
                nameof(IdentityErrorDescriber.PasswordMismatch) => "currentPassword",
                _ when error.Code.StartsWith("Password", StringComparison.Ordinal) => passwordField,
                _ when error.Code.Contains("Email", StringComparison.Ordinal) || error.Code.Contains("UserName", StringComparison.Ordinal) => "email",
                _ => string.Empty,
            })
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());

        return Results.ValidationProblem(errors);
    }

    private static class DummyHash
    {
        private static string? value;

        public static string Get(IPasswordHasher<EqlioUser> hasher) =>
            value ??= hasher.HashPassword(new EqlioUser(), Guid.NewGuid().ToString());
    }
}

public record SetupRequest(string? Email, string? Password);

public record LoginRequest(string? Email, string? Password);

public record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

/// <param name="Issues">E-mails when an issue is assigned to the user or a comment mentions them; sent only when a mail server is set up.</param>
/// <param name="Language">The language of the user's e-mails: en, tr, de, fr, es, it, nl, pt or pl.</param>
/// <param name="Digest">Whether the user gets the weekly digest.</param>
/// <param name="DigestWhenQuiet">Whether the digest is sent even in a week in which nothing changed.</param>
/// <param name="DigestProjects">The projects the digest covers; empty for every project.</param>
/// <param name="MailConfigured">Whether a mail server is set up; without one no e-mail is sent and the interface hides the digest.</param>
/// <param name="Schedule">When the installation sends the digest.</param>
public record NotificationSettingsDto(
    bool Issues, string Language, bool Digest, bool DigestWhenQuiet, IReadOnlyList<Guid> DigestProjects, bool MailConfigured, DigestScheduleDto Schedule)
{
    public static async Task<NotificationSettingsDto> FromAsync(EqlioUser user, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var schedule = (await db.OrganizationSettings.AsNoTracking().Select(s => s.Digest).FirstOrDefaultAsync(cancellationToken)) ?? new();
        var existing = user.DigestProjects.Count == 0
            ? []
            : await db.Projects.AsNoTracking().Where(p => user.DigestProjects.Contains(p.Id)).Select(p => p.Id).ToListAsync(cancellationToken);
        return new NotificationSettingsDto(
            user.IssueNotifications,
            user.MailLanguage ?? "en",
            user.WeeklyDigest,
            user.DigestWhenQuiet,
            user.DigestProjects.Where(existing.Contains).ToList(),
            await db.MailSettings.AnyAsync(cancellationToken),
            DigestScheduleDto.From(schedule));
    }
}

/// <param name="Day">monday … sunday.</param>
/// <param name="Time">HH:mm in the time zone.</param>
/// <param name="TimeZone">An IANA time zone, for example Europe/Istanbul.</param>
public record DigestScheduleDto(string Day, string Time, string TimeZone)
{
    public static DigestScheduleDto From(Eqlio.Core.Alerts.DigestSchedule schedule) => new(schedule.Day, schedule.Time, schedule.TimeZone);
}

/// <param name="Issues">Turn the e-mails about issues on (true) or off (false).</param>
/// <param name="Language">en, tr, de, fr, es, it, nl, pt or pl; leave out to keep it.</param>
/// <param name="Digest">Turn the weekly digest on or off; leave out to keep it.</param>
/// <param name="DigestWhenQuiet">Send the digest even in a week without changes; leave out to keep it.</param>
/// <param name="DigestProjects">The projects the digest covers, empty for all; leave out to keep them.</param>
public record NotificationSettingsRequest(
    bool? Issues, string? Language = null, bool? Digest = null, bool? DigestWhenQuiet = null, List<Guid>? DigestProjects = null);

/// <param name="Role">What the user may do: owner, admin, member or viewer.</param>
/// <param name="HasPassword">The user can sign in with a password; false for accounts made through single sign-on.</param>
public record AccountUser(Guid Id, string Email, UserRole Role, bool HasPassword)
{
    public static AccountUser From(EqlioUser user) =>
        new(user.Id, user.Email ?? user.UserName ?? string.Empty, user.Role, user.PasswordHash is not null);
}

/// <param name="Local">Signing in with e-mail address and password is allowed.</param>
/// <param name="SingleSignOn">The sign-in page offers the organisation's OpenID Connect provider.</param>
/// <param name="Saml">The sign-in page offers the organisation's SAML identity provider.</param>
/// <param name="Ldap">The sign-in page offers signing in with a directory (LDAP) account.</param>
public record SignInMethods(bool Local, bool SingleSignOn, bool Saml, bool Ldap);

public record SessionResponse(bool SetupRequired, AccountUser? User, SignInMethods SignIn);
