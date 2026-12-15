using Eqlio.Api.Accounts;
using Eqlio.Api.AudioVersions;
using Eqlio.Core.Data;
using Eqlio.Core.Documents.AudioVersions;
using Eqlio.Core.Evidence;
using Eqlio.Core.Reports;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Eqlio.Api.Sharing;

/// <summary>
/// The page a shared link opens, without a session: <c>/shared/&lt;secret&gt;</c> shows the report's HTML file, after
/// its password when it has one. The secret opens that one file and nothing else; it is no API token, and no other
/// address accepts it. A shared audio version's page plays its server-made audio from
/// <c>/shared/&lt;secret&gt;/audio/&lt;n&gt;</c>; behind a password, those addresses also need the token the page got
/// when the password was given.
/// </summary>
public static class SharedReportEndpoints
{
    public const string PathPrefix = "/shared";

    private static readonly object SecretKey = new();

    /// <summary>How long the audio of a password-protected audio version plays after the password was given.</summary>
    private static readonly TimeSpan AudioTokenLifetime = TimeSpan.FromHours(12);

    private const string AudioTokenPurpose = "Eqlio.SharedAudioVersion";

    /// <summary>
    /// Takes the secret out of the request's path before anything else sees it, so that no later middleware, router or
    /// log line holds it: <c>/shared/&lt;secret&gt;</c> becomes <c>/shared</c> with the secret kept with the request, and
    /// <c>/shared/&lt;secret&gt;/audio/3</c> becomes <c>/shared/audio/3</c>.
    /// The host's own request lines, which are written before any middleware, are kept out of the log in
    /// <c>Program</c>.
    /// </summary>
    public static IApplicationBuilder UseSharedReportPath(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            if (context.Request.Path.StartsWithSegments(PathPrefix, out var rest) && rest.HasValue && rest.Value!.Length > 1)
            {
                var value = rest.Value[1..];
                var slash = value.IndexOf('/', StringComparison.Ordinal);
                context.Items[SecretKey] = slash < 0 ? value : value[..slash];
                context.Request.Path = slash < 0 ? PathPrefix : PathPrefix + value[slash..];
            }

            return next(context);
        });

    public static void MapSharedReportEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(PathPrefix, Show).ExcludeFromDescription();
        app.MapPost(PathPrefix, Unlock)
            .ExcludeFromDescription()
            .DisableAntiforgery()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(4096));
        app.MapGet(PathPrefix + "/audio/{unit:int}", Audio).ExcludeFromDescription();
    }

    private static Task<IResult> Show(HttpContext http, EqlioDbContext db, EvidenceStore evidence, AttemptTracker attempts,
        IOptions<ReportSharingOptions> options, TimeProvider time, IDataProtectionProvider protection, CancellationToken cancellationToken) =>
        OpenAsync(http, db, evidence, attempts, options.Value, time, protection, password: null, cancellationToken);

    private static async Task<IResult> Unlock(HttpContext http, EqlioDbContext db, EvidenceStore evidence, AttemptTracker attempts,
        IOptions<ReportSharingOptions> options, TimeProvider time, IDataProtectionProvider protection, CancellationToken cancellationToken)
    {
        string password = string.Empty;
        if (http.Request.HasFormContentType)
        {
            var form = await http.Request.ReadFormAsync(cancellationToken);
            password = form["password"].ToString();
        }

        return await OpenAsync(http, db, evidence, attempts, options.Value, time, protection, password, cancellationToken);
    }

    private static async Task<IResult> OpenAsync(
        HttpContext http,
        EqlioDbContext db,
        EvidenceStore evidence,
        AttemptTracker attempts,
        ReportSharingOptions options,
        TimeProvider time,
        IDataProtectionProvider protection,
        string? password,
        CancellationToken cancellationToken)
    {
        var browserLanguage = SharedReportPages.FromAcceptLanguage(http.Request);
        if (!options.Enabled)
        {
            return Page(SharedReportPages.NotFound(browserLanguage), StatusCodes.Status404NotFound);
        }

        // Unknown links are limited per client address before the lookup, so guessing costs no database queries.
        var address = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var linkKey = $"shared-link:{address}";
        if (attempts.RetryAfter(linkKey, options.InvalidLinkLimit) is { } linkRetry)
        {
            return TooMany(browserLanguage, linkRetry);
        }

        var secret = http.Items[SecretKey] as string;
        var now = time.GetUtcNow();
        var share = ReportShare.IsWellFormed(secret)
            ? await FindAsync(db, ReportShare.HashSecret(secret!), now, cancellationToken)
            : null;
        var file = share?.AudioVersion is null ? evidence.Resolve(share?.HtmlPath) : null;
        if (share is null || (share.AudioVersion is null && (file is null || !File.Exists(file))))
        {
            attempts.RecordFailure(linkKey, options.InvalidLinkLimit, options.InvalidLinkWindow, options.InvalidLinkWindow);
            return Page(SharedReportPages.NotFound(browserLanguage), StatusCodes.Status404NotFound);
        }

        if (share.PasswordHash is not null)
        {
            var passwordKey = $"shared-password:{share.Id}:{address}";
            var shareKey = $"shared-password:{share.Id}";
            if ((attempts.RetryAfter(passwordKey, options.PasswordAttemptLimit) ?? attempts.RetryAfter(shareKey, options.LinkPasswordAttemptLimit))
                is { } passwordRetry)
            {
                return TooMany(share.Language, passwordRetry);
            }

            if (password is null)
            {
                return Page(SharedReportPages.Password(share.Language, wrongPassword: false), StatusCodes.Status200OK);
            }

            var hasher = new PasswordHasher<ReportShare>();
            if (password.Length > ReportShare.PasswordMaxLength ||
                hasher.VerifyHashedPassword(null!, share.PasswordHash, password) == PasswordVerificationResult.Failed)
            {
                attempts.RecordFailure(passwordKey, options.PasswordAttemptLimit, options.PasswordLockout, options.PasswordLockout);
                attempts.RecordFailure(shareKey, options.LinkPasswordAttemptLimit, options.PasswordLockout, options.PasswordLockout);
                return Page(SharedReportPages.Password(share.Language, wrongPassword: true), StatusCodes.Status403Forbidden);
            }

            attempts.Reset(passwordKey);
        }

        var minute = new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero);
        await db.ReportShares.Where(s => s.Id == share.Id).ExecuteUpdateAsync(set => set
            .SetProperty(s => s.AccessCount, s => s.AccessCount + 1)
            .SetProperty(s => s.LastAccessedAt, minute), cancellationToken);

        if (share.AudioVersion is { } version)
        {
            ListeningAudio audio = new ListeningAudio.Browser();
            if (version.AudioStatus == AudioStatus.Done)
            {
                // Relative to /shared/<secret>: the audio is at /shared/<secret>/audio/<n>.
                var token = share.PasswordHash is null
                    ? null
                    : protection.CreateProtector(AudioTokenPurpose).ToTimeLimitedDataProtector().Protect(share.Id.ToString("N"), AudioTokenLifetime);
                audio = new ListeningAudio.Files(
                    $"{Uri.EscapeDataString((string)http.Items[SecretKey]!)}/audio/",
                    token is null ? null : "?k=" + Uri.EscapeDataString(token),
                    version.AudioVoice);
            }

            return new SharedFile(Results.Content(ListeningPage.Render(version, audio), "text/html; charset=utf-8"), ListeningPage.ContentSecurityPolicy);
        }

        return new SharedFile(Results.File(file!, "text/html; charset=utf-8"), ReportPolicy);
    }

    /// <summary>One sound file of a shared audio version; behind a password, with the token its page was given.</summary>
    private static async Task<IResult> Audio(
        int unit, string? k, HttpContext http, EqlioDbContext db, EvidenceStore evidence, AttemptTracker attempts,
        IOptions<ReportSharingOptions> options, TimeProvider time, IDataProtectionProvider protection, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var address = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var linkKey = $"shared-link:{address}";
        if (!settings.Enabled)
        {
            return new SharedFile(Results.NotFound(), SharedReportPages.ContentSecurityPolicy);
        }

        if (attempts.RetryAfter(linkKey, settings.InvalidLinkLimit) is { } retry)
        {
            return new SharedFile(Results.StatusCode(StatusCodes.Status429TooManyRequests), SharedReportPages.ContentSecurityPolicy, retry);
        }

        var secret = http.Items[SecretKey] as string;
        var share = ReportShare.IsWellFormed(secret)
            ? await FindAsync(db, ReportShare.HashSecret(secret!), time.GetUtcNow(), cancellationToken)
            : null;
        if (share?.AudioVersion is not { } version)
        {
            attempts.RecordFailure(linkKey, settings.InvalidLinkLimit, settings.InvalidLinkWindow, settings.InvalidLinkWindow);
            return new SharedFile(Results.NotFound(), SharedReportPages.ContentSecurityPolicy);
        }

        if (share.PasswordHash is not null)
        {
            string? payload = null;
            try
            {
                payload = string.IsNullOrEmpty(k) ? null : protection.CreateProtector(AudioTokenPurpose).ToTimeLimitedDataProtector().Unprotect(k);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                // An expired or altered token.
            }

            if (payload != share.Id.ToString("N"))
            {
                return new SharedFile(Results.StatusCode(StatusCodes.Status403Forbidden), SharedReportPages.ContentSecurityPolicy);
            }
        }

        return new SharedFile(AudioVersionEndpoints.AudioResult(evidence, version, unit), SharedReportPages.ContentSecurityPolicy, cache: true);
    }

    /// <summary>
    /// The policy of the shared report: what the report's own policy allows (inline styles and its logo as a
    /// <c>data:</c> image) and nothing else, in a sandbox, so nothing from the scanned site can run.
    /// </summary>
    public const string ReportPolicy =
        "default-src 'none'; style-src 'unsafe-inline'; img-src data:; base-uri 'none'; form-action 'none'; frame-ancestors 'none'; sandbox";

    /// <summary>The active link with this hash, if its report is ready; the shared report's language and file.</summary>
    private static async Task<ActiveShare?> FindAsync(EqlioDbContext db, string hash, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var share = await db.ReportShares.AsNoTracking()
            .Where(s => s.Hash == hash && s.RevokedAt == null && s.ExpiresAt > now)
            .Select(s => new { s.Id, s.ScanReportId, s.AuditReportId, s.AudioVersionId, s.PasswordHash })
            .FirstOrDefaultAsync(cancellationToken);
        if (share is null)
        {
            return null;
        }

        if (share.AudioVersionId is { } versionId)
        {
            // Only a confirmed version is shown; one changed back to unconfirmed waits until it is confirmed again.
            var version = await db.AudioVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Id == versionId && v.Confirmed, cancellationToken);
            return version is null
                ? null
                : new ActiveShare(share.Id, ListeningPage.InterfaceLanguage(version.Language), null, share.PasswordHash, version);
        }

        var report = share.ScanReportId is { } scanReportId
            ? await db.ScanReports.AsNoTracking()
                .Where(r => r.Id == scanReportId && r.Status == ScanReportStatus.Ready)
                .Select(r => new { r.Language, r.HtmlPath })
                .FirstOrDefaultAsync(cancellationToken)
            : await db.AuditReports.AsNoTracking()
                .Where(r => r.Id == share.AuditReportId && r.Status == ScanReportStatus.Ready)
                .Select(r => new { r.Language, r.HtmlPath })
                .FirstOrDefaultAsync(cancellationToken);
        return report is null ? null : new ActiveShare(share.Id, report.Language, report.HtmlPath, share.PasswordHash, null);
    }

    private static IResult TooMany(string language, TimeSpan retryAfter) =>
        new SharedFile(
            Results.Content(SharedReportPages.TooMany(language), "text/html; charset=utf-8", statusCode: StatusCodes.Status429TooManyRequests),
            SharedReportPages.ContentSecurityPolicy,
            retryAfter);

    private static IResult Page(string html, int statusCode) =>
        new SharedFile(Results.Content(html, "text/html; charset=utf-8", statusCode: statusCode), SharedReportPages.ContentSecurityPolicy);

    private sealed record ActiveShare(Guid Id, string Language, string? HtmlPath, string? PasswordHash, AudioVersion? AudioVersion);

    /// <summary>
    /// Every answer under <c>/shared</c>: kept out of search engines and caches, and sending no address of the link
    /// to the sites the report links to.
    /// </summary>
    /// <param name="cache">A sound file, which the browser may keep for the page it plays on.</param>
    private sealed class SharedFile(IResult inner, string policy, TimeSpan? retryAfter = null, bool cache = false) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            var headers = httpContext.Response.Headers;
            headers.CacheControl = cache ? "private, max-age=3600" : "no-store";
            if (!cache)
            {
                headers.Pragma = "no-cache";
            }

            headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
            headers["Referrer-Policy"] = "no-referrer";
            headers.XContentTypeOptions = "nosniff";
            headers.ContentSecurityPolicy = policy;
            if (retryAfter is { } wait)
            {
                headers.RetryAfter = ((int)Math.Ceiling(wait.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            return inner.ExecuteAsync(httpContext);
        }
    }
}
