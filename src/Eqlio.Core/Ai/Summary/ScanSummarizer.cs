using Eqlio.Core.Data;
using Eqlio.Core.Issues;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Ai.Summary;

/// <summary>Every answer the model gave failed the checks, so no summary is shown.</summary>
public sealed class SummaryRejectedException(int attempts, SummaryCheckResult last)
    : Exception($"No summary passed the checks in {attempts} attempt(s).")
{
    public int Attempts { get; } = attempts;

    public SummaryCheckResult Last { get; } = last;
}

/// <summary>
/// Writes a scan's summary with the model set for the <see cref="AiTask.Summary"/> task (AI-06). The model gets only
/// <see cref="SummaryFacts"/>; its answer is checked (<see cref="SummaryCheck"/>) and, when it fails, asked for again
/// with the reason, up to <see cref="MaxAttempts"/> times. Only an answer that passed is stored and shown.
/// </summary>
public sealed class ScanSummarizer(EqlioDbContext db, AiService ai, TimeProvider time, ILogger<ScanSummarizer> logger)
{
    /// <summary>Answers asked for before giving up.</summary>
    public const int MaxAttempts = 3;

    /// <summary>The facts of a finished scan in <paramref name="language"/>; null when the scan is not there.</summary>
    public async Task<SummaryFacts?> FactsAsync(Guid scanId, string language, CancellationToken cancellationToken)
    {
        var data = await ReportQuery.LoadAsync(db, scanId, language, time.GetUtcNow(), ReportDetail.Summary, null, cancellationToken);
        if (data is null)
        {
            return null;
        }

        var scan = await db.Scans
            .AsNoTracking()
            .Where(s => s.Id == scanId)
            .Select(s => new { s.ComparedScanId, s.ComparedAt, s.Project!.Settings })
            .FirstAsync(cancellationToken);

        int? earlierScore = null;
        if (data.Changes is { Compared: true })
        {
            var earlier = scan.ComparedAt is not null
                ? scan.ComparedScanId
                : await ScanComparison.PreviousAsync(db, scanId, cancellationToken);
            if (earlier is { } earlierId)
            {
                earlierScore = (await ScoreQuery.ForScansAsync(db, [earlierId], cancellationToken))
                    .GetValueOrDefault(earlierId)?.Value;
            }
        }

        return SummaryFacts.From(data, earlierScore, new ImportantPages(scan.Settings?.ImportantPatterns ?? []), language);
    }

    /// <summary>Asks for a summary, checks it and stores it in place of the scan's summary in that language.</summary>
    /// <exception cref="AiNotConfiguredException">No model is set for the task.</exception>
    /// <exception cref="AiRequestFailedException">The provider failed.</exception>
    /// <exception cref="SummaryRejectedException">No answer passed the checks.</exception>
    public async Task<ScanSummary> SummarizeAsync(
        Guid scanId, SummaryFacts facts, string language, Guid? requestedBy, CancellationToken cancellationToken)
    {
        var prompt = SummaryPrompt.Build(facts, language);
        var allowed = facts.Numbers();
        SummaryCheckResult? last = null;
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var result = await ai.CompleteAsync(AiTask.Summary, prompt, cancellationToken);
            var text = result.Text.Trim();
            last = SummaryCheck.Check(text, allowed);
            if (last.Passed && text.Length <= ScanSummary.TextMaxLength)
            {
                return await SaveAsync(new ScanSummary
                {
                    Id = Guid.CreateVersion7(),
                    ScanId = scanId,
                    Language = language,
                    Text = text,
                    ProviderId = result.ProviderId,
                    Model = result.Model,
                    PromptVersion = SummaryPrompt.Version,
                    Facts = facts.ToJson(),
                    Attempts = attempt,
                    RequestedById = requestedBy,
                    CreatedAt = time.GetUtcNow(),
                });
            }

            logger.LogInformation(
                "Summary of scan {Scan} rejected (attempt {Attempt}): numbers not in the data [{Numbers}], conformance claims [{Claims}]",
                scanId, attempt, string.Join(", ", last.UnknownNumbers), string.Join(", ", last.ConformanceClaims));
            prompt = SummaryPrompt.Retry(prompt, text, last, language);
        }

        throw new SummaryRejectedException(MaxAttempts, last!);
    }

    private async Task<ScanSummary> SaveAsync(ScanSummary summary)
    {
        await db.ScanSummaries
            .Where(s => s.ScanId == summary.ScanId && s.Language == summary.Language)
            .ExecuteDeleteAsync(CancellationToken.None);
        db.ScanSummaries.Add(summary);
        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException)
        {
            // Another request stored one at the same moment; that one is kept.
            db.Entry(summary).State = EntityState.Detached;
            return await db.ScanSummaries.AsNoTracking()
                .FirstOrDefaultAsync(s => s.ScanId == summary.ScanId && s.Language == summary.Language) ?? summary;
        }

        return summary;
    }
}
