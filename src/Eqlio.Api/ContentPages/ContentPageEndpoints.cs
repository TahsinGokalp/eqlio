using Eqlio.Api.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Documents.AudioVersions;
using Eqlio.Core.Documents.ContentPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.ContentPages;

/// <summary>Settings under the <c>ContentPages</c> configuration section.</summary>
public class ContentPageOptions
{
    public const string Section = "ContentPages";

    /// <summary>
    /// The address the short addresses start with, on the organisation's own domain
    /// (<c>https://access.example.org</c>), when it is not the installation's <c>PublicUrl</c>. It must lead to this
    /// installation's <c>/c/</c> path.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>The setting checked like <c>PublicUrl</c>: an http or https address without a path, or null.</summary>
    public static string? Validate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            uri.AbsolutePath != "/" || uri.Query.Length > 0 || uri.Fragment.Length > 0 || uri.UserInfo.Length > 0)
        {
            throw new InvalidOperationException(
                "ContentPages:BaseUrl must be an http or https address without a path, for example https://access.example.org.");
        }

        return uri.GetLeftPart(UriPartial.Authority);
    }
}

/// <summary>
/// A project's accessible content pages: the pages QR codes on printed material open, each offering an audio
/// version, a sign-language video, an easy-to-read text, the full text and a large-print view; and their codes as SVG
/// and PNG (see <c>docs/content-pages.md</c>). Visitors open them through <see cref="ContentPagePublicEndpoints"/>.
/// </summary>
public static class ContentPageEndpoints
{
    public static void MapContentPageEndpoints(this RouteGroupBuilder api)
    {
        var pages = api.MapGroup("/projects/{id:guid}/content-pages").WithTags("Content pages");
        pages.MapGet("", List)
            .WithSummary("The project's content pages with their short addresses, where those addresses start, and the audio versions and sign-language videos they can offer")
            .Produces<ContentPageListDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        pages.MapPost("", Create)
            .WithSummary("Make a content page with a permanent short address; unguessable=true gives it a long, unguessable one")
            .Produces<ContentPageDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        pages.MapGet("/{pageId:guid}", Get)
            .WithSummary("A content page")
            .Produces<ContentPageDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        pages.MapPut("/{pageId:guid}", Update)
            .WithSummary("Change what a content page offers; its short address, and so its printed codes, stay the same")
            .Produces<ContentPageDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        pages.MapDelete("/{pageId:guid}", Delete)
            .WithSummary("Delete a content page; its printed codes then lead to a page saying it is not found")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        pages.MapGet("/{pageId:guid}/qr", Qr)
            .WithSummary("The page's QR code: format=svg (with frame=true, caption and address=true for the lines under it) or format=png (size in pixels; code and frame only); level is L, M, Q (default) or H")
            .Produces(StatusCodes.Status200OK, contentType: "image/svg+xml")
            .Produces(StatusCodes.Status200OK, contentType: "image/png")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>
    /// Where short addresses start: <c>ContentPages:BaseUrl</c>, the installation's <c>PublicUrl</c>, or the address
    /// the request came to; and which of these it is.
    /// </summary>
    internal static (string? Url, string Source) Base(IOptions<ContentPageOptions> options, PublicAddress publicAddress, HttpRequest request)
    {
        if (ContentPageOptions.Validate(options.Value.BaseUrl) is { } configured)
        {
            return (configured, "contentPages");
        }

        return publicAddress.Url is { } url
            ? (url, "publicUrl")
            : (ReportEndpoints.InstallationUrl(publicAddress, request), "request");
    }

    private static async Task<IResult> List(
        Guid id, HttpContext http, EqlioDbContext db, IOptions<ContentPageOptions> options, PublicAddress publicAddress,
        CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var (baseUrl, source) = Base(options, publicAddress, http.Request);
        var pages = await db.ContentPages.AsNoTracking()
            .Where(p => p.ProjectId == id)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
        var audio = await db.AudioVersions.AsNoTracking()
            .Where(v => v.ProjectId == id)
            .OrderBy(v => v.Title)
            .Select(v => new ContentPageAudioOptionDto(v.Id, v.Title, v.Language, v.Confirmed))
            .ToListAsync(cancellationToken);
        var videos = await db.SignLanguageVideos.AsNoTracking()
            .Where(v => v.ProjectId == id)
            .OrderBy(v => v.Title)
            .Select(v => new ContentPageVideoOptionDto(v.Id, v.Title, v.Language))
            .ToListAsync(cancellationToken);
        return Results.Ok(new ContentPageListDto(
            [.. pages.Select(p => ContentPageDto.From(p, baseUrl, audio))],
            baseUrl,
            source,
            audio,
            videos));
    }

    private static async Task<IResult> Get(
        Guid id, Guid pageId, HttpContext http, EqlioDbContext db, IOptions<ContentPageOptions> options, PublicAddress publicAddress,
        CancellationToken cancellationToken)
    {
        var page = await db.ContentPages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pageId && p.ProjectId == id, cancellationToken);
        return page is null
            ? Results.NotFound()
            : Results.Ok(await DtoAsync(db, page, Base(options, publicAddress, http.Request).Url, cancellationToken));
    }

