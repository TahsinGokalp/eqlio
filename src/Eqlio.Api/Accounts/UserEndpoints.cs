using System.Security.Cryptography;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Accounts;

/// <summary>
/// The users of the installation: invitations, roles, disabling and deleting. Administrators invite; only owners
/// change roles and access. The installation always keeps at least one active owner.
/// </summary>
public static class UserEndpoints
{
    /// <summary>How long an invitation link works.</summary>
    public static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    // Serialises changes that could leave the installation without an owner.
    private const long OwnerLockKey = 0x45_71_6C_69_6F_00_02;

    public static void MapUserEndpoints(this RouteGroupBuilder api)
    {
        var users = api.MapGroup("/users").WithTags("Users").RequireRole(UserRole.Admin);
        users.MapGet("/", List)
            .WithSummary("Every user with their role and whether they are active, invited or disabled")
            .Produces<IReadOnlyList<UserDto>>();
        users.MapPost("/", Invite)
            .WithSummary("Invite a user: by e-mail when a mail server is set, otherwise the answer holds a one-time link to pass on")
            .Produces<InvitationDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden);
        users.MapPost("/{id:guid}/invitation", RenewInvitation)
            .WithSummary("Send a new invitation to a user who has not accepted theirs; the old link stops working")
            .Produces<InvitationDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        users.MapPut("/{id:guid}/role", ChangeRole).RequireRole(UserRole.Owner)
            .WithSummary("Change a user's role (owners only); the last owner keeps theirs")
            .Produces<UserDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        users.MapPost("/{id:guid}/disable", Disable).RequireRole(UserRole.Owner)
            .WithSummary("Disable a user (owners only): their sessions and tokens stop working at once")
            .Produces<UserDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        users.MapPost("/{id:guid}/enable", Enable).RequireRole(UserRole.Owner)
            .WithSummary("Enable a disabled user again (owners only)")
            .Produces<UserDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        users.MapDelete("/{id:guid}", Delete).RequireRole(UserRole.Owner)
            .WithSummary("Delete a user and their API tokens (owners only); what they recorded stays without their name")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        api.MapGet("/security-events", Events).RequireRole(UserRole.Admin).WithTags("Users")
            .WithSummary("The latest changes to users, roles and stored secrets, newest first")
            .Produces<IReadOnlyList<SecurityEventDto>>();

        var invitations = api.MapGroup("/invitations").WithTags("Users").AllowAnonymous()
            .RequireRateLimiting(AccountServices.AttemptsPolicy);
        invitations.MapPost("/lookup", Lookup)
            .WithSummary("The e-mail address and role an invitation link is for")
            .Produces<InvitationLookupDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        invitations.MapPost("/accept", Accept)
            .WithSummary("Accept an invitation by choosing a password; signs the new user in")
            .Produces<AccountUser>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> List(HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var me = context.CurrentUser().Id;
        var now = time.GetUtcNow();
        var users = await db.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync(cancellationToken);
        return Results.Ok(users.Select(user => UserDto.From(user, me, now)).ToList());
    }

