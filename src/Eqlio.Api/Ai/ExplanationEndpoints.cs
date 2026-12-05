using System.Text.Json;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;
using Eqlio.Core.Wcag;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Ai;

/// <param name="Lang">The language to explain in: <c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>.</param>
/// <param name="Scan">The scan whose element is explained; by default the latest that found the issue.</param>
/// <param name="Regenerate">Ask the model again even when an explanation is stored.</param>
public record ExplanationRequest(string? Lang, Guid? Scan, bool Regenerate = false);

/// <summary>
/// Explains an issue in plain language with the model set for the <c>explain</c> task (AI-01). Only the rule and one
/// element's selector and HTML are sent; answers are kept per rule, element, language, model and rule engine version.
/// </summary>
public static class ExplanationEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void MapExplanationEndpoints(this RouteGroupBuilder api) =>
        api.MapPost("/issues/{issueId:long}/explanation", Explain)
            .WithTags("AI")
            .WithSummary("Explain an issue in plain language; streamed as NDJSON lines")
            .Produces(StatusCodes.Status200OK, contentType: "application/x-ndjson")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .Produces<ErrorCodeDto>(StatusCodes.Status502BadGateway);

    /// <summary>
    /// Answers newline-delimited JSON: <c>{"type":"text","text":…}</c> for each piece of a new answer as the model
    /// writes it, then <c>{"type":"done",…}</c> with the whole text, or <c>{"type":"error","code":"failed"}</c> when
    /// the provider fails part-way. A stored answer comes as a single <c>done</c> line. Failures before any text
    /// answer with a status code instead: <c>404</c>, <c>409</c> (no model set), <c>502</c> (the provider failed).
    /// </summary>
    private static async Task<IResult> Explain(
        long issueId,
        ExplanationRequest? request,
        HttpContext context,
        EqlioDbContext db,
        AiService ai,
        TimeProvider time,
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

        var input = await InputAsync(db, issueId, request?.Scan, cancellationToken);
        if (input is null)
        {
            return Results.NotFound();
        }

        AiTaskModel setting;
        try
        {
            (setting, _) = await ai.ModelAsync(AiTask.Explain, cancellationToken);
        }
        catch (AiNotConfiguredException)
        {
            return Results.Conflict(new { code = "notConfigured" });
        }

        var signature = ExplanationPrompt.ElementSignature(input.Selector, input.Html);
        var engineVersion = input.EngineVersion ?? string.Empty;
        var key = db.AiExplanations.Where(e =>
            e.RuleId == input.RuleId
            && e.ElementSignature == signature
            && e.Language == language
            && e.ProviderId == setting.ProviderId
            && e.Model == setting.Model
            && e.PromptVersion == ExplanationPrompt.Version
            && e.EngineVersion == engineVersion);

        if (request?.Regenerate != true
            && await key.AsNoTracking().FirstOrDefaultAsync(cancellationToken) is { } stored)
        {
            await StartAsync(context);
            await WriteAsync(context, Done(stored, cached: true), cancellationToken);
            return Results.Empty;
        }

        var started = false;
        AiResult result;
        try
        {
            result = await ai.StreamAsync(
                AiTask.Explain,
                ExplanationPrompt.Build(input, language),
                async piece =>
                {
                    if (!started)
                    {
                        started = true;
                        await StartAsync(context);
                    }

                    await WriteAsync(context, new { type = "text", text = piece }, cancellationToken);
                },
                cancellationToken);
        }
        catch (AiNotConfiguredException)
        {
            return started ? await FailAsync(context, cancellationToken) : Results.Conflict(new { code = "notConfigured" });
        }
        catch (AiRequestFailedException)
        {
            // The reason is recorded in the usage; it is in English and may name the provider's address.
            return started ? await FailAsync(context, cancellationToken) : Results.Json(new { code = "failed" }, statusCode: 502);
        }

        var text = result.Text.Trim();
        if (text.Length == 0)
        {
            return started ? await FailAsync(context, cancellationToken) : Results.Json(new { code = "failed" }, statusCode: 502);
        }

        if (text.Length > AiExplanation.TextMaxLength)
        {
            text = text[..AiExplanation.TextMaxLength];
        }

        var explanation = new AiExplanation
        {
            RuleId = input.RuleId,
            ElementSignature = signature,
            Language = language,
            ProviderId = result.ProviderId,
            Model = result.Model,
            PromptVersion = ExplanationPrompt.Version,
            EngineVersion = engineVersion,
            Text = text,
            CreatedAt = time.GetUtcNow(),
        };
        await SaveAsync(db, explanation);

        if (!started)
        {
            await StartAsync(context);
        }

        await WriteAsync(context, Done(explanation, cached: false), cancellationToken);
        return Results.Empty;
    }

    /// <summary>Replaces the stored answer for the same key; a request that saved one at the same moment wins.</summary>
    private static async Task SaveAsync(EqlioDbContext db, AiExplanation explanation)
    {
        await db.AiExplanations
            .Where(e =>
                e.RuleId == explanation.RuleId
                && e.ElementSignature == explanation.ElementSignature
                && e.Language == explanation.Language
                && e.ProviderId == explanation.ProviderId
                && e.Model == explanation.Model
                && e.PromptVersion == explanation.PromptVersion
                && e.EngineVersion == explanation.EngineVersion)
            .ExecuteDeleteAsync(CancellationToken.None);
        db.AiExplanations.Add(explanation);
        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException)
        {
            db.Entry(explanation).State = EntityState.Detached;
        }
    }

    private static object Done(AiExplanation explanation, bool cached) => new
    {
        type = "done",
        text = explanation.Text,
        cached,
        model = explanation.Model,
        createdAt = explanation.CreatedAt,
    };

    private static async Task<IResult> FailAsync(HttpContext context, CancellationToken cancellationToken)
    {
        await WriteAsync(context, new { type = "error", code = "failed" }, cancellationToken);
        return Results.Empty;
    }

    internal static async Task StartAsync(HttpContext context)
    {
        context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "application/x-ndjson; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.StartAsync();
    }

    internal static async Task WriteAsync(HttpContext context, object line, CancellationToken cancellationToken)
    {
        await JsonSerializer.SerializeAsync(context.Response.Body, line, Json, cancellationToken);
        await context.Response.Body.WriteAsync("\n"u8.ToArray(), cancellationToken);
        await context.Response.Body.FlushAsync(cancellationToken);
    }

    /// <summary>The rule and the first element of the issue as <paramref name="scanId"/> (or the latest scan) found it.</summary>
    internal static async Task<ExplanationInput?> InputAsync(
        EqlioDbContext db, long issueId, Guid? scanId, CancellationToken cancellationToken)
    {
        var issue = await db.Issues
            .AsNoTracking()
            .Where(i => i.Id == issueId)
            .Select(i => new { i.Kind, i.Review, i.LastScanId })
            .FirstOrDefaultAsync(cancellationToken);
        if (issue is null)
        {
            return null;
        }

        var scan = scanId ?? issue.LastScanId ?? await db.ScanIssues
            .Where(o => o.IssueId == issueId)
            .OrderByDescending(o => o.Id)
            .Select(o => (Guid?)o.ScanId)
            .FirstOrDefaultAsync(cancellationToken);

        var element = await db.ScanIssues
            .AsNoTracking()
            .Where(o => o.IssueId == issueId && o.ScanId == scan)
            .OrderBy(o => o.Id)
            .Select(o => new
            {
                o.RuleId,
                o.Help,
                o.Description,
                o.Impact,
                o.Tags,
                Criteria = o.EngineRule == null ? null : o.EngineRule.Criteria,
                EngineVersion = o.EngineRule == null ? null : o.EngineRule.EngineVersion,
                o.Selector,
                o.Html,
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (element is null)
        {
            return null;
        }

        // The catalog the rule's texts come from, else the engine that ran the scan.
        var engineVersion = element.EngineVersion ?? await db.Scans
            .Where(s => s.Id == scan)
            .Select(s => s.EngineVersion)
            .FirstOrDefaultAsync(cancellationToken);

        var kind = issue.Kind == ScanIssueKind.NeedsReview && issue.Review != IssueReview.Problem ? "needsReview" : "violation";
        var criteria = element.Criteria
            ?? [.. element.Tags.Select(WcagCatalog.FromTag).OfType<WcagCriterion>().Select(c => c.Number)];
        return new ExplanationInput(
            element.RuleId, element.Help, element.Description, element.Impact, kind, criteria, element.Selector, element.Html, engineVersion);
    }
}