    private static async Task<IResult> Create(
        Guid id, ContentPageRequest request, HttpContext http, EqlioDbContext db, IOptions<ContentPageOptions> options,
        PublicAddress publicAddress, TimeProvider time, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var errors = await ValidateAsync(db, id, request, cancellationToken);
        if (await db.ContentPages.CountAsync(p => p.ProjectId == id, cancellationToken) >= ContentPage.MaxPerProject)
        {
            errors["title"] = [$"A project can have at most {ContentPage.MaxPerProject} content pages."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var length = request.Unguessable == true ? ContentPage.LongSlugLength : ContentPage.ShortSlugLength;
        var slug = ContentPage.NewSlug(length);
        while (await db.ContentPages.AnyAsync(p => p.Slug == slug, cancellationToken))
        {
            slug = ContentPage.NewSlug(length);
        }

        var user = http.CurrentUser();
        var now = time.GetUtcNow();
        var page = new ContentPage
        {
            Id = Guid.CreateVersion7(),
            ProjectId = id,
            Slug = slug,
            Title = request.Title!.Trim(),
            Language = Languages.Normalize(request.Language)!,
            CreatedById = user.Id,
            CreatedByEmail = user.Email,
            CreatedAt = now,
        };
        Apply(page, request, now);
        db.ContentPages.Add(page);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/projects/{id}/content-pages/{page.Id}",
            await DtoAsync(db, page, Base(options, publicAddress, http.Request).Url, cancellationToken));
    }

    private static async Task<IResult> Update(
        Guid id, Guid pageId, ContentPageRequest request, HttpContext http, EqlioDbContext db, IOptions<ContentPageOptions> options,
        PublicAddress publicAddress, TimeProvider time, CancellationToken cancellationToken)
    {
        var page = await db.ContentPages.FirstOrDefaultAsync(p => p.Id == pageId && p.ProjectId == id, cancellationToken);
        if (page is null)
        {
            return Results.NotFound();
        }

        var errors = await ValidateAsync(db, id, request, cancellationToken);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        // The short address is never changed: printed codes hold it.
        page.Title = request.Title!.Trim();
        page.Language = Languages.Normalize(request.Language)!;
        Apply(page, request, time.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await DtoAsync(db, page, Base(options, publicAddress, http.Request).Url, cancellationToken));
    }

    private static async Task<IResult> Delete(Guid id, Guid pageId, EqlioDbContext db, CancellationToken cancellationToken) =>
        await db.ContentPages.Where(p => p.Id == pageId && p.ProjectId == id).ExecuteDeleteAsync(cancellationToken) > 0
            ? Results.NoContent()
            : Results.NotFound();

    private static async Task<IResult> Qr(
        Guid id, Guid pageId, string? format, string? level, bool? frame, string? caption, bool? address, int? size,
        HttpContext http, EqlioDbContext db, IOptions<ContentPageOptions> options, PublicAddress publicAddress,
        CancellationToken cancellationToken)
    {
        var page = await db.ContentPages.AsNoTracking()
            .Where(p => p.Id == pageId && p.ProjectId == id)
            .Select(p => new { p.Slug })
            .FirstOrDefaultAsync(cancellationToken);
        if (page is null)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var correction = QrErrorCorrection.Q;
        if (!string.IsNullOrEmpty(level) && !Enum.TryParse(level, ignoreCase: true, out correction))
        {
            errors["level"] = ["The error correction level is L, M, Q or H."];
        }

        var png = string.Equals(format, "png", StringComparison.OrdinalIgnoreCase);
        if (!png && !string.IsNullOrEmpty(format) && !string.Equals(format, "svg", StringComparison.OrdinalIgnoreCase))
        {
            errors["format"] = ["The format is svg or png."];
        }

        if (caption is { Length: > QrCodeImage.CaptionMaxLength })
        {
            errors["caption"] = [$"The caption can have at most {QrCodeImage.CaptionMaxLength} characters."];
        }

        if (size is < 100 or > QrCodeImage.PngMaxPixels)
        {
            errors["size"] = [$"The size is 100 to {QrCodeImage.PngMaxPixels} pixels."];
        }

        if (Base(options, publicAddress, http.Request).Url is not { } baseUrl)
        {
            errors["address"] = ["The installation's address is not known; set PublicUrl or ContentPages:BaseUrl."];
        }
        else if (errors.Count == 0)
        {
            var url = baseUrl + ContentPageHtml.PathOf(page.Slug);
            var name = $"qr-{page.Slug}";
            return png
                ? Results.File(QrCodeImage.Png(url, correction, frame == true, size ?? 1200), "image/png", name + ".png")
                : Results.File(
                    System.Text.Encoding.UTF8.GetBytes(QrCodeImage.Svg(url, new QrCodeStyle(
                        correction, frame == true, string.IsNullOrWhiteSpace(caption) ? null : caption.Trim(), address == true ? ShortForm(url) : null))),
                    "image/svg+xml",
                    name + ".svg");
        }

        return Results.ValidationProblem(errors);
    }

    /// <summary>The address as people type it: without <c>https://</c>.</summary>
    public static string ShortForm(string url) =>
        url.StartsWith("https://", StringComparison.Ordinal) ? url["https://".Length..] : url;

    private static void Apply(ContentPage page, ContentPageRequest request, DateTimeOffset now)
    {
        page.AudioVersionId = request.AudioVersionId;
        page.SignLanguageVideoId = request.SignLanguageVideoId;
        page.EasyReadText = string.IsNullOrWhiteSpace(request.EasyReadText) ? null : request.EasyReadText.Trim();
        page.FullText = string.IsNullOrWhiteSpace(request.FullText) ? null : request.FullText.Trim();
        page.LargePrint = request.LargePrint == true;
        page.Indexable = request.Indexable == true;
        page.UpdatedAt = now;
    }

    private static async Task<Dictionary<string, string[]>> ValidateAsync(
        EqlioDbContext db, Guid projectId, ContentPageRequest request, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors["title"] = ["Enter a title."];
        }
        else if (request.Title.Trim().Length > ContentPage.TitleMaxLength)
        {
            errors["title"] = [$"The title can have at most {ContentPage.TitleMaxLength} characters."];
        }

        if (Languages.Normalize(request.Language) is null)
        {
            errors["language"] = ["Enter the content's language as a language tag, for example tr or de-CH."];
        }

        if (request.AudioVersionId is { } audio &&
            !await db.AudioVersions.AnyAsync(v => v.Id == audio && v.ProjectId == projectId, cancellationToken))
        {
            errors["audioVersionId"] = ["The audio version is not one of this project's."];
        }

        if (request.SignLanguageVideoId is { } video &&
            !await db.SignLanguageVideos.AnyAsync(v => v.Id == video && v.ProjectId == projectId, cancellationToken))
        {
            errors["signLanguageVideoId"] = ["The sign-language video is not one of this project's."];
        }

        if (request.EasyReadText is { Length: > ContentPage.EasyReadMaxLength })
        {
            errors["easyReadText"] = [$"The easy-to-read text can have at most {ContentPage.EasyReadMaxLength} characters."];
        }

        if (request.FullText is { Length: > ContentPage.FullTextMaxLength })
        {
            errors["fullText"] = [$"The full text can have at most {ContentPage.FullTextMaxLength} characters."];
        }

        var hasText = !string.IsNullOrWhiteSpace(request.FullText) || !string.IsNullOrWhiteSpace(request.EasyReadText);
        if (request.LargePrint == true && !hasText)
        {
            errors["largePrint"] = ["A large-print view needs the full text or the easy-to-read text."];
        }

        if (request.AudioVersionId is null && request.SignLanguageVideoId is null && !hasText)
        {
            errors["alternatives"] = ["Offer at least one version: an audio version, a sign-language video, an easy-to-read text or the full text."];
        }

        return errors;
    }