    private static async Task<IResult> Invite(
        InviteRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim();
        if (!AccountEndpoints.IsEmail(email))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["Enter a valid e-mail address."] });
        }

        if (request.Role is not { } role || !Enum.IsDefined(role))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Choose owner, admin, member or viewer."] });
        }

        // Administrators may invite up to their own role; only an owner makes another owner.
        if (role > context.CurrentUser().Role)
        {
            return RoleMiddleware.Forbidden();
        }

        if (await users.FindByEmailAsync(email!) is not null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["This e-mail address already has an account."] });
        }

        var now = time.GetUtcNow();
        var user = new EqlioUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            CreatedAt = now,
            Role = role,
            InvitedBy = context.CurrentUser().Id,
        };
        var secret = NewInvitation(user, now);
        var result = await users.CreateAsync(user);
        if (!result.Succeeded)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["email"] = result.Errors.Select(error => error.Description).ToArray(),
            });
        }

        db.Record(context, SecurityEventKind.UserInvited, role.Name(), user);
        await db.SaveChangesAsync(cancellationToken);

        var invitation = await DeliverAsync(context, db, user, secret, request.Language, cancellationToken);
        return Results.Created($"/api/users/{user.Id}", invitation with { User = UserDto.From(user, context.CurrentUser().Id, now) });
    }

    private static async Task<IResult> RenewInvitation(
        Guid id,
        RenewInvitationRequest? request,
        HttpContext context,
        EqlioDbContext db,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return Results.NotFound();
        }

        if (user.Role > context.CurrentUser().Role)
        {
            return RoleMiddleware.Forbidden();
        }

        if (user.InvitationHash is null || user.DisabledAt is not null)
        {
            return Results.Problem(title: "Only a user who has not accepted their invitation and is not disabled can get a new one.", statusCode: StatusCodes.Status409Conflict);
        }

        var now = time.GetUtcNow();
        var secret = NewInvitation(user, now);
        db.Record(context, SecurityEventKind.InvitationRenewed, null, user);
        await db.SaveChangesAsync(cancellationToken);

        var invitation = await DeliverAsync(context, db, user, secret, request?.Language, cancellationToken);
        return Results.Ok(invitation with { User = UserDto.From(user, context.CurrentUser().Id, now) });
    }

    private static async Task<IResult> ChangeRole(
        Guid id,
        ChangeRoleRequest request,
        HttpContext context,
        EqlioDbContext db,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (request.Role is not { } role || !Enum.IsDefined(role))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Choose owner, admin, member or viewer."] });
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({OwnerLockKey})", cancellationToken);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return Results.NotFound();
        }

        if (user.Role == role)
        {
            return Results.Ok(UserDto.From(user, context.CurrentUser().Id, time.GetUtcNow()));
        }

        if (role != UserRole.Owner && await IsLastOwnerAsync(db, user, cancellationToken))
        {
            return LastOwner();
        }

        var detail = $"{user.Role.Name()} → {role.Name()}";
        user.Role = role;
        db.Record(context, SecurityEventKind.RoleChanged, detail, user);
        await db.SaveChangesAsync(cancellationToken);
        // An administrator who becomes a member or viewer no longer works on the projects of teams they are not in.
        await IssueAssignments.ReleaseWithoutAccessAsync(
            db, user.Id, null, context.CurrentUser().Id, time.GetUtcNow(), cancellationToken, teamProjectsOnly: true);
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(UserDto.From(user, context.CurrentUser().Id, time.GetUtcNow()));
    }

    private static async Task<IResult> Disable(
        Guid id,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({OwnerLockKey})", cancellationToken);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return Results.NotFound();
        }

        var now = time.GetUtcNow();
        if (user.DisabledAt is null)
        {
            if (await IsLastOwnerAsync(db, user, cancellationToken))
            {
                return LastOwner();
            }

            user.DisabledAt = now;
            // Sessions also end through the new security stamp; the role check refuses them at once in any case.
            user.SecurityStamp = Guid.NewGuid().ToString("N").ToUpperInvariant();
            db.Record(context, SecurityEventKind.UserDisabled, null, user);
            await db.SaveChangesAsync(cancellationToken);
            await IssueAssignments.ReleaseAsync(db, user.Id, IssueStatusCause.AccountDisabled, context.CurrentUser().Id, now, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(UserDto.From(user, context.CurrentUser().Id, now));
    }

    private static async Task<IResult> Enable(Guid id, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return Results.NotFound();
        }

        if (user.DisabledAt is not null)
        {
            user.DisabledAt = null;
            db.Record(context, SecurityEventKind.UserEnabled, null, user);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(UserDto.From(user, context.CurrentUser().Id, time.GetUtcNow()));
    }

    private static async Task<IResult> Delete(Guid id, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({OwnerLockKey})", cancellationToken);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null)
        {
            return Results.NotFound();
        }

        if (await IsLastOwnerAsync(db, user, cancellationToken))
        {
            return LastOwner();
        }

        await IssueAssignments.ReleaseAsync(
            db, user.Id, IssueStatusCause.AccountDeleted, context.CurrentUser().Id, context.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow(),
            cancellationToken);
        db.Record(context, SecurityEventKind.UserDeleted, user.Role.Name(), user);
        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);
        await db.SecurityEvents
            .Where(e => e.ActorId == id || e.TargetUserId == id)
            .ExecuteUpdateAsync(set => set
                .SetProperty(e => e.ActorId, e => e.ActorId == id ? null : e.ActorId)
                .SetProperty(e => e.TargetUserId, e => e.TargetUserId == id ? null : e.TargetUserId), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> Events(EqlioDbContext db, int? limit, CancellationToken cancellationToken)
    {
        var take = Math.Clamp(limit ?? 100, 1, 500);
        var events = await db.SecurityEvents
            .AsNoTracking()
            .OrderByDescending(e => e.Id)
            .Take(take)
            .Select(e => new SecurityEventDto(e.Id, e.At, e.Kind, e.ActorEmail, e.TargetEmail, e.ProjectId, e.Detail))
            .ToListAsync(cancellationToken);
        return Results.Ok(events);
    }

    private static async Task<IResult> Lookup(InvitationTokenRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var user = await FindInvitedAsync(db, request.Token, time.GetUtcNow(), cancellationToken);
        return user is null
            ? InvitationNotFound()
            : Results.Ok(new InvitationLookupDto(user.Email ?? string.Empty, user.Role));
    }

    private static async Task<IResult> Accept(
        AcceptInvitationRequest request,
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SignInManager<EqlioUser> signIn,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var user = await FindInvitedAsync(db, request.Token, time.GetUtcNow(), cancellationToken);
        if (user is null)
        {
            return InvitationNotFound();
        }

        if (!await SingleSignOnAccounts.LocalSignInAllowedAsync(db, cancellationToken))
        {
            // The invited user accepts by signing in through the provider with the invited address.
            return SingleSignOnAccounts.LocalSignInDisabled();
        }

        var password = request.Password ?? string.Empty;
        var refused = new List<string>();
        foreach (var validator in users.PasswordValidators)
        {
            var check = await validator.ValidateAsync(users, user, password);
            refused.AddRange(check.Errors.Select(error => error.Description));
        }

        if (refused.Count > 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["password"] = refused.ToArray() });
        }

        // Clearing the invitation before the password is set makes the link single-use even if two requests race.
        var claimed = await db.Users
            .Where(u => u.Id == user.Id && u.InvitationHash == user.InvitationHash && u.PasswordHash == null)
            .ExecuteUpdateAsync(set => set
                .SetProperty(u => u.InvitationHash, (string?)null)
                .SetProperty(u => u.InvitationExpiresAt, (DateTimeOffset?)null), cancellationToken);
        if (claimed == 0)
        {
            return InvitationNotFound();
        }

        user = (await users.FindByIdAsync(user.Id.ToString()))!;
        var result = await users.AddPasswordAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("A password that passed validation was refused: " + string.Join(" ", result.Errors.Select(e => e.Code)));
        }

        user.EmailConfirmed = true;
        await users.UpdateAsync(user);
        context.Items[typeof(CurrentUser)] = new CurrentUser(user.Id, user.Email ?? string.Empty, user.Role);
        db.Record(context, SecurityEventKind.InvitationAccepted, null, user);
        await db.SaveChangesAsync(cancellationToken);

        await signIn.SignInAsync(user, isPersistent: false);
        context.User = await signIn.CreateUserPrincipalAsync(user);
        context.IssueRequestToken();
        return Results.Ok(AccountUser.From(user));
    }

    private static async Task<EqlioUser?> FindInvitedAsync(EqlioDbContext db, string? token, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 200)
        {
            return null;
        }

        var hash = ApiToken.HashSecret(token);
        return await db.Users.AsNoTracking().FirstOrDefaultAsync(
            u => u.InvitationHash == hash && u.InvitationExpiresAt > now && u.DisabledAt == null && u.PasswordHash == null,
            cancellationToken);
    }

    /// <summary>Whether <paramref name="user"/> is the only owner who can still sign in.</summary>
    private static async Task<bool> IsLastOwnerAsync(EqlioDbContext db, EqlioUser user, CancellationToken cancellationToken) =>
        IsActiveOwner(user)
        && !await db.Users.AnyAsync(
            u => u.Id != user.Id && u.Role == UserRole.Owner && u.DisabledAt == null && u.InvitationHash == null,
            cancellationToken);

    private static bool IsActiveOwner(EqlioUser user) =>
        user.Role == UserRole.Owner && user.DisabledAt is null && user.InvitationHash is null;

    private static IResult LastOwner() => Results.Problem(
        title: "The installation needs at least one active owner. Make another user an owner first.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["code"] = "lastOwner" });

    private static IResult InvitationNotFound() => Results.Problem(
        title: "This invitation link is not valid: it was used, it expired or a newer one was sent.",
        statusCode: StatusCodes.Status404NotFound);

    /// <summary>Gives <paramref name="user"/> a new invitation and returns its secret; any older link stops working.</summary>
    private static string NewInvitation(EqlioUser user, DateTimeOffset now)
    {
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        user.InvitationHash = ApiToken.HashSecret(secret);
        user.InvitationExpiresAt = now.Add(InvitationLifetime);
        return secret;
    }

    /// <summary>
    /// Sends the invitation by e-mail when a mail server is set. The link is in the answer only when it was not sent,
    /// so the person inviting can pass it on themselves.
    /// </summary>
    private static async Task<InvitationDto> DeliverAsync(
        HttpContext context, EqlioDbContext db, EqlioUser user, string secret, string? language, CancellationToken cancellationToken)
    {
        var publicUrl = context.RequestServices.GetRequiredService<PublicAddress>().Url;
        var origin = (publicUrl ?? $"{context.Request.Scheme}://{context.Request.Host}").TrimEnd('/');
        // The secret is in the fragment, so it never reaches a server's access log.
        var link = $"{origin}/invite#{secret}";

        var settings = await db.MailSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return new InvitationDto(null!, Mailed: false, Link: link, MailError: null);
        }

        var secrets = context.RequestServices.GetRequiredService<SecretProtector>();
        string? password = null;
        if (settings.PasswordCipher is { } cipher && (password = secrets.TryUnprotect(cipher, SecretProtector.MailPassword)) is null)
        {
            return new InvitationDto(null!, false, link, "The stored mail password cannot be read; enter it again in the mail settings.");
        }

        try
        {
            var message = AlertMail.Invitation(
                user.Email!, language, context.CurrentUser().Email, user.Role.Name(), link, user.InvitationExpiresAt!.Value);
            await context.RequestServices.GetRequiredService<IMailSender>().SendAsync(settings, password, message, cancellationToken);
            return new InvitationDto(null!, true, null, null);
        }
        catch (MailException exception)
        {
            context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(UserEndpoints))
                .LogWarning("An invitation could not be sent: {Error}", exception.Message);
            return new InvitationDto(null!, false, link, exception.Message);
        }
    }
}

