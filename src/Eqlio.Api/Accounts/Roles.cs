using System.Security.Claims;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Accounts;

/// <summary>The lowest role an endpoint is open to. An endpoint's own value wins over its group's.</summary>
public sealed record RequiredRole(UserRole Minimum);

/// <summary>The signed-in user as the database has them now, read once per request by <see cref="RoleMiddleware"/>.</summary>
public sealed record CurrentUser(Guid Id, string Email, UserRole Role);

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

        if (user.Role < Roles.Minimum(endpoint, context.Request.Method))
        {
            await Forbidden().ExecuteAsync(context);
            return;
        }

        context.Items[typeof(CurrentUser)] = new CurrentUser(userId, user.Email ?? string.Empty, user.Role);
        await next(context);
    }

    public static IResult Forbidden() => Results.Problem(
        title: "Your role does not allow this.",
        statusCode: StatusCodes.Status403Forbidden,
        extensions: new Dictionary<string, object?> { ["code"] = "role" });
}

/// <summary>Writes <see cref="SecurityEvent"/>s for the signed-in user.</summary>
public static class SecurityLog
{
    /// <summary>Adds an event to <paramref name="db"/>; it is saved with the change it records.</summary>
    public static void Record(
        this EqlioDbContext db,
        HttpContext context,
        SecurityEventKind kind,
        string? detail = null,
        EqlioUser? target = null,
        Guid? projectId = null)
    {
        var actor = context.Items[typeof(CurrentUser)] as CurrentUser;
        db.SecurityEvents.Add(new SecurityEvent
        {
            At = context.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow(),
            Kind = kind,
            ActorId = actor?.Id,
            ActorEmail = actor?.Email,
            TargetUserId = target?.Id,
            TargetEmail = target?.Email,
            ProjectId = projectId,
            Detail = detail is { Length: > SecurityEvent.DetailMaxLength } ? detail[..SecurityEvent.DetailMaxLength] : detail,
        });
    }
}
