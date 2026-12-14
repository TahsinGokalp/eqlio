using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Scans;
using Eqlio.Core.SignLanguage;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Eqlio.Api.SignLanguage;

/// <summary>
/// A project's library of recorded sign-language videos: uploading them with their transcript, and binding them to
/// pages, sections, documents and videos of the site (see <c>docs/sign-language.md</c>). Visitors get them through
/// <see cref="SignLanguagePublicEndpoints"/>.
/// </summary>
public static class SignLanguageEndpoints
{
    public static void MapSignLanguageEndpoints(this RouteGroupBuilder api)
    {
        var library = api.MapGroup("/projects/{id:guid}/sign-language").WithTags("Sign language");
        library.MapGet("", List)
            .WithSummary("The project's sign-language videos with their bindings, the upload limits and which pages have a video")
            .Produces<SignLanguageLibraryDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        library.MapPost("", Upload)
            .WithSummary("Upload a sign-language video: an MP4 or WebM file with its title, sign language, transcript and, if wanted, the interpreter")
            .Accepts<SignLanguageUploadForm>("multipart/form-data")
            .Produces<SignLanguageVideoDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        library.MapPut("/{videoId:guid}", Update)
            .WithSummary("Change a video's title, sign language, interpreter and transcript")
            .Produces<SignLanguageVideoDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        library.MapDelete("/{videoId:guid}", Delete)
            .WithSummary("Delete a video with its files and bindings")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        library.MapPost("/{videoId:guid}/bindings", AddBinding)
            .WithSummary("Bind a video to a page, a section of a page (a CSS selector or a heading), a document or a video of the site")
            .Produces<SignLanguageVideoDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        library.MapDelete("/{videoId:guid}/bindings/{bindingId:long}", DeleteBinding)
            .WithSummary("Remove a binding of a video")
            .Produces<SignLanguageVideoDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> List(
        Guid id, EqlioDbContext db, IOptions<SignLanguageOptions> options, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().Where(p => p.Id == id).Select(p => new { p.BaseUrl }).FirstOrDefaultAsync(cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        var videos = await db.SignLanguageVideos.AsNoTracking()
            .Where(v => v.ProjectId == id)
            .Include(v => v.Bindings)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(cancellationToken);

        // The latest completed site or page scan, to say how many of its pages have a video.
        var scan = await db.Scans.AsNoTracking()
            .Where(s => s.ProjectId == id && s.Status == ScanStatus.Completed && s.FlowId == null)
            .OrderByDescending(s => s.FinishedAt)
            .Select(s => new { s.Id, s.FinishedAt })
            .FirstOrDefaultAsync(cancellationToken);
        List<string> scanned = scan is null
            ? []
            : await db.ScanPages.AsNoTracking().Where(p => p.ScanId == scan.Id).Select(p => p.Url).ToListAsync(cancellationToken);

        var settings = options.Value;
        return Results.Ok(new SignLanguageLibraryDto(
            [.. videos.Select(v => SignLanguageVideoDto.From(v))],
            [.. SignLanguages.All.Select(l => new SignLanguageDto(l.Code, l.Abbreviation))],
            settings.MaxBytes,
            settings.MaxSeconds,
            settings.MakesRenditions,
            Coverage(project.BaseUrl, videos, scan?.Id, scan?.FinishedAt, scanned)));
    }

    /// <summary>Which pages have a video for the whole page or a part of it, the home page among them.</summary>
    private static SignLanguageCoverageDto Coverage(
        string baseUrl, List<SignLanguageVideo> videos, Guid? scanId, DateTimeOffset? scannedAt, List<string> scanned)
    {
        var pages = videos
            .SelectMany(v => v.Bindings.Where(b => b.Kind is BindingKind.Page or BindingKind.Section).Select(b => (Video: v, Binding: b)))
            .GroupBy(x => x.Binding.Url, StringComparer.Ordinal)
            .Select(g => new CoveredPageDto(
                g.Key,
                g.Any(x => x.Binding.Kind == BindingKind.Page),
                g.Count(x => x.Binding.Kind == BindingKind.Section),
                [.. g.Select(x => x.Video.Title).Distinct(StringComparer.Ordinal)]))
            .OrderBy(p => p.Url, StringComparer.Ordinal)
            .ToList();

        var covered = pages.Where(p => p.WholePage).Select(p => p.Url).ToHashSet(StringComparer.Ordinal);
        var home = SignLanguageUrls.Normalize(baseUrl) ?? baseUrl;
        var scannedUrls = scanned.Select(u => SignLanguageUrls.Normalize(u) ?? u).Distinct(StringComparer.Ordinal).ToList();
        return new SignLanguageCoverageDto(
            home,
            covered.Contains(home),
            pages,
            videos.Sum(v => v.Bindings.Count(b => b.Kind == BindingKind.Document)),
            videos.Sum(v => v.Bindings.Count(b => b.Kind == BindingKind.Video)),
            scanId,
            scannedAt,
            scannedUrls.Count,
            scannedUrls.Count(covered.Contains));
    }

    private static async Task<IResult> Upload(
        Guid id,
        HttpContext context,
        EqlioDbContext db,
        EvidenceStore store,
        SignLanguageRenditions renditions,
        IOptions<SignLanguageOptions> options,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var settings = options.Value;
        var request = context.Request;
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var contentType)
            || !contentType.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase)
            || HeaderUtilities.RemoveQuotes(contentType.Boundary).Value is not { Length: > 0 } boundary)
        {
            return Problem("file", "Send the video as multipart/form-data.");
        }