/// <param name="Role">owner, admin, member or viewer. Administrators cannot invite owners.</param>
/// <param name="Language">The language of the invitation e-mail: en, tr, de, fr, es, it, nl, pt or pl.</param>
public record InviteRequest(string? Email, UserRole? Role, string? Language = null);

public record RenewInvitationRequest(string? Language = null);

public record ChangeRoleRequest(UserRole? Role);

public record InvitationTokenRequest(string? Token);

public record AcceptInvitationRequest(string? Token, string? Password);

public record InvitationLookupDto(string Email, UserRole Role);

/// <param name="Mailed">The invitation was sent by e-mail.</param>
/// <param name="Link">The one-time link to pass on, when it was not sent by e-mail; null otherwise.</param>
/// <param name="MailError">Why the e-mail could not be sent, in English, when a mail server is set.</param>
public record InvitationDto(UserDto User, bool Mailed, string? Link, string? MailError);

public enum UserStatus
{
    Active,
    Invited,
    InvitationExpired,
    Disabled,
}

/// <param name="IsYou">The user is the one asking.</param>
public record UserDto(
    Guid Id,
    string Email,
    UserRole Role,
    UserStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DisabledAt,
    DateTimeOffset? InvitationExpiresAt,
    bool IsYou)
{
    public static UserDto From(EqlioUser user, Guid me, DateTimeOffset now) => new(
        user.Id,
        user.Email ?? user.UserName ?? string.Empty,
        user.Role,
        user.DisabledAt is not null ? UserStatus.Disabled
            : user.InvitationHash is null ? UserStatus.Active
            : user.InvitationExpiresAt > now ? UserStatus.Invited
            : UserStatus.InvitationExpired,
        user.CreatedAt,
        user.DisabledAt,
        user.InvitationHash is null ? null : user.InvitationExpiresAt,
        user.Id == me);
}

/// <param name="ActorEmail">Who made the change.</param>
/// <param name="TargetEmail">The user the change was about.</param>
/// <param name="Detail">What changed, in English; never a secret.</param>
public record SecurityEventDto(
    long Id,
    DateTimeOffset At,
    SecurityEventKind Kind,
    string? ActorEmail,
    string? TargetEmail,
    Guid? ProjectId,
    string? Detail);
