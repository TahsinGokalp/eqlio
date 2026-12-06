using System.Security.Claims;
using System.Text.Encodings.Web;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Accounts;

public static class ApiTokenDefaults
{
    public const string Scheme = "ApiToken";

    /// <summary>Picks the token scheme for requests with an <c>Authorization: Bearer</c> header and the session cookie otherwise.</summary>
    public const string SelectorScheme = "SessionOrToken";

    /// <summary>The claim carrying the id of the token a request was signed with.</summary>
    public const string TokenIdClaim = "eqlio:token";

    /// <summary>The claim carrying the name of the token a request was signed with, for the audit log.</summary>
    public const string TokenNameClaim = "eqlio:token-name";

    /// <summary>The claim carrying the token's scope, <see cref="ApiTokenScope"/>.</summary>
    public const string ScopeClaim = "eqlio:token-scope";

    /// <summary>How long a token's last use may lag behind, so every request does not write to the database.</summary>
    public static readonly TimeSpan LastUsedPrecision = TimeSpan.FromMinutes(1);

    public static bool HasBearer(HttpRequest request) =>
        request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);

    /// <summary>The id of the token the request was signed with, or null for a session.</summary>
    public static Guid? TokenId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(TokenIdClaim), out var id) ? id : null;

    /// <summary>Whether the request was signed with a token that may only read.</summary>
    public static bool IsReadOnlyToken(this ClaimsPrincipal user) =>
        user.FindFirstValue(ScopeClaim) == nameof(ApiTokenScope.Read);
}

/// <summary>
/// Signs a request in with a personal API token from the <c>Authorization: Bearer</c> header.
/// The token is looked up by its hash; neither the token nor its hash is ever logged.
/// </summary>
public class ApiTokenHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    EqlioDbContext db,
    IUserClaimsPrincipalFactory<EqlioUser> principals,
    TimeProvider time,
    AttemptTracker attempts,
    IOptions<AccountOptions> accountOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private TimeSpan? _retryAfter;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        // Invalid tokens are limited per client address before the lookup, so guessing costs no database queries.
        var limits = accountOptions.Value;
        var attemptKey = $"token:{Context.Connection.RemoteIpAddress}";
        _retryAfter = attempts.RetryAfter(attemptKey, limits.InvalidTokenLimit);
        if (_retryAfter is not null)
        {
            return AuthenticateResult.Fail("Too many invalid tokens.");
        }

        var result = await AuthenticateTokenAsync(header);
        if (!result.Succeeded)
        {
            attempts.RecordFailure(attemptKey, limits.InvalidTokenLimit, limits.InvalidTokenWindow, limits.InvalidTokenWindow);
        }

        return result;
    }

    private async Task<AuthenticateResult> AuthenticateTokenAsync(string header)
    {
        var secret = header["Bearer ".Length..].Trim();
        if (secret.Length == 0 || secret.Length > 200)
        {
            return AuthenticateResult.Fail("Invalid token.");
        }

        var hash = ApiToken.HashSecret(secret);
        var token = await db.ApiTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Hash == hash && t.RevokedAt == null, Context.RequestAborted);
        if (token?.User is null || token.User.DisabledAt is not null)
        {
            return AuthenticateResult.Fail("Invalid token.");
        }

        var now = time.GetUtcNow();
        if (token.IsExpired(now))
        {
            return AuthenticateResult.Fail("Expired token.");
        }

        if (token.LastUsedAt is null || now - token.LastUsedAt >= ApiTokenDefaults.LastUsedPrecision)
        {
            await db.ApiTokens
                .Where(t => t.Id == token.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(t => t.LastUsedAt, now), Context.RequestAborted);
        }

        var principal = await principals.CreateAsync(token.User);
        var identity = new ClaimsIdentity(principal.Claims, ApiTokenDefaults.Scheme);
        identity.AddClaim(new Claim(ApiTokenDefaults.TokenIdClaim, token.Id.ToString()));
        identity.AddClaim(new Claim(ApiTokenDefaults.ScopeClaim, token.Scope.ToString()));
        identity.AddClaim(new Claim(ApiTokenDefaults.TokenNameClaim, token.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), ApiTokenDefaults.Scheme));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        if (_retryAfter is { } retryAfter)
        {
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
            Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Task.CompletedTask;
        }

        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