        // The file is counted as it arrives; the server's own limit (30 MB) would stop longer videos.
        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
        {
            limit.MaxRequestBodySize = settings.MaxBytes + 1024 * 1024;
        }

        if (request.ContentLength is { } announced && announced > settings.MaxBytes + 1024 * 1024)
        {
            return Problem("file", TooLarge(settings));
        }

        if (await db.SignLanguageVideos.CountAsync(v => v.ProjectId == id, cancellationToken) >= SignLanguageVideo.MaxPerProject)
        {
            return Problem("file", $"A project can have at most {SignLanguageVideo.MaxPerProject} sign-language videos.");
        }

        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        string? temporary = null;
        string? fileName = null;
        long size = 0;
        try
        {
            var reader = new MultipartReader(boundary, request.Body) { HeadersLengthLimit = 16 * 1024 };
            while (await reader.ReadNextSectionAsync(cancellationToken) is { } section)
            {
                if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition)
                    || HeaderUtilities.RemoveQuotes(disposition.Name).Value is not { } name)
                {
                    continue;
                }

                if (name == "file" && disposition.IsFileDisposition())
                {
                    if (temporary is not null)
                    {
                        return Problem("file", "Send one file.");
                    }

                    fileName = HeaderUtilities.RemoveQuotes(disposition.FileNameStar.HasValue ? disposition.FileNameStar : disposition.FileName).Value;
                    temporary = store.TemporaryFile();
                    size = await CopyAsync(section.Body, temporary, settings.MaxBytes, cancellationToken);
                    if (size < 0)
                    {
                        return Problem("file", TooLarge(settings));
                    }
                }
                else if (name is "title" or "language" or "interpreter" or "transcript")
                {
                    using var text = new StreamReader(section.Body);
                    var value = await ReadLimitedAsync(text, SignLanguageVideo.TranscriptMaxLength + 1, cancellationToken);
                    fields[name] = value;
                }
            }

            var errors = new Dictionary<string, string[]>();
            var metadata = SignLanguageVideoRequest.FromFields(fields).Validate(errors);
            VideoFileInfo? info = null;
            if (temporary is null || size == 0)
            {
                errors["file"] = ["Choose a video file."];
            }
            else
            {
                await using (var stream = File.OpenRead(temporary))
                {
                    info = SignLanguageFile.Read(stream);
                }

                if (info is null)
                {
                    errors["file"] = ["Use an MP4 or WebM video."];
                }
                else if (info.DurationSeconds > settings.MaxSeconds)
                {
                    errors["file"] = [$"The video is longer than {Minutes(settings.MaxSeconds)}."];
                }
            }

            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var now = time.GetUtcNow();
            var videoId = Guid.CreateVersion7();
            var video = new SignLanguageVideo
            {
                Id = videoId,
                ProjectId = id,
                Title = metadata!.Title,
                Language = metadata.Language,
                Interpreter = metadata.Interpreter,
                Transcript = metadata.Transcript,
                FileName = EvidenceFile.SafeName(fileName),
                FilePath = EvidenceStore.SignLanguagePathFor(id, videoId, "original." + info!.Extension),
                ContentType = info.ContentType,
                FileSize = size,
                DurationSeconds = info.DurationSeconds is { } seconds ? Math.Round(seconds, 3) : null,
                RenditionStatus = settings.MakesRenditions ? RenditionStatus.Pending : RenditionStatus.None,
                CreatedAt = now,
                UpdatedAt = now,
            };
            store.MoveInto(temporary!, video.FilePath);
            temporary = null;
            db.SignLanguageVideos.Add(video);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                store.DeleteSignLanguageVideo(id, videoId);
                throw;
            }

            if (video.RenditionStatus == RenditionStatus.Pending)
            {
                renditions.Enqueue(videoId);
            }

            return Results.Created($"/api/projects/{id}/sign-language/{videoId}", SignLanguageVideoDto.From(video));
        }
        catch (InvalidDataException)
        {
            return Problem("file", "The upload could not be read. Try again.");
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Problem("file", TooLarge(settings));
        }
        finally
        {
            if (temporary is not null)
            {
                File.Delete(temporary);
            }
        }
    }

    /// <summary>Copies the stream to the file and returns its size, or -1 as soon as it passes <paramref name="max"/>.</summary>
    private static async Task<long> CopyAsync(Stream source, string path, long max, CancellationToken cancellationToken)
    {
        await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > max)
            {
                return -1;
            }

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        return total;
    }

    private static async Task<string> ReadLimitedAsync(StreamReader reader, int max, CancellationToken cancellationToken)
    {
        var buffer = new char[max];
        var total = 0;
        int read;
        while (total < max && (read = await reader.ReadAsync(buffer.AsMemory(total, max - total), cancellationToken)) > 0)
        {
            total += read;
        }

        return new string(buffer, 0, total);
    }

    private static string TooLarge(SignLanguageOptions settings) =>
        settings.MaxBytes >= 1024 * 1024
            ? $"The file is larger than {settings.MaxBytes / (1024 * 1024)} MB."
            : $"The file is larger than {Math.Max(1, settings.MaxBytes / 1024)} KB.";

    private static string Minutes(int seconds) => seconds switch
    {
        60 => "1 minute",
        _ when seconds % 60 == 0 => $"{seconds / 60} minutes",
        _ => $"{seconds} seconds",
    };

    private static IResult Problem(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    private static async Task<IResult> Update(
        Guid id, Guid videoId, SignLanguageVideoRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var video = await db.SignLanguageVideos.Include(v => v.Bindings).FirstOrDefaultAsync(v => v.Id == videoId && v.ProjectId == id, cancellationToken);
        if (video is null)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        if (request.Validate(errors) is not { } valid)
        {
            return Results.ValidationProblem(errors);
        }

        video.Title = valid.Title;
        video.Language = valid.Language;
        video.Interpreter = valid.Interpreter;
        video.Transcript = valid.Transcript;
        video.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(SignLanguageVideoDto.From(video));
    }

    private static async Task<IResult> Delete(Guid id, Guid videoId, EqlioDbContext db, EvidenceStore store, CancellationToken cancellationToken)
    {
        var deleted = await db.SignLanguageVideos.Where(v => v.Id == videoId && v.ProjectId == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        store.DeleteSignLanguageVideo(id, videoId);
        return Results.NoContent();
    }

    private static async Task<IResult> AddBinding(
        Guid id, Guid videoId, SignLanguageBindingRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var video = await db.SignLanguageVideos.Include(v => v.Bindings).FirstOrDefaultAsync(v => v.Id == videoId && v.ProjectId == id, cancellationToken);
        if (video is null)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        if (request.Validate(errors) is not { } binding)
        {
            return Results.ValidationProblem(errors);
        }

        if (video.Bindings.Count >= SignLanguageBinding.MaxPerVideo)
        {
            return Problem("url", $"A video can have at most {SignLanguageBinding.MaxPerVideo} bindings.");
        }

        if (video.Bindings.Any(b => b.Kind == binding.Kind && b.Url == binding.Url && b.Selector == binding.Selector && b.Heading == binding.Heading))
        {
            return Problem("url", "The video is already bound there.");
        }

        var now = time.GetUtcNow();
        binding.VideoId = videoId;
        binding.CreatedAt = now;
        video.Bindings.Add(binding);
        video.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/projects/{id}/sign-language/{videoId}", SignLanguageVideoDto.From(video));
    }

    private static async Task<IResult> DeleteBinding(
        Guid id, Guid videoId, long bindingId, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var video = await db.SignLanguageVideos.Include(v => v.Bindings).FirstOrDefaultAsync(v => v.Id == videoId && v.ProjectId == id, cancellationToken);
        var binding = video?.Bindings.FirstOrDefault(b => b.Id == bindingId);
        if (video is null || binding is null)
        {
            return Results.NotFound();
        }

        video.Bindings.Remove(binding);
        db.SignLanguageBindings.Remove(binding);
        video.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(SignLanguageVideoDto.From(video));
    }
}

/// <summary>The form of an upload; <c>file</c> is the video.</summary>
public record SignLanguageUploadForm(IFormFile File, string Title, string Language, string Transcript, string? Interpreter);

/// <summary>A video's details, checked and trimmed.</summary>
public record ValidSignLanguageVideo(string Title, string Language, string? Interpreter, string Transcript);

public record SignLanguageVideoRequest(string? Title, string? Language, string? Interpreter, string? Transcript)
{
    public static SignLanguageVideoRequest FromFields(IReadOnlyDictionary<string, string> fields) => new(
        fields.GetValueOrDefault("title"), fields.GetValueOrDefault("language"), fields.GetValueOrDefault("interpreter"), fields.GetValueOrDefault("transcript"));

    public ValidSignLanguageVideo? Validate(Dictionary<string, string[]> errors)
    {
        var title = Title?.Trim() ?? string.Empty;
        if (title.Length == 0)
        {
            errors["title"] = ["Enter a title."];
        }
        else if (title.Length > SignLanguageVideo.TitleMaxLength)
        {
            errors["title"] = [$"Use at most {SignLanguageVideo.TitleMaxLength} characters."];
        }

        var language = Language?.Trim() ?? string.Empty;
        if (!SignLanguages.Codes.Contains(language))
        {
            errors["language"] = [$"Choose one of: {string.Join(", ", SignLanguages.All.Select(l => l.Code))}."];
        }

        var interpreter = string.IsNullOrWhiteSpace(Interpreter) ? null : Interpreter.Trim();
        if (interpreter?.Length > SignLanguageVideo.InterpreterMaxLength)
        {
            errors["interpreter"] = [$"Use at most {SignLanguageVideo.InterpreterMaxLength} characters."];
        }

        var transcript = Transcript?.Trim() ?? string.Empty;
        if (transcript.Length == 0)
        {
            errors["transcript"] = ["Enter the text the video signs."];
        }
        else if (transcript.Length > SignLanguageVideo.TranscriptMaxLength)
        {
            errors["transcript"] = [$"Use at most {SignLanguageVideo.TranscriptMaxLength} characters."];
        }

        return errors.Count > 0 ? null : new ValidSignLanguageVideo(title, language, interpreter, transcript);
    }
}

/// <param name="Kind"><c>page</c>, <c>section</c>, <c>document</c> or <c>video</c>.</param>
/// <param name="Url">The page's address (page and section), the document's or the video file's.</param>
/// <param name="Selector">For a section: a CSS selector of its element. Give this or <paramref name="Heading"/>.</param>
/// <param name="Heading">For a section: the text of the heading it starts with.</param>
public record SignLanguageBindingRequest(BindingKind? Kind, string? Url, string? Selector, string? Heading)
{
    public SignLanguageBinding? Validate(Dictionary<string, string[]> errors)
    {
        if (Kind is not { } kind || !Enum.IsDefined(kind))
        {
            errors["kind"] = ["Choose page, section, document or video."];
            return null;
        }

        var url = Url?.Trim();
        var normalized = url?.Length > SignLanguageBinding.UrlMaxLength ? null : SignLanguageUrls.Normalize(url);
        if (normalized is null)
        {
            errors["url"] = ["Enter a full http or https address."];
        }

        string? selector = null;
        string? heading = null;
        if (kind == BindingKind.Section)
        {
            selector = string.IsNullOrWhiteSpace(Selector) ? null : Selector.Trim();
            heading = string.IsNullOrWhiteSpace(Heading) ? null : string.Join(' ', Heading.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if ((selector is null) == (heading is null))
            {
                errors["selector"] = ["Enter either a CSS selector or a heading's text."];
            }
            else if ((selector ?? heading)!.Length > SignLanguageBinding.SectionMaxLength)
            {
                errors[selector is null ? "heading" : "selector"] = [$"Use at most {SignLanguageBinding.SectionMaxLength} characters."];
            }
            else if (selector is not null && selector.IndexOfAny(['<', '{', '}', ';']) >= 0)
            {
                errors["selector"] = ["Enter a CSS selector, for example #opening-hours or main > section:nth-of-type(2)."];
            }
        }

        return errors.Count > 0
            ? null
            : new SignLanguageBinding { Kind = kind, Url = normalized!, Selector = selector, Heading = heading };
    }
}

public record SignLanguageDto(string Code, string Abbreviation);

public record SignLanguageBindingDto(long Id, BindingKind Kind, string Url, string? Selector, string? Heading);

public record SignLanguageRenditionDto(int Height, long FileSize);

/// <param name="PlayerPath">The embeddable player of this video on the installation.</param>
public record SignLanguageVideoDto(
    Guid Id,
    string Title,
    string Language,
    string? Interpreter,
    string Transcript,
    string FileName,
    string ContentType,
    long FileSize,
    double? DurationSeconds,
    RenditionStatus RenditionStatus,
    List<SignLanguageRenditionDto> Renditions,
    List<SignLanguageBindingDto> Bindings,
    string PlayerPath,
    string FilePath,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static SignLanguageVideoDto From(SignLanguageVideo video) => new(
        video.Id,
        video.Title,
        video.Language,
        video.Interpreter,
        video.Transcript,
        video.FileName,
        video.ContentType,
        video.FileSize,
        video.DurationSeconds,
        video.RenditionStatus,
        [.. video.Renditions.Select(r => new SignLanguageRenditionDto(r.Height, r.FileSize))],
        [.. video.Bindings.OrderBy(b => b.Id).Select(b => new SignLanguageBindingDto(b.Id, b.Kind, b.Url, b.Selector, b.Heading))],
        SignLanguagePublicEndpoints.PlayerPath(video.ProjectId, video.Id),
        SignLanguagePublicEndpoints.FilePath(video.ProjectId, video.Id, SignLanguagePublicEndpoints.OriginalName(video)),
        video.CreatedAt,
        video.UpdatedAt);
}

/// <param name="WholePage">Whether a video is bound to the whole page, rather than only to sections of it.</param>
public record CoveredPageDto(string Url, bool WholePage, int Sections, List<string> Videos);

/// <param name="HomePage">The project's start address, normalised as bindings are.</param>
/// <param name="HomePageCovered">Whether a video is bound to the whole home page (BITV 2.0 asks for one on a public body's home page).</param>
/// <param name="ScannedPages">The pages of the latest completed scan, when there is one.</param>
/// <param name="CoveredScannedPages">Of them, the pages with a video for the whole page.</param>
public record SignLanguageCoverageDto(
    string HomePage,
    bool HomePageCovered,
    List<CoveredPageDto> Pages,
    int Documents,
    int Videos,
    Guid? ScanId,
    DateTimeOffset? ScannedAt,
    int ScannedPages,
    int CoveredScannedPages);

/// <param name="Renditions">Whether smaller copies are made (ffmpeg is configured).</param>
public record SignLanguageLibraryDto(
    List<SignLanguageVideoDto> Videos,
    List<SignLanguageDto> Languages,
    long MaxBytes,
    int MaxSeconds,
    bool Renditions,
    SignLanguageCoverageDto Coverage);
