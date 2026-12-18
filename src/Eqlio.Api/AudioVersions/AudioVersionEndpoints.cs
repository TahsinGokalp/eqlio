using System.Text;
using Eqlio.Api.Accounts;
using Eqlio.Api.Sharing;
using Eqlio.Core.Audits;
using Eqlio.Core.Data;
using Eqlio.Core.Documents.AudioVersions;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.AudioVersions;

/// <summary>
/// A project's audio versions of documents: made from an uploaded PDF, HTML, Markdown or text file or from pasted
/// text, checked and corrected section by section, listened to on their page, exported as one HTML file and shared by
/// link (see <c>docs/audio-versions.md</c>).
/// </summary>
public static class AudioVersionEndpoints
{
    public static void MapAudioVersionEndpoints(this RouteGroupBuilder api)
    {
        var versions = api.MapGroup("/projects/{id:guid}/audio-versions").WithTags("Audio versions");
        versions.MapGet("", List)
            .WithSummary("The project's audio versions, the upload limit and the server's speech engine, if one is set up")
            .Produces<AudioVersionListDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapPost("", Upload)
            .WithSummary("Make an audio version from a PDF with a text layer, an HTML, Markdown or text file; a scanned PDF is refused")
            .Accepts<AudioVersionUploadForm>("multipart/form-data")
            .Produces<AudioVersionDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapPost("/text", FromText)
            .WithSummary("Make an audio version from pasted text: plain text, Markdown or HTML")
            .Produces<AudioVersionDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapGet("/{versionId:guid}", Get)
            .WithSummary("An audio version with its sections")
            .Produces<AudioVersionDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapPut("/{versionId:guid}", Update)
            .WithSummary("Change an audio version's title, language and sections, and confirm them; changed text or language removes its audio")
            .Produces<AudioVersionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapDelete("/{versionId:guid}", Delete)
            .WithSummary("Delete an audio version with its audio and links")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapPost("/{versionId:guid}/audio", MakeAudio)
            .WithSummary("Have the server's speech engine make the version's audio; its text is sent to the engine")
            .Produces<AudioVersionDto>(StatusCodes.Status202Accepted)
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapDelete("/{versionId:guid}/audio", DeleteAudio)
            .WithSummary("Remove the server-made audio; the page reads with the browser's voices again")
            .Produces<AudioVersionDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapGet("/{versionId:guid}/page", Page)
            .WithSummary("The listening page: the whole text by section with a player")
            .Produces<string>(contentType: "text/html")
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapGet("/{versionId:guid}/audio/{unit:int}", AudioFile)
            .WithSummary("The server-made sound of one heading or sentence, numbered from 0 in reading order")
            .Produces(StatusCodes.Status200OK, contentType: "audio/mpeg")
            .ProducesProblem(StatusCodes.Status404NotFound);
        versions.MapGet("/{versionId:guid}/export", Export)
            .WithSummary("The listening page as one HTML file to download; with audio=true the server-made audio is inside it")
            .Produces<string>(contentType: "text/html")
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> List(Guid id, EqlioDbContext db, IOptions<AudioVersionOptions> options,
        IOptions<ReportSharingOptions> sharing, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var versions = await db.AudioVersions.AsNoTracking()
            .Where(v => v.ProjectId == id)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(cancellationToken);
        var settings = options.Value;
        return Results.Ok(new AudioVersionListDto(
            [.. versions.Select(v => AudioVersionSummaryDto.From(v))],
            settings.MaxBytes,
            SpeechDto.From(settings.Speech),
            sharing.Value.Enabled));
    }

    private static async Task<IResult> Upload(
        Guid id, HttpContext context, EqlioDbContext db, IOptions<AudioVersionOptions> options, TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var settings = options.Value;
        var request = context.Request;
        if (!request.HasFormContentType)
        {
            return Problem("file", "Send the document as multipart/form-data.");
        }

        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
        {
            limit.MaxRequestBodySize = settings.MaxBytes + 1024 * 1024;
        }

        if (request.ContentLength is { } announced && announced > settings.MaxBytes + 1024 * 1024)
        {
            return Problem("file", TooLarge(settings));
        }

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(new FormOptions { MultipartBodyLengthLimit = settings.MaxBytes + 1024 * 1024 }, cancellationToken);
        }
        catch (InvalidDataException)
        {
            return Problem("file", "The upload could not be read. Try again.");
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Problem("file", TooLarge(settings));
        }

        var file = form.Files.GetFile("file");
        if (file is null || file.Length == 0)
        {
            return Problem("file", "Choose a document.");
        }

        if (file.Length > settings.MaxBytes)
        {
            return Problem("file", TooLarge(settings));
        }

        byte[] bytes;
        await using (var stream = file.OpenReadStream())
        using (var buffer = new MemoryStream())
        {
            await stream.CopyToAsync(buffer, cancellationToken);
            bytes = buffer.ToArray();
        }

        var fileName = EvidenceFile.SafeName(file.FileName);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        AudioVersionSource source;
        DocumentExtraction extraction;
        if (bytes.AsSpan().StartsWith("%PDF-"u8) || bytes.AsSpan(0, Math.Min(bytes.Length, 1024)).IndexOf("%PDF-"u8) >= 0)
        {
            source = AudioVersionSource.Pdf;
            extraction = DocumentText.FromPdf(bytes);
        }
        else if (extension is ".pdf")
        {
            return Results.Conflict(new ErrorCodeDto("unreadable"));
        }
        else if (Utf8(bytes) is not { } text)
        {
            return Problem("file", "Use a PDF, or an HTML, Markdown or text file in UTF-8.");
        }
        else
        {
            source = extension switch
            {
                ".html" or ".htm" or ".xhtml" => AudioVersionSource.Html,
                ".md" or ".markdown" => AudioVersionSource.Markdown,
                ".txt" or ".text" => AudioVersionSource.Text,
                _ => text.TrimStart().StartsWith('<') ? AudioVersionSource.Html : AudioVersionSource.Text,
            };
            extraction = Extract(source, text);
        }

        return await CreateAsync(id, db, context, time, source, fileName, form["title"], form["language"], extraction, cancellationToken);
    }

