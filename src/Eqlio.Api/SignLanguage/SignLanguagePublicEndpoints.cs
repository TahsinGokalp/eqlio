using System.Net;
using Eqlio.Api.Toolbar;
using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.SignLanguage;
using Eqlio.Core.Localization;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.SignLanguage;

/// <summary>
/// What visitors' browsers load: the list of a project's videos for the toolbar, the video files and the embeddable
/// player. No session, no cookies, readable from any origin; the project's id in the address is the only key, and
/// the videos are meant for the public site (see <c>docs/sign-language.md</c>).
/// </summary>
public static class SignLanguagePublicEndpoints
{
    public const string Prefix = "/sign-language";

    /// <summary>The address of the list, relative to which the list's own file addresses are given.</summary>
    public static string ManifestPath(Guid projectId) => $"{Prefix}/{projectId}/manifest.json";

    public static string PlayerPath(Guid projectId, Guid videoId) => $"{Prefix}/{projectId}/videos/{videoId}/player";

    public static string FilePath(Guid projectId, Guid videoId, string name) => $"{Prefix}/{projectId}/videos/{videoId}/{name}";

    /// <summary>The file name of the uploaded video in its address and storage, <c>original.mp4</c> for example.</summary>
    public static string OriginalName(SignLanguageVideo video) => "original." + (video.ContentType == "video/webm" ? "webm" : "mp4");

    public static string RenditionName(int height) => $"{height}.mp4";

    public static void MapSignLanguagePublicEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapMethods($"{Prefix}/{{projectId:guid}}/manifest.json", ["GET", "HEAD"], Manifest).AllowAnonymous().ExcludeFromDescription();
        app.MapMethods($"{Prefix}/{{projectId:guid}}/videos/{{videoId:guid}}/player", ["GET", "HEAD"], Player).AllowAnonymous().ExcludeFromDescription();
        app.MapMethods($"{Prefix}/{{projectId:guid}}/videos/{{videoId:guid}}/{{name}}", ["GET", "HEAD"], VideoFile).AllowAnonymous().ExcludeFromDescription();
    }

    /// <summary>Every video of the project with its sources and bindings, in the shape the toolbar reads.</summary>
    public static SignLanguageManifest BuildManifest(IEnumerable<SignLanguageVideo> videos) => new(
        1,
        [.. videos.Select(v => new SignLanguageManifestVideo(
            v.Id,
            v.Title,
            v.Language,
            v.Interpreter,
            v.Transcript,
            v.DurationSeconds,
            [
                new SignLanguageManifestSource($"videos/{v.Id}/{OriginalName(v)}", v.ContentType, null),
                .. v.Renditions.Select(r => new SignLanguageManifestSource($"videos/{v.Id}/{RenditionName(r.Height)}", "video/mp4", r.Height)),
            ],
            [.. v.Bindings.OrderBy(b => b.Id).Select(b => new SignLanguageManifestBinding(
                b.Kind.ToString().ToLowerInvariant(), b.Url, b.Selector, b.Heading))]))]);

    private static async Task<IResult> Manifest(Guid projectId, HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        Public(context);
        var videos = await db.SignLanguageVideos.AsNoTracking()
            .Where(v => v.ProjectId == projectId)
            .Include(v => v.Bindings)
            .OrderBy(v => v.CreatedAt)
            .ToListAsync(cancellationToken);
        if (videos.Count == 0 && !await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return Results.NotFound();
        }

        // Bindings change now and then; a visitor sees a change within five minutes.
        context.Response.Headers.CacheControl = "public, max-age=300";
        return Results.Json(BuildManifest(videos), contentType: "application/json; charset=utf-8");
    }

    private static async Task<IResult> VideoFile(
        Guid projectId, Guid videoId, string name, HttpContext context, EqlioDbContext db, EvidenceStore store, CancellationToken cancellationToken)
    {
        Public(context);
        var video = await db.SignLanguageVideos.AsNoTracking().FirstOrDefaultAsync(v => v.Id == videoId && v.ProjectId == projectId, cancellationToken);
        if (video is null)
        {
            return Results.NotFound();
        }

        var (path, type) = name == OriginalName(video)
            ? (video.FilePath, video.ContentType)
            : video.Renditions.FirstOrDefault(r => RenditionName(r.Height) == name) is { } rendition
                ? (rendition.FilePath, "video/mp4")
                : (null, null);
        if (store.Resolve(path) is not { } full || !File.Exists(full))
        {
            return Results.NotFound();
        }

        // A file never changes once stored: a new upload is a new video.
        context.Response.Headers.CacheControl = "public, max-age=86400";
        return Results.File(full, type, enableRangeProcessing: true);
    }

    private static async Task<IResult> Player(
        Guid projectId, Guid videoId, string? lang, HttpContext context, EqlioDbContext db, ToolbarScript script, CancellationToken cancellationToken)
    {
        Public(context);
        var video = await db.SignLanguageVideos.AsNoTracking()
            .Where(v => v.Id == videoId && v.ProjectId == projectId)
            .Select(v => new { v.Title })
            .FirstOrDefaultAsync(cancellationToken);
        if (video is null || script.VersionedPath is null)
        {
            return Results.NotFound();
        }

        var language = InterfaceLanguages.All.Contains(lang ?? string.Empty) ? lang! : "en";
        var headers = context.Response.Headers;

        // Framed by the organisation's own site; the page loads nothing but the player script and the video.
        headers.ContentSecurityPolicy =
            "default-src 'none'; script-src 'self'; connect-src 'self'; media-src 'self'; img-src 'self' data:; " +
            "base-uri 'none'; form-action 'none'; frame-ancestors *";
        headers.CacheControl = "public, max-age=300";
        var html = $"""
            <!doctype html>
            <html lang="{language}">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="referrer" content="no-referrer">
            <title>{WebUtility.HtmlEncode(video.Title)}</title>
            </head>
            <body>
            <main data-eqlio-sign-video="{videoId}" data-manifest="../../manifest.json"></main>
            <script src="{script.VersionedPath}" integrity="{script.Integrity}" data-toolbar="off" data-lang="{language}"></script>
            </body>
            </html>
            """;
        return Results.Content(html, "text/html; charset=utf-8");
    }

    private static void Public(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.AccessControlAllowOrigin = "*";
        headers["Cross-Origin-Resource-Policy"] = "cross-origin";
    }
}

public record SignLanguageManifest(int Version, List<SignLanguageManifestVideo> Videos);

/// <param name="Lang">The sign language's code, used as the video's language tag.</param>
/// <param name="Sources">The uploaded file first, then its smaller copies; addresses are relative to the list's own address.</param>
public record SignLanguageManifestVideo(
    Guid Id,
    string Title,
    string Lang,
    string? Interpreter,
    string Transcript,
    double? Duration,
    List<SignLanguageManifestSource> Sources,
    List<SignLanguageManifestBinding> Bindings);

public record SignLanguageManifestSource(string Src, string Type, int? Height);

public record SignLanguageManifestBinding(string Kind, string Url, string? Selector, string? Heading);
