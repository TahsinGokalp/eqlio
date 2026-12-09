using Eqlio.Api.Teams;
using Eqlio.Core.Accounts;
using Eqlio.Core.AuditLog;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Accounts;

public static class ApiTokenEndpoints
{
    /// <summary>Tokens a user may hold that are neither revoked nor expired.</summary>
    public const int ActiveLimit = 50;

    /// <summary>The lifetimes, in days, a token may be created with; leaving the lifetime out creates a token that does not expire.</summary>
    public static readonly int[] Lifetimes = [7, 30, 90, 365];

    public static void MapApiTokenEndpoints(this RouteGroupBuilder api)
    {
        // Tokens are managed from a session only, so a leaked token cannot mint new ones or outlive its revocation.
        var tokens = api.MapGroup("/tokens")
            .WithTags("API tokens")
            .AddEndpointFilter(SessionOnly)
            .RequireRole(UserRole.Viewer)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        tokens.MapGet("/", List)
            .WithSummary("The signed-in user's API tokens, newest first, without their secrets")
            .Produces<IReadOnlyList<ApiTokenDto>>();
        tokens.MapPost("/", Create)
            .WithSummary("Create an API token. The secret is in the answer and is never shown again")
            .Produces<CreatedApiTokenDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();
        tokens.MapDelete("/{id:guid}", Revoke)
            .WithSummary("Revoke an API token; requests signed with it are refused from then on")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    internal static async ValueTask<object?> SessionOnly(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        context.HttpContext.User.TokenId() is null
            ? await next(context)
            : Results.Problem(
                title: "This needs a signed-in session; an API token is not accepted here.",
                statusCode: StatusCodes.Status403Forbidden);

    private static async Task<IResult> List(HttpContext context, UserManager<EqlioUser> users, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(users.GetUserId(context.User)!);
        var tokens = await db.ApiTokens
            .AsNoTracking()
            .Where(token => token.UserId == userId)
            .OrderByDescending(token => token.CreatedAt)
            .Select(ApiTokenDto.Projection)
            .ToListAsync(cancellationToken);
        return Results.Ok(tokens);
    }

    private static async Task<IResult> Create(
        CreateApiTokenRequest request,
        HttpContext context,
        UserManager<EqlioUser> users,
        EqlioDbContext db,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > ApiToken.NameMaxLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = [$"Enter a name of 1 to {ApiToken.NameMaxLength} characters."],
            });
        }

        if (request.ExpiresInDays is { } days && !Lifetimes.Contains(days))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["expiresInDays"] = [$"Choose one of {string.Join(", ", Lifetimes)} days, or leave it out for a token that does not expire."],
            });
        }

        if (request.Scope is { } requested && !Enum.IsDefined(requested))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["scope"] = ["Choose read or readWrite."],
            });
        }

        // A token never does more than its user's role allows at the time of each request; a viewer's token can
        // only read, so it is created read-only rather than promising more.
        // A viewer who is a member or manager of a team may change that team's projects, so their tokens may write too.
        var readOnly = context.CurrentUser().InstallationRole == UserRole.Viewer
            && !(await context.ProjectAccessAsync()).Teams.Values.Any(role => role >= Eqlio.Core.Teams.TeamRole.Member);
        var scope = request.Scope ?? (readOnly ? ApiTokenScope.Read : ApiTokenScope.ReadWrite);
        if (scope == ApiTokenScope.ReadWrite && readOnly)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["scope"] = ["Your role can only read, so your tokens are read-only."],
            });
        }

        var userId = Guid.Parse(users.GetUserId(context.User)!);
        var now = time.GetUtcNow();
        var active = await db.ApiTokens.CountAsync(
            token => token.UserId == userId && token.RevokedAt == null && (token.ExpiresAt == null || token.ExpiresAt > now),
            cancellationToken);
        if (active >= ActiveLimit)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = [$"You already have {ActiveLimit} active tokens. Revoke one first."],
            });
        }

        var secret = ApiToken.NewSecret();
        var token = new ApiToken
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Name = name,
            Hash = ApiToken.HashSecret(secret),
            Hint = secret[..ApiToken.HintLength],
            CreatedAt = now,
            ExpiresAt = request.ExpiresInDays is { } lifetime ? now.AddDays(lifetime) : null,
            Scope = scope,
        };
        db.ApiTokens.Add(token);
        // The secret, its hash and its hint never reach the log.
        db.Record(
            context,
            SecurityEventKind.ApiTokenCreated,
            token.Name,
            recordType: "apiToken",
            recordId: token.Id.ToString(),
            changes: (null, AuditChanges.Snapshot(new { token.Name, Scope = token.Scope.ToString().ToLowerInvariant(), token.ExpiresAt })));
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/tokens/{token.Id}", new CreatedApiTokenDto(ApiTokenDto.From(token), secret));
    }

    private static async Task<IResult> Revoke(
        Guid id,
        HttpContext context,
        UserManager<EqlioUser> users,
        EqlioDbContext db,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(users.GetUserId(context.User)!);
        var token = await db.ApiTokens.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, cancellationToken);
        if (token is null)
        {
            return Results.NotFound();
        }

        if (token.RevokedAt is null)
        {
            token.RevokedAt = time.GetUtcNow();
            db.Record(context, SecurityEventKind.ApiTokenRevoked, token.Name, recordType: "apiToken", recordId: token.Id.ToString());
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}

/// <param name="ExpiresInDays">Days until the token expires: 7, 30, 90 or 365. Leave it out for a token that does not expire.</param>
/// <param name="Scope">read allows GET and HEAD requests only; readWrite (the default) everything else too.</param>
public record CreateApiTokenRequest(string? Name, int? ExpiresInDays = null, ApiTokenScope? Scope = null);

/// <param name="Hint">The first characters of the secret, to tell tokens apart.</param>
/// <param name="ExpiresAt">When the token stops working; null if it does not expire.</param>
/// <param name="Scope">read: GET and HEAD requests only; readWrite: everything else too.</param>
public record ApiTokenDto(
    Guid Id,
    string Name,
    string Hint,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset? RevokedAt,
    DateTimeOffset? ExpiresAt,
    ApiTokenScope Scope)
{
    public static readonly System.Linq.Expressions.Expression<Func<ApiToken, ApiTokenDto>> Projection = token =>
        new ApiTokenDto(token.Id, token.Name, token.Hint, token.CreatedAt, token.LastUsedAt, token.RevokedAt, token.ExpiresAt, token.Scope);

    public static ApiTokenDto From(ApiToken token) =>
        new(token.Id, token.Name, token.Hint, token.CreatedAt, token.LastUsedAt, token.RevokedAt, token.ExpiresAt, token.Scope);
}

/// <param name="Secret">The token to send as <c>Authorization: Bearer …</c>. Shown only in this answer.</param>
public record CreatedApiTokenDto(ApiTokenDto Token, string Secret);
