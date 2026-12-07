using System.Security.Claims;
using Eqlio.Api.Teams;
using Eqlio.Core.Accounts;
using Eqlio.Core.Teams;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Accounts;

/// <summary>The lowest role an endpoint is open to. An endpoint's own value wins over its group's.</summary>
public sealed record RequiredRole(UserRole Minimum);

/// <summary>
/// The signed-in user as the database has them now, read once per request by <see cref="RoleMiddleware"/>.
/// <see cref="Role"/> is what they may do in this request: inside a team's project it is the role their team role
/// stands for. <see cref="InstallationRole"/> is their role in the installation.
/// </summary>
public sealed record CurrentUser(Guid Id, string Email, UserRole Role)
{
    public UserRole InstallationRole { get; init; } = Role;
}

public static class Roles
{
    /// <summary>Opens the endpoint, or every endpoint of the group, to <paramref name="minimum"/> and the roles above it.</summary>
    public static TBuilder RequireRole<TBuilder>(this TBuilder builder, UserRole minimum)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new RequiredRole(minimum));

    /// <summary>
    /// The lowest role for an endpoint: the one it names, otherwise viewer for reading (GET, HEAD) and member for
    /// everything else. Every endpoint that changes settings, secrets or users names a higher role.
    /// </summary>
    public static UserRole Minimum(Endpoint? endpoint, string method) =>
        endpoint?.Metadata.GetMetadata<RequiredRole>()?.Minimum
        ?? (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)
            ? UserRole.Viewer
            : UserRole.Member);

    /// <summary>The signed-in user, after <see cref="RoleMiddleware"/> has run.</summary>
    public static CurrentUser CurrentUser(this HttpContext context) =>
        context.Items[typeof(CurrentUser)] as CurrentUser
        ?? throw new InvalidOperationException("The role check has not run for this request.");

    /// <summary>The id of the signed-in user from the request's claims.</summary>
    public static Guid? UserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string Name(this UserRole role) => role switch
    {
        UserRole.Owner => "owner",
        UserRole.Admin => "admin",
        UserRole.Member => "member",
        _ => "viewer",
    };
}

/// <summary>
/// Checks every request to an endpoint that needs a signed-in user against the user's role, before anything of the
/// request is read. The role is read from the database on each request, so a changed role, a disabled account and a
/// token of a user whose role went down all take effect at once; a token carries no role of its own and can never
/// do more than its user.
/// </summary>
public class RoleMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, EqlioDbContext db)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint is null
            || endpoint.Metadata.GetMetadata<IAuthorizeData>() is null
            || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await next(context);
            return;
        }

        if (context.User.UserId() is not { } userId)
        {
            await Results.Unauthorized().ExecuteAsync(context);
            return;
        }

        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId && u.DisabledAt == null)
            .Select(u => new { u.Email, u.Role })
            .FirstOrDefaultAsync(context.RequestAborted);
        if (user is null)
        {
            // Deleted or disabled since the session or token was issued.
            await Results.Problem(title: "This account is disabled or no longer exists.", statusCode: StatusCodes.Status401Unauthorized)
                .ExecuteAsync(context);
            return;
        }

        var current = new CurrentUser(userId, user.Email ?? string.Empty, user.Role);
        context.Items[typeof(CurrentUser)] = current;

        // Inside a team's project the team role decides; a project of another team is answered as if it did not exist.
        var role = user.Role;
        if (!ProjectAccess.SeesEverything(user.Role)
            && ProjectScope.Of(endpoint) is { } scope
            && await ProjectScope.TeamOfAsync(db, scope.Kind, context.GetRouteValue(scope.Parameter)?.ToString(), context.RequestAborted) is (true, var teamId))
        {
            if ((await context.ProjectAccessAsync()).RoleIn(teamId) is not { } projectRole)
            {
                await ProjectScope.Hidden().ExecuteAsync(context);
                return;
            }

            role = projectRole;
        }
        else if (!ProjectAccess.SeesEverything(user.Role) && endpoint.Metadata.GetMetadata<ChecksProjectRoles>() is not null)
        {
            var teams = (await context.ProjectAccessAsync()).Teams.Values;
            role = teams.Select(ProjectAccess.ToUserRole).Append(user.Role).Max();
        }

        if (role < Roles.Minimum(endpoint, context.Request.Method))
        {
            await Forbidden().ExecuteAsync(context);
            return;
        }

        context.Items[typeof(CurrentUser)] = current with { Role = role };
        await next(context);
    }

    public static IResult Forbidden() => Results.Problem(
        title: "Your role does not allow this.",
        statusCode: StatusCodes.Status403Forbidden,
        extensions: new Dictionary<string, object?> { ["code"] = "role" });
}

/// <summary>Writes audit log entries (<see cref="SecurityEvent"/>s) for the signed-in user or API token.</summary>
public static class SecurityLog
{
    /// <summary>
    /// Adds an entry to <paramref name="db"/>; it is saved with the change it records. The actor is the signed-in
    /// user (and the token the request was signed with), or <paramref name="actor"/> for a sign-in. The client's
    /// address is kept unless the audit log is set not to keep addresses (see <c>EqlioDbContext.SaveChangesAsync</c>).
    /// </summary>
    public static SecurityEvent Record(
        this EqlioDbContext db,
        HttpContext context,
        SecurityEventKind kind,
        string? detail = null,
        EqlioUser? target = null,
        Guid? projectId = null,
        string? recordType = null,
        string? recordId = null,
        (string? Before, string? After) changes = default,
        EqlioUser? actor = null)
    {
        var current = context.Items[typeof(CurrentUser)] as CurrentUser;
        var tokenId = context.User.TokenId();
        var tokenName = tokenId is null ? null : context.User.FindFirstValue(ApiTokenDefaults.TokenNameClaim);
        var entry = new SecurityEvent
        {
            At = context.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow(),
            Kind = kind,
            ActorId = actor?.Id ?? current?.Id,
            ActorEmail = Limit(actor?.Email ?? current?.Email, SecurityEvent.EmailMaxLength),
            ActorTokenId = tokenId,
            ActorTokenName = Limit(tokenName, SecurityEvent.TokenNameMaxLength),
            IpAddress = Address(context),
            TargetUserId = target?.Id,
            TargetEmail = Limit(target?.Email, SecurityEvent.EmailMaxLength),
            ProjectId = projectId,
            RecordType = recordType ?? (target is null ? null : "user"),
            RecordId = Limit(recordId ?? target?.Id.ToString(), SecurityEvent.RecordIdMaxLength),
            Before = changes.Before,
            After = changes.After,
            Detail = Limit(detail, SecurityEvent.DetailMaxLength),
        };
        db.SecurityEvents.Add(entry);
        return entry;
    }

    /// <summary>The client's address as the forwarded headers give it; IPv4 addresses in IPv6 form are written as IPv4.</summary>
    public static string? Address(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
        {
            return null;
        }

        return (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
    }

    private static string? Limit(string? value, int length) =>
        value is { Length: var l } && l > length ? value[..length] : value;
}
