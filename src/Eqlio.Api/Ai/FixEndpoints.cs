using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Ai;

/// <param name="Lang">The language of the reason: <c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>.</param>
/// <param name="Scan">The scan whose element is fixed; by default the latest that found the issue.</param>
/// <param name="Regenerate">Ask the model again even when a fix is stored.</param>
public record FixRequest(string? Lang, Guid? Scan, bool Regenerate = false);

/// <summary>
/// Suggests a fix for an issue's element with the model set for the <c>fix</c> task (AI-02) and has the worker check
/// it with the same rule in an isolated page before it is shown (AI-03). A fix that does not pass is asked for once
/// more. Fixes are only shown; nothing is applied to the site.
/// </summary>
public static class FixEndpoints
{
    /// <summary>Check outcomes after which the model is asked once more.</summary>
    private static readonly FixCheckStatus[] Retryable = [FixCheckStatus.Failed, FixCheckStatus.Inconclusive, FixCheckStatus.NotApplicable];

    public static void MapFixEndpoints(this RouteGroupBuilder api) =>
        api.MapPost("/issues/{issueId:long}/fix", Suggest)
            .WithTags("AI")
            .WithSummary("Suggest a fix for an issue's element, checked with the same rule; streamed as NDJSON lines")
            .Produces(StatusCodes.Status200OK, contentType: "application/x-ndjson")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);

    /// <summary>
    /// Answers newline-delimited JSON: <c>{"type":"status","stage":"writing"|"checking","attempt":1|2}</c> as the work
    /// goes on, then <c>{"type":"done","fix":…}</c>, or <c>{"type":"error","code":"failed"}</c> when the provider
    /// fails or gives no usable answer. A stored fix comes as a single <c>done</c> line. <c>400</c>, <c>404</c> and
    /// <c>409</c> (no model set) answer with a status code before anything else.
    /// </summary>
    private static async Task<IResult> Suggest(
        long issueId,
        FixRequest? request,
        HttpContext context,
        EqlioDbContext db,
        AiService ai,
        IFixCheckQueue queue,
        IOptions<AiOptions> options,
        TimeProvider time,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var language = request?.Lang ?? "en";
        if (!ExplanationPrompt.SupportedLanguages.Contains(language))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["lang"] = [$"Use one of: {string.Join(", ", ExplanationPrompt.SupportedLanguages)}."],
            });
        }

        var input = await ExplanationEndpoints.InputAsync(db, issueId, request?.Scan, cancellationToken);
        if (input is null)
        {
            return Results.NotFound();
        }

        AiTaskModel setting;
        try
        {
            (setting, _) = await ai.ModelAsync(AiTask.Fix, cancellationToken);
        }
        catch (AiNotConfiguredException)
        {
            return Results.Conflict(new { code = "notConfigured" });
        }

        var signature = ExplanationPrompt.ElementSignature(input.Selector, input.Html);
        var engineVersion = input.EngineVersion ?? string.Empty;
        if (request?.Regenerate != true)
        {
            var stored = await db.AiFixes
                .AsNoTracking()
                .Where(f =>
                    f.RuleId == input.RuleId
                    && f.ElementSignature == signature
                    && f.Language == language
                    && f.ProviderId == setting.ProviderId
                    && f.Model == setting.Model
                    && f.PromptVersion == FixPrompt.Version
                    && f.EngineVersion == engineVersion
                    && f.CheckStatus != FixCheckStatus.Pending)
                .OrderByDescending(f => f.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
            if (stored is not null)
            {
                await ExplanationEndpoints.StartAsync(context);
                await ExplanationEndpoints.WriteAsync(context, Done(stored, cached: true), cancellationToken);
                return Results.Empty;
            }
        }

        await ExplanationEndpoints.StartAsync(context);
        var logger = loggers.CreateLogger(typeof(FixEndpoints));
        var fix = (AiFix?)null;
        FixRetry? retry = null;

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            await ExplanationEndpoints.WriteAsync(context, Status("writing", attempt), cancellationToken);

            FixAnswer? answer;
            AiResult result;
            try
            {
                result = await ai.CompleteAsync(AiTask.Fix, FixPrompt.Build(input, language, retry), cancellationToken);
                answer = FixPrompt.Parse(result.Text);
            }
            catch (Exception exception) when (exception is AiRequestFailedException or AiNotConfiguredException)
            {
                // The reason is in the usage records. A first fix that was checked is still worth showing.
                break;
            }

            if (answer is null)
            {
                logger.LogInformation("The model's fix for rule {RuleId} could not be read (attempt {Attempt})", input.RuleId, attempt);
                retry ??= new FixRetry(result.Text.Length <= 4000 ? result.Text : result.Text[..4000], FixCheckStatus.NotChecked, null);
                continue;
            }

            if (fix is null)
            {
                fix = new AiFix
                {
                    Id = Guid.CreateVersion7(),
                    RuleId = input.RuleId,
                    ElementSignature = signature,
                    Language = language,
                    ProviderId = result.ProviderId,
                    Model = result.Model,
                    PromptVersion = FixPrompt.Version,
                    EngineVersion = engineVersion,
                    OriginalHtml = ExplanationPrompt.Html(input.Html),
                    FixedHtml = answer.Html,
                    Rationale = answer.Rationale,
                    ModelAsksForReview = answer.NeedsReview,
                    Attempt = attempt,
                    CheckStatus = FixCheckStatus.Pending,
                    CreatedAt = time.GetUtcNow(),
                };
                db.AiFixes.Add(fix);
                await db.SaveChangesAsync(CancellationToken.None);
            }
            else
            {
                await db.AiFixes
                    .Where(f => f.Id == fix.Id)
                    .ExecuteUpdateAsync(
                        set => set
                            .SetProperty(f => f.FixedHtml, answer.Html)
                            .SetProperty(f => f.Rationale, answer.Rationale)
                            .SetProperty(f => f.ModelAsksForReview, answer.NeedsReview)
                            .SetProperty(f => f.Attempt, attempt)
                            .SetProperty(f => f.CheckStatus, FixCheckStatus.Pending)
                            .SetProperty(f => f.CheckMessage, (string?)null)
                            .SetProperty(f => f.CheckedAt, (DateTimeOffset?)null),
                        CancellationToken.None);
            }

            await ExplanationEndpoints.WriteAsync(context, Status("checking", attempt), cancellationToken);
            fix = await CheckAsync(db, queue, options.Value, time, fix.Id, cancellationToken);

            if (!Retryable.Contains(fix.CheckStatus))
            {
                break;
            }

            retry = new FixRetry(fix.FixedHtml, fix.CheckStatus, fix.CheckMessage);
        }

        if (fix is null)
        {
            await ExplanationEndpoints.WriteAsync(context, new { type = "error", code = "failed" }, cancellationToken);
            return Results.Empty;
        }

        // The new fix replaces the stored one, and any left waiting by a request that was cut off.
        await db.AiFixes
            .Where(f =>
                f.Id != fix.Id
                && f.RuleId == fix.RuleId
                && f.ElementSignature == fix.ElementSignature
                && f.Language == fix.Language
                && f.ProviderId == fix.ProviderId
                && f.Model == fix.Model)
            .ExecuteDeleteAsync(CancellationToken.None);

        await ExplanationEndpoints.WriteAsync(context, Done(fix, cached: false), cancellationToken);
        return Results.Empty;
    }

    /// <summary>
    /// Queues the check and waits for the worker. A check that takes longer than <see cref="AiOptions.FixCheckTimeout"/>
    /// is marked as not checked, and the worker leaves it so.
    /// </summary>
    private static async Task<AiFix> CheckAsync(
        EqlioDbContext db, IFixCheckQueue queue, AiOptions options, TimeProvider time, Guid fixId, CancellationToken cancellationToken)
    {
        queue.Enqueue(fixId);
        var deadline = time.GetUtcNow() + options.FixCheckTimeout;
        while (true)
        {
            var fix = await db.AiFixes.AsNoTracking().FirstAsync(f => f.Id == fixId, cancellationToken);
            if (fix.CheckStatus != FixCheckStatus.Pending)
            {
                return fix;
            }

            if (time.GetUtcNow() >= deadline)
            {
                await db.AiFixes
                    .Where(f => f.Id == fixId && f.CheckStatus == FixCheckStatus.Pending)
                    .ExecuteUpdateAsync(
                        set => set
                            .SetProperty(f => f.CheckStatus, FixCheckStatus.NotChecked)
                            .SetProperty(f => f.CheckedAt, time.GetUtcNow()),
                        CancellationToken.None);
                deadline = DateTimeOffset.MaxValue;
                continue;
            }

            await Task.Delay(options.FixCheckPollInterval, time, cancellationToken);
        }
    }

    private static object Status(string stage, int attempt) => new { type = "status", stage, attempt };

    private static object Done(AiFix fix, bool cached)
    {
        var contextDependent = FixRules.DependsOnContext(fix.RuleId);
        return new
        {
            type = "done",
            fix = new
            {
                id = fix.Id,
                ruleId = fix.RuleId,
                original = fix.OriginalHtml,
                @fixed = fix.FixedHtml,
                rationale = fix.Rationale,
                verification = fix.CheckStatus != FixCheckStatus.Passed ? "notVerified" : contextDependent ? "limited" : "verified",
                check = JsonNamingCamel(fix.CheckStatus.ToString()),
                checkMessage = fix.CheckMessage,
                contextDependent,
                draft = FixRules.NeedsMeaning(fix.RuleId) || fix.ModelAsksForReview,
                attempt = fix.Attempt,
                model = fix.Model,
                cached,
                createdAt = fix.CreatedAt,
            },
        };
    }

    private static string JsonNamingCamel(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}
