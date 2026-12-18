using System.Text.Json;
using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Ai.Review;

/// <summary>
/// Asks the model about each page the worker read, one request per page and kind that has something to judge, and
/// stores what it reports as findings. No request is sent for a kind the run did not count for the page, and an
/// unreadable answer is not asked for again, so a run never sends more requests than it showed before it started.
/// </summary>
public sealed class AiReviewer(
    EqlioDbContext db,
    AiService ai,
    EvidenceStore evidence,
    TimeProvider time,
    ILogger<AiReviewer> logger) : IAiReviewer
{
    public static AiTask TaskFor(AiReviewKind kind) => kind == AiReviewKind.AltText ? AiTask.AltText : AiTask.Review;

    public static string Name(AiReviewKind kind) => JsonNamingPolicy.CamelCase.ConvertName(kind.ToString());

    public async Task ReviewAsync(Guid runId, CancellationToken cancellationToken)
    {
        var run = await db.AiReviewRuns.FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);
        if (run is null)
        {
            return;
        }

        run.Status = AiReviewRunStatus.Reviewing;
        run.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(CancellationToken.None);

        var pageIds = await db.AiReviewPages
            .Where(p => p.RunId == runId && p.Status == AiReviewPageStatus.Read)
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
        foreach (var pageId in pageIds)
        {
            var page = await db.AiReviewPages.FirstAsync(p => p.Id == pageId, cancellationToken);
            await ReviewPageAsync(run, page, cancellationToken);
            page.UpdatedAt = run.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(CancellationToken.None);
        }

        run.Status = AiReviewRunStatus.Completed;
        run.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(CancellationToken.None);
    }

    private async Task ReviewPageAsync(AiReviewRun run, AiReviewPage page, CancellationToken cancellationToken)
    {
        var content = page.Content ?? new AiReviewContent();
        var pageLanguage = AltTextPrompt.PrimaryLanguage(content.Language);
        var outcomes = new Dictionary<string, string>(page.Outcomes);
        foreach (var kind in run.Kinds.Where(page.Kinds.Contains))
        {
            var name = Name(kind);
            if (kind == AiReviewKind.PlainLanguage && !AiReviewItems.SupportsLanguage(pageLanguage))
            {
                outcomes[name] = "unsupportedLanguage";
                continue;
            }

            var items = AiReviewItems.For(kind, content);
            if (items.Count == 0)
            {
                outcomes[name] = "nothing";
                continue;
            }

            try
            {
                outcomes[name] = await ReviewKindAsync(run, page, kind, content, items, pageLanguage, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "AI review of page {PageId} ({Kind}) failed", page.PageId, kind);
                outcomes[name] = "requestFailed";
            }
        }

        page.Outcomes = outcomes;
        var tried = outcomes.Values.Where(v => v is not ("nothing" or "unsupportedLanguage")).ToList();
        if (tried.Count > 0 && tried.All(v => v != "done"))
        {
            page.Status = AiReviewPageStatus.Failed;
            page.Error = tried[0];
        }
        else
        {
            page.Status = AiReviewPageStatus.Done;
            page.Error = null;
        }
    }

    private async Task<string> ReviewKindAsync(
        AiReviewRun run,
        AiReviewPage page,
        AiReviewKind kind,
        AiReviewContent content,
        IReadOnlyList<AiReviewItem> items,
        string? pageLanguage,
        CancellationToken cancellationToken)
    {
        List<AiImage>? images = null;
        if (kind == AiReviewKind.AltText)
        {
            images = [];
            var kept = new List<AiReviewItem>();
            foreach (var item in items)
            {
                if (evidence.Resolve(item.ImagePath) is { } path && File.Exists(path))
                {
                    images.Add(new AiImage("image/jpeg", await File.ReadAllBytesAsync(path, cancellationToken)));
                    kept.Add(item with { Number = kept.Count + 1 });
                }
            }

            items = kept;
            if (items.Count == 0)
            {
                return "nothing";
            }
        }

        var prompt = AiReviewPrompt.Build(kind, content, items, pageLanguage, run.Language, images);
        AiResult result;
        try
        {
            run.RequestsSent++;
            result = await ai.CompleteAsync(TaskFor(kind), prompt, cancellationToken);
        }
        catch (AiNotConfiguredException)
        {
            run.RequestsSent--;
            return "notConfigured";
        }
        catch (AiRequestFailedException)
        {
            // The reason is in the usage records.
            return "requestFailed";
        }

        if (AiReviewPrompt.Parse(result.Text, items.Count) is not { } answers)
        {
            return "unreadable";
        }

        var now = time.GetUtcNow();
        foreach (var answer in answers)
        {
            var item = items[answer.Item - 1];
            db.AiReviewFindings.Add(new AiReviewFinding
            {
                RunId = run.Id,
                ScanId = run.ScanId,
                PageId = page.PageId,
                Kind = kind,
                Selector = item.Selector is null ? null : Cut(item.Selector, AiReviewFinding.SelectorMaxLength),
                Excerpt = Cut(item.Excerpt, AiReviewFinding.ExcerptMaxLength),
                Problem = answer.Problem,
                Suggestion = answer.Suggestion,
                Confidence = answer.Confidence,
                ImagePath = item.ImagePath,
                Status = AiReviewFindingStatus.Open,
                ProviderId = result.ProviderId,
                Model = result.Model,
                CreatedAt = now,
            });
        }

        return "done";
    }

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..(length - 1)] + "…";
}
