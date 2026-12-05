using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Eqlio.Core.Organization;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Alerts;

/// <summary>The weekly digest: when the installation sends it, and the link in each digest that turns it off.</summary>
public static class DigestEndpoints
{
    public const string UnsubscribePath = "/api/digest/unsubscribe";

    public static void MapDigestSettingsEndpoints(this RouteGroupBuilder api)
    {
        var digest = api.MapGroup("/settings/digest").WithTags("Alerts").RequireRole(UserRole.Admin);
        digest.MapGet("/", Get)
            .WithSummary("When the weekly digest is sent: a day of the week and a time in a time zone")
            .Produces<DigestScheduleDto>();
        digest.MapPut("/", Update)
            .WithSummary("Change when the weekly digest is sent")
            .Produces<DigestScheduleDto>()
            .ProducesValidationProblem();
    }

    /// <summary>
    /// Turning the digest off without a session: by the link in a digest (the token after <c>#</c> posted by the web
    /// page) or by a mail program's one-click unsubscribe (RFC 8058, the token in the query). The token names its user,
    /// so it turns off that user's digest only.
    /// </summary>
    public static void MapDigestUnsubscribe(this IEndpointRouteBuilder app)
    {
        app.MapPost(UnsubscribePath, Unsubscribe)
            .WithTags("Alerts")
            .AllowAnonymous()
            .DisableAntiforgery()
            .RequireRateLimiting(AccountServices.AttemptsPolicy)
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(4096))
            .WithSummary("Turn the weekly digest off with the token of a digest's unsubscribe link; no session needed")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static async Task<IResult> Get(EqlioDbContext db, CancellationToken cancellationToken) =>
        Results.Ok(DigestScheduleDto.From(
            (await db.OrganizationSettings.AsNoTracking().Select(s => s.Digest).FirstOrDefaultAsync(cancellationToken)) ?? new DigestSchedule()));

    private static async Task<IResult> Update(DigestScheduleDto request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        if (!DigestSchedule.TryCreate(request.Day, request.Time, request.TimeZone, out var schedule, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.OrganizationSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new OrganizationSettings();
            db.OrganizationSettings.Add(settings);
        }

        settings.Digest = schedule;
        settings.UpdatedAt = time.GetUtcNow();

        // A time moved to earlier in the past few days must not send the week again at once: count it as sent.
        if (schedule.LastDueAt(time.GetUtcNow()) is { } due && (settings.DigestSentFor is null || settings.DigestSentFor < due))
        {
            settings.DigestSentFor = due;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (db.Entry(settings).State == EntityState.Added)
        {
            // Another request created the row first; the last save wins.
            db.Entry(settings).State = EntityState.Detached;
            var existing = await db.OrganizationSettings.FirstAsync(cancellationToken);
            existing.Digest = schedule;
            existing.DigestSentFor = settings.DigestSentFor;
            existing.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(DigestScheduleDto.From(schedule));
    }

    private static async Task<IResult> Unsubscribe(
        HttpContext context, DigestUnsubscribe tokens, EqlioDbContext db, CancellationToken cancellationToken)
    {
        string? token = context.Request.Query["token"];
        if (string.IsNullOrEmpty(token) && context.Request.HasJsonContentType())
        {
            token = (await context.Request.ReadFromJsonAsync<UnsubscribeRequest>(cancellationToken))?.Token;
        }

        if (tokens.Read(token) is not { } userId)
        {
            return Results.Problem(
                title: "The link is not valid. Turn the weekly digest off in your account's notification settings instead.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        // A user who no longer exists has nothing to turn off; the answer is the same.
        await db.Users.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.WeeklyDigest, false), cancellationToken);
        return Results.NoContent();
    }
}

/// <param name="Token">The part of the digest's unsubscribe link after <c>#</c>.</param>
public record UnsubscribeRequest(string? Token);