    private static async Task<IResult> FromText(
        Guid id, AudioVersionTextRequest? body, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == id, cancellationToken))
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var source = body?.Format?.Trim().ToLowerInvariant() switch
        {
            "markdown" => AudioVersionSource.Markdown,
            "html" => AudioVersionSource.Html,
            "text" or null or "" => AudioVersionSource.Text,
            _ => (AudioVersionSource?)null,
        };
        if (source is null)
        {
            errors["format"] = ["Choose text, markdown or html."];
        }

        if (string.IsNullOrWhiteSpace(body?.Text))
        {
            errors["text"] = ["Enter the text."];
        }
        else if (body.Text.Length > AudioVersion.MaxCharacters * 2)
        {
            errors["text"] = [$"Use at most {AudioVersion.MaxCharacters} characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        return await CreateAsync(id, db, context, time, source!.Value, null, body!.Title, body.Language, Extract(source.Value, body.Text!), cancellationToken);
    }

    private static DocumentExtraction Extract(AudioVersionSource source, string text) => source switch
    {
        AudioVersionSource.Html => DocumentText.FromHtml(text),
        AudioVersionSource.Markdown => DocumentText.FromMarkdown(text),
        _ => DocumentText.FromText(text),
    };

    /// <summary>The bytes as UTF-8 text (a byte order mark taken off), or null when they are not.</summary>
    private static string? Utf8(byte[] bytes)
    {
        try
        {
            var text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes);
            return text.Contains('\0', StringComparison.Ordinal) ? null : text.TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static async Task<IResult> CreateAsync(
        Guid projectId, EqlioDbContext db, HttpContext http, TimeProvider time, AudioVersionSource source, string? fileName,
        string? title, string? language, DocumentExtraction extraction, CancellationToken cancellationToken)
    {
        if (extraction.Problem is { } problem)
        {
            return Results.Conflict(new ErrorCodeDto(problem switch
            {
                ExtractionProblem.Scanned => "scanned",
                ExtractionProblem.Encrypted => "encrypted",
                ExtractionProblem.Unreadable => "unreadable",
                _ => "noText",
            }));
        }

        var errors = new Dictionary<string, string[]>();
        var tag = string.IsNullOrWhiteSpace(language) ? extraction.Language : Languages.Normalize(language);
        if (tag is null)
        {
            errors["language"] = [string.IsNullOrWhiteSpace(language) ? "Choose the document's language." : "Use a language tag such as en, tr or de-CH."];
        }

        var name = Clean(title) ?? Clean(extraction.Title) ?? (fileName is null ? null : Clean(Path.GetFileNameWithoutExtension(fileName))) ?? FirstWords(extraction);
        if (name is null)
        {
            errors["title"] = ["Enter a title."];
        }
        else if (name.Length > AudioVersion.TitleMaxLength)
        {
            name = name[..AudioVersion.TitleMaxLength];
        }

        if (await db.AudioVersions.CountAsync(v => v.ProjectId == projectId, cancellationToken) >= AudioVersion.MaxPerProject)
        {
            errors["file"] = [$"A project can have at most {AudioVersion.MaxPerProject} audio versions."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var user = http.CurrentUser();
        var now = time.GetUtcNow();
        var version = new AudioVersion
        {
            Id = Guid.CreateVersion7(),
            ProjectId = projectId,
            Title = name!,
            Language = tag!,
            Source = source,
            FileName = fileName,
            Sections = [.. extraction.Sections],
            CreatedById = user.Id,
            CreatedByEmail = user.Email,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.AudioVersions.Add(version);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/projects/{projectId}/audio-versions/{version.Id}", AudioVersionDto.From(version, extraction.ImageOnlyPages));
    }

    /// <summary>The first sentence, shortened at a word, for pasted text without a title.</summary>
    private static string? FirstWords(DocumentExtraction extraction)
    {
        var first = Sentences.Of(extraction.Sections).FirstOrDefault()?.Text;
        if (first is null || first.Length <= 80)
        {
            return first;
        }

        var cut = first.LastIndexOf(' ', 80);
        return first[..(cut > 20 ? cut : 80)] + "…";
    }

    private static async Task<IResult> Get(Guid id, Guid versionId, EqlioDbContext db, CancellationToken cancellationToken) =>
        await FindAsync(db, id, versionId, cancellationToken) is { } version ? Results.Ok(AudioVersionDto.From(version)) : Results.NotFound();

    private static async Task<IResult> Update(
        Guid id, Guid versionId, AudioVersionUpdateRequest? body, EqlioDbContext db, EvidenceStore store, TimeProvider time,
        CancellationToken cancellationToken)
    {
        var version = await db.AudioVersions.FirstOrDefaultAsync(v => v.ProjectId == id && v.Id == versionId, cancellationToken);
        if (version is null)
        {
            return Results.NotFound();
        }

        var errors = new Dictionary<string, string[]>();
        var title = Clean(body?.Title);
        if (title is null)
        {
            errors["title"] = ["Enter a title."];
        }
        else if (title.Length > AudioVersion.TitleMaxLength)
        {
            errors["title"] = [$"Use at most {AudioVersion.TitleMaxLength} characters."];
        }

        var language = Languages.Normalize(body?.Language);
        if (language is null)
        {
            errors["language"] = ["Use a language tag such as en, tr or de-CH."];
        }

        var sections = new List<AudioSection>();
        var input = body?.Sections ?? [];
        if (input.Count == 0)
        {
            errors["sections"] = ["Keep at least one section."];
        }
        else if (input.Count > AudioVersion.MaxSections)
        {
            errors["sections"] = [$"Use at most {AudioVersion.MaxSections} sections."];
        }
        else
        {
            for (var i = 0; i < input.Count; i++)
            {
                var section = input[i];
                var heading = Clean(section.Heading);
                var text = Normalize(section.Text);
                if (heading is { Length: > AudioVersion.HeadingMaxLength })
                {
                    errors[$"sections[{i}].heading"] = [$"Use at most {AudioVersion.HeadingMaxLength} characters."];
                }

                if (text.Length > AudioVersion.SectionTextMaxLength)
                {
                    errors[$"sections[{i}].text"] = [$"Use at most {AudioVersion.SectionTextMaxLength} characters."];
                }

                if (heading is null && text.Length == 0)
                {
                    errors[$"sections[{i}].text"] = ["Enter a heading or text, or remove the section."];
                }

                if (heading is not null && i > 0 && section.Level is < 1 or > 6)
                {
                    errors[$"sections[{i}].level"] = ["Choose a level from 1 to 6."];
                }

                sections.Add(new AudioSection(heading, Math.Clamp(section.Level ?? 1, 1, 6), text));
            }

            if (sections.Sum(s => s.Text.Length) > AudioVersion.MaxCharacters)
            {
                errors["sections"] = [$"Use at most {AudioVersion.MaxCharacters} characters in all."];
            }
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var spoken = language != version.Language || !Sentences.Of(sections).Select(u => u.Text).SequenceEqual(Sentences.Of(version.Sections).Select(u => u.Text));
        version.Title = title!;
        version.Language = language!;
        version.Sections = sections;
        version.Confirmed = body!.Confirmed;
        version.UpdatedAt = time.GetUtcNow();
        if (spoken && version.AudioStatus != AudioStatus.None)
        {
            ClearAudio(version);
            store.DeleteAudioVersion(id, versionId);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(AudioVersionDto.From(version));
    }

    private static async Task<IResult> Delete(Guid id, Guid versionId, EqlioDbContext db, EvidenceStore store, CancellationToken cancellationToken)
    {
        var deleted = await db.AudioVersions.Where(v => v.ProjectId == id && v.Id == versionId).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            return Results.NotFound();
        }

        store.DeleteAudioVersion(id, versionId);
        return Results.NoContent();
    }

    private static async Task<IResult> MakeAudio(
        Guid id, Guid versionId, EqlioDbContext db, AudioVersionAudio audio, IOptions<AudioVersionOptions> options, TimeProvider time,
        CancellationToken cancellationToken)
    {
        var version = await db.AudioVersions.FirstOrDefaultAsync(v => v.ProjectId == id && v.Id == versionId, cancellationToken);
        if (version is null)
        {
            return Results.NotFound();
        }

        var speech = options.Value.Speech;
        if (!speech.IsConfigured)
        {
            return Results.Conflict(new ErrorCodeDto("notConfigured"));
        }

        if (!speech.Speaks(version.Language))
        {
            return Results.Conflict(new ErrorCodeDto("noVoice"));
        }

        if (version.AudioStatus == AudioStatus.Pending)
        {
            return Results.Accepted(value: AudioVersionDto.From(version));
        }

        ClearAudio(version);
        version.AudioStatus = AudioStatus.Pending;
        // A new moment, so that audio still being made for the version's earlier request is not taken for this one.
        version.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        audio.Enqueue(version.Id);
        return Results.Accepted(value: AudioVersionDto.From(version));
    }

    private static async Task<IResult> DeleteAudio(Guid id, Guid versionId, EqlioDbContext db, EvidenceStore store, TimeProvider time,
        CancellationToken cancellationToken)
    {
        var version = await db.AudioVersions.FirstOrDefaultAsync(v => v.ProjectId == id && v.Id == versionId, cancellationToken);
        if (version is null)
        {
            return Results.NotFound();
        }

        if (version.AudioStatus != AudioStatus.None)
        {
            ClearAudio(version);
            version.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
            store.DeleteAudioVersion(id, versionId);
        }

        return Results.Ok(AudioVersionDto.From(version));
    }

    private static void ClearAudio(AudioVersion version)
    {
        version.AudioStatus = AudioStatus.None;
        version.AudioError = null;
        version.AudioSentences = 0;
        version.AudioBytes = 0;
        version.AudioContentType = null;
        version.AudioVoice = null;
    }

    private static async Task<IResult> Page(Guid id, Guid versionId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (await FindAsync(db, id, versionId, cancellationToken) is not { } version)
        {
            return Results.NotFound();
        }

        ListeningAudio audio = version.AudioStatus == AudioStatus.Done
            ? new ListeningAudio.Files($"/api/projects/{id}/audio-versions/{versionId}/audio/", null, version.AudioVoice)
            : new ListeningAudio.Browser();
        return new ListeningPageResult(ListeningPage.Render(version, audio));
    }

    private static async Task<IResult> AudioFile(Guid id, Guid versionId, int unit, EqlioDbContext db, EvidenceStore store, CancellationToken cancellationToken)
    {
        var version = await FindAsync(db, id, versionId, cancellationToken);
        return version is null ? Results.NotFound() : AudioResult(store, version, unit);
    }

    /// <summary>The sound file of one reading unit of a version whose audio is done; 404 otherwise.</summary>
    public static IResult AudioResult(EvidenceStore store, AudioVersion version, int unit)
    {
        if (version.AudioStatus != AudioStatus.Done || unit < 0 || unit >= version.AudioSentences || version.AudioContentType is not { } contentType)
        {
            return Results.NotFound();
        }

        var path = store.Resolve(EvidenceStore.AudioVersionPathFor(version.ProjectId, version.Id, unit, Extension(contentType)));
        return path is not null && File.Exists(path) ? Results.File(path, contentType, enableRangeProcessing: true) : Results.NotFound();
    }

    private static string Extension(string contentType) => contentType switch
    {
        "audio/wav" => "wav",
        "audio/ogg" => "ogg",
        _ => "mp3",
    };

    private static async Task<IResult> Export(
        Guid id, Guid versionId, bool? audio, EqlioDbContext db, EvidenceStore store, IOptions<AudioVersionOptions> options,
        CancellationToken cancellationToken)
    {
        if (await FindAsync(db, id, versionId, cancellationToken) is not { } version)
        {
            return Results.NotFound();
        }

        ListeningAudio source = new ListeningAudio.Browser();
        if (audio == true)
        {
            if (version.AudioStatus != AudioStatus.Done)
            {
                return Results.Conflict(new ErrorCodeDto("noAudio"));
            }

            if (version.AudioBytes > options.Value.MaxExportAudioBytes)
            {
                return Results.Conflict(new ErrorCodeDto("audioTooLarge"));
            }

            var urls = new List<string>(version.AudioSentences);
            for (var unit = 0; unit < version.AudioSentences; unit++)
            {
                var path = store.Resolve(EvidenceStore.AudioVersionPathFor(version.ProjectId, version.Id, unit, Extension(version.AudioContentType!)));
                if (path is null || !File.Exists(path))
                {
                    return Results.Conflict(new ErrorCodeDto("noAudio"));
                }

                urls.Add($"data:{version.AudioContentType};base64,{Convert.ToBase64String(await File.ReadAllBytesAsync(path, cancellationToken))}");
            }

            source = new ListeningAudio.Embedded(urls, version.AudioVoice);
        }

        var html = ListeningPage.Render(version, source);
        return Results.File(Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", ExportName(version.Title));
    }

    /// <summary>A file name from the title: letters, digits and hyphens, with the kind at the end.</summary>
    public static string ExportName(string title)
    {
        var builder = new StringBuilder();
        foreach (var c in title.Normalize(NormalizationForm.FormC))
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(char.ToLowerInvariant(c));
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }

            if (builder.Length >= 80)
            {
                break;
            }
        }

        var name = builder.ToString().Trim('-');
        return (name.Length == 0 ? "document" : name) + "-audio.html";
    }

    private static Task<AudioVersion?> FindAsync(EqlioDbContext db, Guid projectId, Guid versionId, CancellationToken cancellationToken) =>
        db.AudioVersions.AsNoTracking().FirstOrDefaultAsync(v => v.ProjectId == projectId && v.Id == versionId, cancellationToken);

    private static string? Clean(string? text)
    {
        var value = string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return value.Length == 0 ? null : value;
    }

    /// <summary>A section's text with its line ends made uniform, its paragraphs separated by one blank line.</summary>
    private static string Normalize(string? text) =>
        string.Join("\n\n", Sentences.Paragraphs(text ?? string.Empty));

    private static string TooLarge(AudioVersionOptions settings) =>
        settings.MaxBytes >= 1024 * 1024
            ? $"The file is larger than {settings.MaxBytes / (1024 * 1024)} MB."
            : $"The file is larger than {Math.Max(1, settings.MaxBytes / 1024)} KB.";

    private static IResult Problem(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}

/// <summary>The listening page with its own policy: its script by hash, inline styles and its audio files.</summary>
public sealed class ListeningPageResult(string html) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var headers = httpContext.Response.Headers;
        headers.ContentSecurityPolicy = ListeningPage.ContentSecurityPolicy;
        headers.CacheControl = "no-store";
        headers["Referrer-Policy"] = "no-referrer";
        return Results.Content(html, "text/html; charset=utf-8").ExecuteAsync(httpContext);
    }
}

/// <param name="File">A PDF with a text layer, or an HTML, Markdown or text file in UTF-8.</param>
/// <param name="Title">The title; the document's own title or the file's name when left out.</param>
/// <param name="Language">The document's language as a BCP 47 tag; the one the document declares when left out.</param>
public record AudioVersionUploadForm(IFormFile File, string? Title, string? Language);

/// <param name="Format"><c>text</c> (the default), <c>markdown</c> or <c>html</c>.</param>
public record AudioVersionTextRequest(string? Text, string? Format, string? Title, string? Language);

/// <param name="Confirmed">The order and sections were checked; only a confirmed version can be shared by link.</param>
public record AudioVersionUpdateRequest(string? Title, string? Language, IReadOnlyList<AudioSectionInput>? Sections, bool Confirmed);

/// <param name="Heading">The section's heading; none for text before the first heading.</param>
/// <param name="Level">The heading's level, 1 to 6.</param>
/// <param name="Text">The section's paragraphs, separated by blank lines.</param>
public record AudioSectionInput(string? Heading, int? Level, string? Text);

/// <param name="Speech">The server's speech engine; <c>configured</c> is false when there is none and the page reads with the browser's voices.</param>
/// <param name="SharingEnabled">Whether versions can be shared by link in this installation.</param>
public record AudioVersionListDto(IReadOnlyList<AudioVersionSummaryDto> Items, long MaxBytes, SpeechDto Speech, bool SharingEnabled);

/// <param name="Engine"><c>piper</c> or <c>openai</c>; null when none is set up.</param>
/// <param name="Host">Where the text goes when audio is made.</param>
/// <param name="Languages">The languages with a voice of their own; empty when one voice serves every language.</param>
public record SpeechDto(bool Configured, string? Engine, string? Host, IReadOnlyList<string> Languages, bool AnyLanguage)
{
    public static SpeechDto From(SpeechOptions speech) => speech.IsConfigured
        ? new SpeechDto(true, speech.EngineName, speech.Host, [.. speech.Voices.Keys.Order(StringComparer.Ordinal)],
            !string.IsNullOrWhiteSpace(speech.Voice) || (speech.EngineName == SpeechOptions.Piper && speech.Voices.Count == 0))
        : new SpeechDto(false, null, null, [], false);
}

public record AudioVersionSummaryDto(
    Guid Id,
    string Title,
    string Language,
    AudioVersionSource Source,
    string? FileName,
    int Sections,
    int Characters,
    bool Confirmed,
    AudioStatus AudioStatus,
    string? CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static AudioVersionSummaryDto From(AudioVersion v) => new(
        v.Id, v.Title, v.Language, v.Source, v.FileName, v.Sections.Count, v.Sections.Sum(s => s.Text.Length), v.Confirmed, v.AudioStatus,
        v.CreatedByEmail, v.CreatedAt, v.UpdatedAt);
}

/// <param name="ImageOnlyPages">Only in the answer that made the version: PDF pages that are images without text, whose content is missing.</param>
/// <param name="Units">How many headings and sentences are read; the server makes one sound file for each.</param>
/// <param name="AudioError">Why making the audio failed.</param>
public record AudioVersionDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string Language,
    AudioVersionSource Source,
    string? FileName,
    IReadOnlyList<AudioSection> Sections,
    bool Confirmed,
    int Units,
    AudioStatus AudioStatus,
    string? AudioVoice,
    long AudioBytes,
    string? AudioError,
    string PagePath,
    string? CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<int> ImageOnlyPages)
{
    public static AudioVersionDto From(AudioVersion v, IReadOnlyList<int>? imageOnlyPages = null) => new(
        v.Id, v.ProjectId, v.Title, v.Language, v.Source, v.FileName, v.Sections, v.Confirmed, Sentences.Of(v.Sections).Count, v.AudioStatus,
        v.AudioVoice, v.AudioBytes, v.AudioError, $"/api/projects/{v.ProjectId}/audio-versions/{v.Id}/page", v.CreatedByEmail, v.CreatedAt,
        v.UpdatedAt, imageOnlyPages ?? []);
}