    private static async Task<ContentPageDto> DtoAsync(EqlioDbContext db, ContentPage page, string? baseUrl, CancellationToken cancellationToken)
    {
        var audio = page.AudioVersionId is { } audioId
            ? await db.AudioVersions.AsNoTracking()
                .Where(v => v.Id == audioId)
                .Select(v => new ContentPageAudioOptionDto(v.Id, v.Title, v.Language, v.Confirmed))
                .ToListAsync(cancellationToken)
            : [];
        return ContentPageDto.From(page, baseUrl, audio);
    }
}

/// <param name="Unguessable">On creation only: a long address (26 characters) that cannot be guessed, instead of a short one (8).</param>
public record ContentPageRequest(
    string? Title,
    string? Language,
    Guid? AudioVersionId,
    Guid? SignLanguageVideoId,
    string? EasyReadText,
    string? FullText,
    bool? LargePrint,
    bool? Indexable,
    bool? Unguessable = null);

/// <param name="BaseSource"><c>contentPages</c> (the <c>ContentPages:BaseUrl</c> setting), <c>publicUrl</c> or <c>request</c> (neither is set).</param>
public record ContentPageListDto(
    List<ContentPageDto> Items,
    string? BaseUrl,
    string BaseSource,
    List<ContentPageAudioOptionDto> AudioVersions,
    List<ContentPageVideoOptionDto> SignLanguageVideos);

