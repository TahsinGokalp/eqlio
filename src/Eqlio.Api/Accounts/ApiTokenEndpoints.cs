using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Accounts;

public static class ApiTokenEndpoints
{
    /// <summary>Tokens a user may hold that are not revoked.</summary>
    public const int ActiveLimit = 50;

    public static void MapApiTokenEndpoints(this RouteGroupBuilder api)
    {
        // Tokens are managed from a session only, so a leaked token cannot mint new ones or outlive its revocation.
        var tokens = api.MapGroup("/tokens")
            .WithTags("API tokens")
            .AddEndpointFilter(SessionOnly)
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

        var userId = Guid.Parse(users.GetUserId(context.User)!);
        var active = await db.ApiTokens.CountAsync(token => token.UserId == userId && token.RevokedAt == null, cancellationToken);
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
            CreatedAt = time.GetUtcNow(),
        };
        db.ApiTokens.Add(token);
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

        token.RevokedAt ??= time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}

public record CreateApiTokenRequest(string? Name);

/// <param name="Hint">The first characters of the secret, to tell tokens apart.</param>
public record ApiTokenDto(
    Guid Id,
    string Name,
    string Hint,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset? RevokedAt)
{
    public static readonly System.Linq.Expressions.Expression<Func<ApiToken, ApiTokenDto>> Projection = token =>
        new ApiTokenDto(token.Id, token.Name, token.Hint, token.CreatedAt, token.LastUsedAt, token.RevokedAt);

    public static ApiTokenDto From(ApiToken token) =>
        new(token.Id, token.Name, token.Hint, token.CreatedAt, token.LastUsedAt, token.RevokedAt);
}

/// <param name="Secret">The token to send as <c>Authorization: Bearer …</c>. Shown only in this answer.</param>
public record CreatedApiTokenDto(ApiTokenDto Token, string Secret);
