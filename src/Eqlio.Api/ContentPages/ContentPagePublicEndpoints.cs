using Eqlio.Api.Accounts;
using Eqlio.Api.AudioVersions;
using Eqlio.Api.Sharing;
using Eqlio.Api.SignLanguage;
using Eqlio.Core.Data;
using Eqlio.Core.Documents.AudioVersions;
using Eqlio.Core.Documents.ContentPages;
using Eqlio.Core.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.ContentPages;

/// <summary>
/// The pages a content page's QR code opens, without a session: <c>/c/&lt;slug&gt;</c> with the title and the
/// alternatives, and one page per alternative under it. No cookie is set, nothing is loaded from elsewhere and nothing
/// about the visitor is kept; opening the first page adds one to its total (see <c>docs/content-pages.md</c>).
/// </summary>
public static class ContentPagePublicEndpoints
{
    /// <summary>Unknown addresses one client may ask for in a minute before it waits; guessing costs no database queries.</summary>
    private const int UnknownLimit = 30;

    private static readonly TimeSpan UnknownWindow = TimeSpan.FromMinutes(1);

    public static void MapContentPagePublicEndpoints(this IEndpointRouteBuilder app)
    {
        var prefix = ContentPageHtml.PathPrefix;
        app.MapMethods(prefix + "/{slug}", ["GET", "HEAD"], Choices).AllowAnonymous().ExcludeFromDescription();
        app.MapMethods(prefix + "/{slug}/{alternative}", ["GET", "HEAD"], Alternative).AllowAnonymous().ExcludeFromDescription();
        app.MapMethods(prefix + "/{slug}/audio/{unit:int}", ["GET", "HEAD"], Audio).AllowAnonymous().ExcludeFromDescription();
    }

    /// <summary>What the page offers now, in the order the first page lists it.</summary>
    public static IEnumerable<ContentAlternative> Alternatives(ContentPage page, bool confirmedAudio)
    {
        if (page.AudioVersionId is not null && confirmedAudio)
        {
            yield return ContentAlternative.Audio;
        }

        if (page.SignLanguageVideoId is not null)
        {
            yield return ContentAlternative.Sign;
        }

        if (!string.IsNullOrWhiteSpace(page.EasyReadText))
        {
            yield return ContentAlternative.EasyRead;
        }

        if (!string.IsNullOrWhiteSpace(page.FullText))
        {
            yield return ContentAlternative.FullText;
        }

        if (page.LargePrint && (!string.IsNullOrWhiteSpace(page.FullText) || !string.IsNullOrWhiteSpace(page.EasyReadText)))
        {
            yield return ContentAlternative.LargePrint;
        }
    }

    private static async Task<IResult> Choices(string slug, HttpContext http, EqlioDbContext db, AttemptTracker attempts, CancellationToken cancellationToken)
    {
        if (await FindAsync(slug, http, db, attempts, cancellationToken) is not { } page)
        {
            return NotFound(http);
        }

        var audio = await ConfirmedAudioAsync(db, page, cancellationToken);
        var signLanguage = page.SignLanguageVideoId is { } videoId
            ? await db.SignLanguageVideos.AsNoTracking().Where(v => v.Id == videoId).Select(v => v.Language).FirstOrDefaultAsync(cancellationToken)
            : null;
        if (HttpMethods.IsGet(http.Request.Method))
        {
            // A total and nothing else: no time, address or device of the visitor.
            await db.ContentPages.Where(p => p.Id == page.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.OpenCount, p => p.OpenCount + 1), cancellationToken);
        }