public record ContentPageAudioOptionDto(Guid Id, string Title, string Language, bool Confirmed);

public record ContentPageVideoOptionDto(Guid Id, string Title, string Language);

/// <param name="Address">The short address the QR code holds; null when the installation's address is not known.</param>
/// <param name="Alternatives">What the page offers visitors now: <c>audio</c> (a confirmed audio version only), <c>signLanguage</c>, <c>easyRead</c>, <c>fullText</c>, <c>largePrint</c>.</param>
public record ContentPageDto(
    Guid Id,
    string Slug,
    string Path,
    string? Address,
    string Title,
    string Language,
    Guid? AudioVersionId,
    Guid? SignLanguageVideoId,
    string? EasyReadText,
    string? FullText,
    bool LargePrint,
    bool Indexable,
    List<string> Alternatives,
    long OpenCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static ContentPageDto From(ContentPage page, string? baseUrl, IReadOnlyList<ContentPageAudioOptionDto> audio)
    {
        var path = ContentPageHtml.PathOf(page.Slug);
        var confirmedAudio = page.AudioVersionId is { } audioId && audio.Any(a => a.Id == audioId && a.Confirmed);
        return new ContentPageDto(
            page.Id,
            page.Slug,
            path,
            baseUrl is null ? null : baseUrl + path,
            page.Title,
            page.Language,
            page.AudioVersionId,
            page.SignLanguageVideoId,
            page.EasyReadText,
            page.FullText,
            page.LargePrint,
            page.Indexable,
            [.. ContentPagePublicEndpoints.Alternatives(page, confirmedAudio).Select(a => a switch
            {
                ContentAlternative.Audio => "audio",
                ContentAlternative.Sign => "signLanguage",
                ContentAlternative.EasyRead => "easyRead",
                ContentAlternative.FullText => "fullText",
                _ => "largePrint",
            })],
            page.OpenCount,
            page.CreatedAt,
            page.UpdatedAt);
    }
}
