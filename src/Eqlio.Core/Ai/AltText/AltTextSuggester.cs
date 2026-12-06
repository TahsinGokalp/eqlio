using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Eqlio.Core.Ai.AltText;

/// <summary>Asks the model of the <c>altText</c> task for each image the worker has taken, one request per image.</summary>
public sealed class AltTextSuggester(
    EqlioDbContext db,
    AiService ai,
    EvidenceStore evidence,
    TimeProvider time,
    ILogger<AltTextSuggester> logger) : IAltTextSuggester
{
    public async Task SuggestAsync(Guid[] suggestionIds, CancellationToken cancellationToken)
    {
        foreach (var id in suggestionIds)
        {
            var suggestion = await db.AltTextSuggestions
                .FirstOrDefaultAsync(s => s.Id == id && s.Status == AltTextStatus.Suggesting, cancellationToken);
            if (suggestion is null)
            {
                continue;
            }

            try
            {
                await SuggestOneAsync(suggestion, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Alt text suggestion {SuggestionId} failed", id);
                Fail(suggestion, "requestFailed");
            }

            suggestion.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(CancellationToken.None);
        }
    }

    private async Task SuggestOneAsync(AltTextSuggestion suggestion, CancellationToken cancellationToken)
    {
        if (evidence.Resolve(suggestion.ImagePath) is not { } path || !File.Exists(path) || suggestion.Context is null)
        {
            Fail(suggestion, "notFound");
            return;
        }

        var image = new AiImage("image/jpeg", await File.ReadAllBytesAsync(path, cancellationToken));
        var input = new AltTextInput(suggestion.Kind, suggestion.Reason, suggestion.CurrentAlt, suggestion.Context, image);
        var prompt = AltTextPrompt.Build(input, suggestion.Language, suggestion.NoteLanguage);
        AltTextAnswer? answer = null;
        try
        {
            var result = await ai.CompleteAsync(AiTask.AltText, prompt, cancellationToken);
            suggestion.ProviderId = result.ProviderId;
            suggestion.Model = result.Model;
            answer = AltTextPrompt.Parse(result.Text);

            // An answer that contradicts what is known about the image (a link's only content called decorative) is
            // asked for once more, with the reason.
            if (answer is not null && AltTextPrompt.Correction(answer, suggestion.Context, suggestion.Language) is { } correction)
            {
                var again = await ai.CompleteAsync(
                    AiTask.AltText,
                    prompt with { Messages = [.. prompt.Messages, AiMessage.Assistant(result.Text), AiMessage.User(correction)] },
                    cancellationToken);
                var second = AltTextPrompt.Parse(again.Text);
                answer = second is not null && AltTextPrompt.Correction(second, suggestion.Context, suggestion.Language) is null ? second : null;
            }
        }
        catch (AiNotConfiguredException)
        {
            Fail(suggestion, "notConfigured");
            return;
        }
        catch (AiRequestFailedException)
        {
            // The reason is in the usage records.
            Fail(suggestion, "requestFailed");
            return;
        }

        if (answer is null)
        {
            Fail(suggestion, "unreadable");
            return;
        }

        suggestion.Status = AltTextStatus.Ready;
        suggestion.Error = null;
        suggestion.Role = answer.Role;
        suggestion.SuggestedAlt = answer.Alt;
        suggestion.LongDescription = answer.LongDescription;
        suggestion.Note = answer.Note;
        suggestion.Review = AltTextReview.Draft;
        suggestion.ApprovedAlt = null;
        suggestion.ReviewedAt = null;
        suggestion.ReviewedById = null;
    }

    private static void Fail(AltTextSuggestion suggestion, string error)
    {
        suggestion.Status = AltTextStatus.Failed;
        suggestion.Error = error;
    }
}
