using System.Text;
using Eqlio.Api.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Ai.AltText;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Flows;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Ai;

/// <param name="Items">The images to suggest for, also again; null or empty with <see cref="All"/>.</param>
/// <param name="All">Every image of the scan that has no suggestion yet or whose suggestion failed.</param>
/// <param name="Lang">The interface language: the model's note is written in it, and so is the alternative of a page without a language.</param>
/// <param name="ConfirmSignedIn">The person agreed that images of pages behind the project's sign-in go to the provider.</param>
public record AltTextRequest(IReadOnlyList<AltTextImageRef>? Items, bool All, string? Lang, bool ConfirmSignedIn);

public record AltTextImageRef(long PageId, string Selector);

/// <param name="Review"><c>approved</c>, <c>rejected</c> or <c>draft</c>.</param>
/// <param name="Alt">With <c>approved</c>: the alternative as approved; by default the suggestion as it is.</param>
public record AltTextReviewRequest(string Review, string? Alt);

public record AltTextSuggestionDto(
    Guid Id,
    AltTextStatus Status,
    string? Error,
    string Language,
    AltTextRole? Role,
    string? SuggestedAlt,
    string? LongDescription,
    string? Note,
    string? Model,
    AltTextReview Review,
    string? ApprovedAlt,
    DateTimeOffset? ReviewedAt,
    bool HasImage,
    DateTimeOffset UpdatedAt)
{
    public static AltTextSuggestionDto From(AltTextSuggestion s) => new(
        s.Id, s.Status, s.Error, s.Language, s.Role, s.SuggestedAlt, s.LongDescription, s.Note, s.Model, s.Review,
        s.ApprovedAlt, s.ReviewedAt, s.ImagePath is not null, s.UpdatedAt);
}

public record AltTextImageDto(
    long PageId,
    string PageUrl,
    string Selector,
    string Kind,
    string? Source,
    string? CurrentAlt,
    AltTextReason Reason,
    bool InLink,
    string? LinkText,
    string? PageLanguage,
    AltTextSuggestionDto? Suggestion);

/// <param name="Enabled">The <c>altText</c> task has a model; without one nothing can be suggested.</param>
/// <param name="SignInRequired">The project signs in to its site, so its images need a separate confirmation before they are sent.</param>
/// <param name="EstimatedInputTokensPerImage">A rough figure for the estimate shown before a batch.</param>
public record AltTextListDto(
    bool Enabled,
    string? Provider,
    string? Model,
    bool SignInRequired,
    int EstimatedInputTokensPerImage,
    IReadOnlyList<AltTextImageDto> Images);

public record AltTextQueuedDto(int Queued, int Skipped);

/// <summary>
/// Suggestions of text alternatives for the images of a scan whose alternative is missing or looks wrong (AI-05).
/// An image goes to the provider only when someone asks for its suggestion, and an image of a site behind a sign-in
/// only with a separate confirmation. Suggestions are drafts until a person approves them; nothing is written to the site.
/// </summary>
public static class AltTextEndpoints
{
    /// <summary>The most images one request may queue.</summary>
    public const int MaxBatch = 500;

    /// <summary>
    /// A suggestion still waiting after this long is taken to be lost (its job stopped with the worker or the API)
    /// and may be asked for again.
    /// </summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(30);

