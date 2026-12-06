using Eqlio.Api.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Ai.Summary;
using Eqlio.Core.Data;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Ai;

/// <param name="Lang">The language to write in: <c>en</c>, <c>tr</c>, <c>de</c> or <c>fr</c>; usually the interface language.</param>
public record SummaryRequest(string? Lang);

/// <param name="Attempts">How many answers were asked for until one passed the checks.</param>
public record ScanSummaryDto(string Language, string Text, string Model, int Attempts, DateTimeOffset CreatedAt)
{
    public static ScanSummaryDto From(Eqlio.Core.Ai.Summary.ScanSummary s) => new(s.Language, s.Text, s.Model, s.Attempts, s.CreatedAt);
}

/// <param name="Enabled">The <c>summary</c> task has a model; without one no summary can be written.</param>
/// <param name="Summary">The stored summary in the language asked for; null when there is none.</param>
/// <param name="Languages">The languages a summary of the scan is stored in.</param>
public record ScanSummaryStateDto(bool Enabled, string? Model, ScanSummaryDto? Summary, IReadOnlyList<string> Languages);

/// <summary>
/// A summary of a scan for managers, written by the model set for the <c>summary</c> task (AI-06). Only counts, rule
/// and criterion names, priorities and the comparison with the scan before are sent; every number in the answer is
/// checked against them and an answer that fails is asked for again. Only an answer that passed is stored and shown.
/// </summary>
public static class SummaryEndpoints
{
    public static void MapSummaryEndpoints(this RouteGroupBuilder api)
    {
        var tagged = api.MapGroup("").WithTags("AI");
        tagged.MapGet("/scans/{scanId:guid}/summary", Show)
            .WithSummary("The scan's AI summary in a language, if one is stored")
            .Produces<ScanSummaryStateDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        tagged.MapPost("/scans/{scanId:guid}/summary", Create)
            .WithSummary("Write the scan's AI summary in a language, replacing the stored one")
            .Produces<ScanSummaryDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .Produces<ErrorCodeDto>(StatusCodes.Status502BadGateway);
    }

    private static async Task<IResult> Show(
        Guid scanId, string? lang, EqlioDbContext db, AiService ai, CancellationToken cancellationToken)
    {
        var language = lang ?? "en";
        if (!SummaryPrompt.SupportedLanguages.Contains(language))
        {
            return LanguageProblem();
        }

        if (!await db.Scans.AnyAsync(s => s.Id == scanId, cancellationToken))
        {
            return Results.NotFound();
        }

        var stored = await db.ScanSummaries.AsNoTracking().Where(s => s.ScanId == scanId).ToListAsync(cancellationToken);
        string? model = null;
        try
        {
            (var setting, _) = await ai.ModelAsync(AiTask.Summary, cancellationToken);
            model = setting.Model;
        }
        catch (AiNotConfiguredException)
        {
        }

        return Results.Ok(new ScanSummaryStateDto(
            model is not null,
            model,
            stored.FirstOrDefault(s => s.Language == language) is { } summary ? ScanSummaryDto.From(summary) : null,
            [.. stored.Select(s => s.Language).Order(StringComparer.Ordinal)]));
    }

    /// <summary>
    /// Answers <c>200</c> with the new summary; <c>409</c> with <c>notConfigured</c> (no model set) or
    /// <c>scanNotFinished</c>; <c>502</c> with <c>failed</c> (the provider failed) or <c>unverified</c> (no answer
    /// passed the number and wording checks, so none is shown).
    /// </summary>
    private static async Task<IResult> Create(
        Guid scanId,
        SummaryRequest? request,
        HttpContext context,
        EqlioDbContext db,
        AiService ai,
        ScanSummarizer summarizer,
        CancellationToken cancellationToken)
    {
        var language = request?.Lang ?? "en";
        if (!SummaryPrompt.SupportedLanguages.Contains(language))
        {
            return LanguageProblem();
        }

        var status = await db.Scans.Where(s => s.Id == scanId).Select(s => (ScanStatus?)s.Status).FirstOrDefaultAsync(cancellationToken);
        if (status is null)
        {
            return Results.NotFound();
        }

        if (status is ScanStatus.Pending or ScanStatus.Running)
        {
            return Results.Conflict(new { code = "scanNotFinished" });
        }

        try
        {
            await ai.ModelAsync(AiTask.Summary, cancellationToken);
        }
        catch (AiNotConfiguredException)
        {
            return Results.Conflict(new { code = "notConfigured" });
        }

        var facts = await summarizer.FactsAsync(scanId, language, cancellationToken);
        if (facts is null)
        {
            return Results.NotFound();
        }

        try
        {
            var summary = await summarizer.SummarizeAsync(scanId, facts, language, context.CurrentUser().Id, cancellationToken);
            return Results.Ok(ScanSummaryDto.From(summary));
        }
        catch (AiNotConfiguredException)
        {
            return Results.Conflict(new { code = "notConfigured" });
        }
        catch (AiRequestFailedException)
        {
            // The reason is recorded in the usage; it is in English and may name the provider's address.
            return Results.Json(new { code = "failed" }, statusCode: StatusCodes.Status502BadGateway);
        }
        catch (SummaryRejectedException)
        {
            return Results.Json(new { code = "unverified" }, statusCode: StatusCodes.Status502BadGateway);
        }
    }

    private static IResult LanguageProblem() => Results.ValidationProblem(new Dictionary<string, string[]>
    {
        ["lang"] = [$"Use one of: {string.Join(", ", SummaryPrompt.SupportedLanguages)}."],
    });
}