        return new PublicPage(
            Results.Content(ContentPageHtml.Choices(page, [.. Alternatives(page, audio is not null)], signLanguage), "text/html; charset=utf-8"),
            ContentPageHtml.ContentSecurityPolicy,
            page.Indexable);
    }

    private static async Task<IResult> Alternative(
        string slug, string alternative, HttpContext http, EqlioDbContext db, AttemptTracker attempts, CancellationToken cancellationToken)
    {
        if (await FindAsync(slug, http, db, attempts, cancellationToken) is not { } page)
        {
            return NotFound(http);
        }

        var audio = await ConfirmedAudioAsync(db, page, cancellationToken);
        var offered = Alternatives(page, audio is not null).ToList();
        var chosen = offered.Where(a => ContentPageHtml.PathSegment(a) == alternative).Cast<ContentAlternative?>().FirstOrDefault();
        switch (chosen)
        {
            case ContentAlternative.Audio:
                // The sound files are at /c/<slug>/audio/<n>, relative to this page's /c/<slug>/audio.
                ListeningAudio sound = audio!.AudioStatus == AudioStatus.Done
                    ? new ListeningAudio.Files("audio/", null, audio.AudioVoice)
                    : new ListeningAudio.Browser();
                return new PublicPage(
                    Results.Content(ListeningPage.Render(audio, sound), "text/html; charset=utf-8"),
                    ListeningPage.ContentSecurityPolicy,
                    page.Indexable);
            case ContentAlternative.Sign:
                var video = await db.SignLanguageVideos.AsNoTracking().FirstOrDefaultAsync(v => v.Id == page.SignLanguageVideoId, cancellationToken);
                if (video is null)
                {
                    break;
                }

                // The largest smaller copy first: it plays on phones that cannot play a large upload.
                var sources = video.Renditions.OrderByDescending(r => r.Height)
                    .Select(r => (SignLanguagePublicEndpoints.FilePath(video.ProjectId, video.Id, SignLanguagePublicEndpoints.RenditionName(r.Height)), "video/mp4"))
                    .Append((SignLanguagePublicEndpoints.FilePath(video.ProjectId, video.Id, SignLanguagePublicEndpoints.OriginalName(video)), video.ContentType))
                    .ToList();
                return new PublicPage(
                    Results.Content(
                        ContentPageHtml.Sign(page, new ContentPageVideo(video.Title, video.Language, video.Interpreter, video.Transcript, sources)),
                        "text/html; charset=utf-8"),
                    ContentPageHtml.ContentSecurityPolicy,
                    page.Indexable);
            case ContentAlternative.EasyRead:
                return TextPage(page, ContentAlternative.EasyRead, page.EasyReadText!);
            case ContentAlternative.FullText:
                return TextPage(page, ContentAlternative.FullText, page.FullText!);
            case ContentAlternative.LargePrint:
                return TextPage(page, ContentAlternative.LargePrint, string.IsNullOrWhiteSpace(page.FullText) ? page.EasyReadText! : page.FullText);
        }

        return NotFound(http);
    }

    private static async Task<IResult> Audio(
        string slug, int unit, HttpContext http, EqlioDbContext db, AttemptTracker attempts, EvidenceStore evidence, CancellationToken cancellationToken)
    {
        if (await FindAsync(slug, http, db, attempts, cancellationToken) is not { } page ||
            await ConfirmedAudioAsync(db, page, cancellationToken) is not { } version)
        {
            return new PublicPage(Results.NotFound(), ContentPageHtml.ContentSecurityPolicy, indexable: false);
        }

        return new PublicPage(AudioVersionEndpoints.AudioResult(evidence, version, unit), ContentPageHtml.ContentSecurityPolicy, page.Indexable, cache: true);
    }

    private static IResult TextPage(ContentPage page, ContentAlternative alternative, string text) =>
        new PublicPage(
            Results.Content(ContentPageHtml.Text(page, alternative, text), "text/html; charset=utf-8"),
            ContentPageHtml.ContentSecurityPolicy,
            page.Indexable);

    private static async Task<ContentPage?> FindAsync(
        string slug, HttpContext http, EqlioDbContext db, AttemptTracker attempts, CancellationToken cancellationToken)
    {
        var key = $"content-page:{http.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
        if (attempts.IsBlocked(key, UnknownLimit))
        {
            return null;
        }

        var page = ContentPage.IsWellFormed(slug)
            ? await db.ContentPages.AsNoTracking().FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken)
            : null;
        if (page is null)
        {
            attempts.RecordFailure(key, UnknownLimit, UnknownWindow, UnknownWindow);
        }

        return page;
    }

    /// <summary>The page's audio version when it is confirmed; an unconfirmed one is not offered.</summary>
    private static async Task<AudioVersion?> ConfirmedAudioAsync(EqlioDbContext db, ContentPage page, CancellationToken cancellationToken) =>
        page.AudioVersionId is { } id
            ? await db.AudioVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id && v.Confirmed, cancellationToken)
            : null;

    private static IResult NotFound(HttpContext http) =>
        new PublicPage(
            Results.Content(ContentPageHtml.NotFound(SharedReportPages.FromAcceptLanguage(http.Request)), "text/html; charset=utf-8", statusCode: StatusCodes.Status404NotFound),
            ContentPageHtml.ContentSecurityPolicy,
            indexable: false);

    /// <summary>
    /// Every answer under <c>/c</c>: its own policy, no address of the page sent on, and kept out of search engines
    /// unless the page may be indexed. Pages are checked again on each visit, so a change shows at once.
    /// </summary>
    private sealed class PublicPage(IResult inner, string policy, bool indexable, bool cache = false) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            var headers = httpContext.Response.Headers;
            headers.CacheControl = cache ? "public, max-age=3600" : "no-cache";
            if (!indexable)
            {
                headers["X-Robots-Tag"] = "noindex, nofollow";
            }

            headers["Referrer-Policy"] = "no-referrer";
            headers.XContentTypeOptions = "nosniff";
            headers.ContentSecurityPolicy = policy;
            return inner.ExecuteAsync(httpContext);
        }
    }
}