    public static void MapAltTextEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/scans/{scanId:guid}/alt-text", List)
            .WithTags("AI")
            .WithSummary("The scan's images with a missing or doubtful text alternative, and their suggestions")
            .Produces<AltTextListDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        api.MapPost("/scans/{scanId:guid}/alt-text", Request)
            .WithTags("AI")
            .WithSummary("Queue suggestions for some or all of the scan's images; the images go to the provider of the altText task")
            .Produces<AltTextQueuedDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        api.MapGet("/scans/{scanId:guid}/alt-text/export", Export)
            .WithTags("AI")
            .WithSummary("The approved text alternatives of the scan as CSV")
            .Produces(StatusCodes.Status200OK, contentType: IssueCsv.ContentType)
            .ProducesProblem(StatusCodes.Status404NotFound);
        api.MapPut("/alt-text/{id:guid}/review", Review)
            .WithTags("AI")
            .WithSummary("Approve (optionally changed), reject or reset a suggestion")
            .Produces<AltTextSuggestionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
        api.MapGet("/alt-text/{id:guid}/image", Image)
            .WithTags("AI")
            .WithSummary("The image as it was taken from the page and sent to the model")
            .Produces(StatusCodes.Status200OK, contentType: "image/jpeg")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private sealed record Candidate(long PageId, string PageUrl, string? PageLanguage, Eqlio.Core.Scans.InventoryImage Image, AltTextReason Reason);

    private static async Task<List<Candidate>?> CandidatesAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken)
    {
        if (!await db.Scans.AnyAsync(s => s.Id == scanId, cancellationToken))
        {
            return null;
        }

        var pages = await (
                from page in db.ScanPages.AsNoTracking()
                join inventory in db.ScanPageInventories.AsNoTracking() on page.Id equals inventory.PageId
                where page.ScanId == scanId
                orderby page.Id
                select new { page.Id, Url = page.FinalUrl ?? page.Url, inventory.Data })
            .ToListAsync(cancellationToken);

        var candidates = new List<Candidate>();
        foreach (var page in pages)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var image in page.Data.Images)
            {
                if (seen.Add(image.Selector) && AltTextCandidates.Assess(image) is { } reason)
                {
                    candidates.Add(new Candidate(page.Id, page.Url, page.Data.Language, image, reason));
                }
            }
        }

        return candidates;
    }

    private static Task<bool> SignInRequiredAsync(EqlioDbContext db, Guid scanId, CancellationToken cancellationToken) =>
        db.Scans.AsNoTracking()
            .Where(s => s.Id == scanId)
            .Join(db.Projects, s => s.ProjectId, p => p.Id, (s, p) => p)
            .AnyAsync(p => p.Authentication != null
                || db.UserFlows.Any(f => f.ProjectId == p.Id && f.Kind == UserFlowKind.SignIn), cancellationToken);

    private static async Task<IResult> List(Guid scanId, EqlioDbContext db, AiService ai, CancellationToken cancellationToken)
    {
        var candidates = await CandidatesAsync(db, scanId, cancellationToken);
        if (candidates is null)
        {
            return Results.NotFound();
        }

        string? provider = null, model = null;
        try
        {
            var (setting, found) = await ai.ModelAsync(AiTask.AltText, cancellationToken);
            (provider, model) = (found.Name, setting.Model);
        }
        catch (AiNotConfiguredException)
        {
        }

        var suggestions = await db.AltTextSuggestions.AsNoTracking()
            .Where(s => s.ScanId == scanId)
            .ToDictionaryAsync(s => (s.PageId, s.Selector), cancellationToken);

        var images = candidates.Select(c => new AltTextImageDto(
                c.PageId,
                c.PageUrl,
                c.Image.Selector,
                c.Image.Kind,
                c.Image.Source,
                c.Image.Alt ?? (string.IsNullOrWhiteSpace(c.Image.Name) ? null : c.Image.Name),
                c.Reason,
                c.Image.InLink,
                c.Image.LinkText,
                AltTextPrompt.PrimaryLanguage(c.PageLanguage),
                suggestions.TryGetValue((c.PageId, c.Image.Selector), out var s) ? AltTextSuggestionDto.From(s) : null))
            .ToList();

        return Results.Ok(new AltTextListDto(
            provider is not null,
            provider,
            model,
            await SignInRequiredAsync(db, scanId, cancellationToken),
            AltTextPrompt.EstimatedInputTokens,
            images));
    }

    private static async Task<IResult> Request(
        Guid scanId,
        AltTextRequest request,
        HttpContext context,
        EqlioDbContext db,
        AiService ai,
        IAltTextQueue queue,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var language = request.Lang ?? "en";
        if (!ExplanationPrompt.SupportedLanguages.Contains(language))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["lang"] = [$"Use one of: {string.Join(", ", ExplanationPrompt.SupportedLanguages)}."],
            });
        }

        if (!request.All && request.Items is not { Count: > 0 })
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["items"] = ["Name the images, or ask for all."] });
        }

        var candidates = await CandidatesAsync(db, scanId, cancellationToken);
        if (candidates is null)
        {
            return Results.NotFound();
        }

        try
        {
            await ai.ModelAsync(AiTask.AltText, cancellationToken);
        }
        catch (AiNotConfiguredException)
        {
            return Results.Conflict(new ErrorCodeDto("notConfigured"));
        }

        // Pages behind a sign-in may show what only signed-in people should see; their images leave only when the
        // person says so, on top of asking for the suggestion.
        if (!request.ConfirmSignedIn && await SignInRequiredAsync(db, scanId, cancellationToken))
        {
            return Results.Conflict(new ErrorCodeDto("signInConfirmationRequired"));
        }

        var existing = await db.AltTextSuggestions
            .Where(s => s.ScanId == scanId)
            .ToDictionaryAsync(s => (s.PageId, s.Selector), cancellationToken);

        // "All" asks for the images without a suggestion and those whose suggestion failed; suggestions people may
        // have reviewed are asked again only by name.
        var now = time.GetUtcNow();
        bool InProgress(AltTextSuggestion s) =>
            s.Status is AltTextStatus.Queued or AltTextStatus.Suggesting && s.UpdatedAt > now - StaleAfter;
        var wanted = request.All
            ? candidates
                .Where(c => !existing.TryGetValue((c.PageId, c.Image.Selector), out var s)
                    || s.Status == AltTextStatus.Failed
                    || (s.Status != AltTextStatus.Ready && !InProgress(s)))
                .ToList()
            : candidates.Where(c => request.Items!.Any(i => i.PageId == c.PageId && i.Selector == c.Image.Selector)).ToList();
        if (wanted.Count == 0 && request.All)
        {
            return Results.Accepted(value: new AltTextQueuedDto(0, 0));
        }

        if (wanted.Count == 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["items"] = ["None of these images can be suggested for."] });
        }

        if (wanted.Count > MaxBatch)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["items"] = [$"Ask for at most {MaxBatch} images at once."] });
        }

        var userId = context.CurrentUser().Id;
        var queued = new List<Guid>();
        var skipped = 0;
        foreach (var candidate in wanted)
        {
            if (existing.TryGetValue((candidate.PageId, candidate.Image.Selector), out var suggestion))
            {
                if (InProgress(suggestion))
                {
                    skipped++;
                    continue;
                }
            }
            else
            {
                suggestion = new AltTextSuggestion
                {
                    Id = Guid.CreateVersion7(),
                    ScanId = scanId,
                    PageId = candidate.PageId,
                    Selector = candidate.Image.Selector,
                    Kind = candidate.Image.Kind,
                    CreatedAt = now,
                };
                db.AltTextSuggestions.Add(suggestion);
            }

            suggestion.Source = Cut(candidate.Image.Source, AltTextSuggestion.SourceMaxLength);
            suggestion.CurrentAlt = Cut(candidate.Image.Alt ?? (string.IsNullOrWhiteSpace(candidate.Image.Name) ? null : candidate.Image.Name), AltTextSuggestion.AltMaxLength);
            suggestion.Reason = candidate.Reason;
            suggestion.Status = AltTextStatus.Queued;
            suggestion.Error = null;
            suggestion.Language = AltTextPrompt.PrimaryLanguage(candidate.PageLanguage) ?? language;
            suggestion.NoteLanguage = language;
            suggestion.Role = null;
            suggestion.SuggestedAlt = null;
            suggestion.LongDescription = null;
            suggestion.Note = null;
            suggestion.Review = AltTextReview.Draft;
            suggestion.ApprovedAlt = null;
            suggestion.ReviewedAt = null;
            suggestion.ReviewedById = null;
            suggestion.RequestedById = userId;
            suggestion.UpdatedAt = now;
            queued.Add(suggestion.Id);
        }

        await db.SaveChangesAsync(cancellationToken);
        if (queued.Count > 0)
        {
            queue.Capture(queued);
        }

        return Results.Accepted(value: new AltTextQueuedDto(queued.Count, skipped));
    }

    private static async Task<IResult> Review(
        Guid id, AltTextReviewRequest request, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        AltTextReview? review = request.Review switch
        {
            "approved" => AltTextReview.Approved,
            "rejected" => AltTextReview.Rejected,
            "draft" => AltTextReview.Draft,
            _ => null,
        };
        if (review is not { } decision)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["review"] = ["Use approved, rejected or draft."] });
        }

        var alt = request.Alt?.Trim();
        if (alt is { Length: > AltTextSuggestion.AltMaxLength })
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["alt"] = [$"Keep it to {AltTextSuggestion.AltMaxLength} characters."],
            });
        }

        var suggestion = await db.AltTextSuggestions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (suggestion is null)
        {
            return Results.NotFound();
        }

        if (suggestion.Status != AltTextStatus.Ready)
        {
            return Results.Conflict(new ErrorCodeDto("notReady"));
        }

        suggestion.Review = decision;
        suggestion.ApprovedAlt = decision == AltTextReview.Approved ? alt ?? suggestion.SuggestedAlt ?? string.Empty : null;
        suggestion.ReviewedAt = decision == AltTextReview.Draft ? null : time.GetUtcNow();
        suggestion.ReviewedById = decision == AltTextReview.Draft ? null : context.CurrentUser().Id;
        suggestion.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(AltTextSuggestionDto.From(suggestion));
    }

    private static async Task<IResult> Image(Guid id, EqlioDbContext db, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        var path = await db.AltTextSuggestions.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => s.ImagePath)
            .FirstOrDefaultAsync(cancellationToken);
        return evidence.Resolve(path) is { } full && File.Exists(full)
            ? Results.File(full, "image/jpeg")
            : Results.NotFound();
    }

    public static readonly IReadOnlyList<string> CsvHeader =
        ["page", "selector", "image", "current_alt", "approved_alt", "role", "long_description", "language", "reviewed_utc"];

    private static async Task<IResult> Export(
        Guid scanId, string? lang, string? delimiter, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Scans.AnyAsync(s => s.Id == scanId, cancellationToken))
        {
            return Results.NotFound();
        }

        var rows = await (
                from suggestion in db.AltTextSuggestions.AsNoTracking()
                join page in db.ScanPages.AsNoTracking() on suggestion.PageId equals page.Id
                where suggestion.ScanId == scanId && suggestion.Review == AltTextReview.Approved
                orderby page.Id, suggestion.Selector
                select new { Url = page.FinalUrl ?? page.Url, suggestion })
            .ToListAsync(cancellationToken);

        var separator = delimiter switch
        {
            "comma" => ',',
            "semicolon" => ';',
            _ => lang is null or "en" ? ',' : ';',
        };
        var csv = new StringBuilder(IssueCsv.Row(CsvHeader, separator));
        foreach (var row in rows)
        {
            var s = row.suggestion;
            csv.Append(IssueCsv.Row(
                [
                    row.Url,
                    s.Selector,
                    s.Source ?? string.Empty,
                    s.CurrentAlt ?? string.Empty,
                    s.ApprovedAlt ?? string.Empty,
                    s.Role?.ToString().ToLowerInvariant() ?? string.Empty,
                    s.LongDescription ?? string.Empty,
                    s.Language,
                    s.ReviewedAt?.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
                ],
                separator));
        }

        // The byte order mark tells spreadsheets the file is UTF-8.
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();
        return Results.File(bytes, IssueCsv.ContentType, $"alt-text-{scanId:N}.csv");
    }

    private static string? Cut(string? text, int length) => text is null || text.Length <= length ? text : text[..length];
}
