using System.Net;
using System.Text;
using Eqlio.Core.Scans;
using Eqlio.Core.Network;
using Eqlio.Scanner.Network;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner.Crawling;

/// <summary>
/// Downloads robots.txt and sitemaps, and asks for the headers of linked documents. Requests go through a <see cref="FilteringProxy"/> like the browser's, so
/// the same target checks apply, also to redirects.
/// </summary>
public sealed partial class SiteFetcher : IAsyncDisposable
{
    private readonly FilteringProxy _proxy;
    private readonly HttpClient _http;

    /// <summary>For the broken-link check: follows no redirects, so that each hop is counted and checked.</summary>
    private readonly HttpClient _links;
    private readonly ILogger _logger;

    /// <param name="access">
    /// The scan's sign-in details, sent only to their origin; redirects are then followed one by one, so that each
    /// hop is checked again.
    /// </param>
    public SiteFetcher(ScanTargetPolicy policy, string userAgent, ILogger logger, SiteAccess? access = null)
    {
        _logger = logger;
        _proxy = FilteringProxy.Start(policy, logger);
        var handler = new SocketsHttpHandler
        {
            Proxy = new WebProxy(_proxy.Address),
            UseProxy = true,
            AllowAutoRedirect = access is null,
            MaxAutomaticRedirections = 5,
            AutomaticDecompression = DecompressionMethods.All,
            UseCookies = false,
        };
        _http = new HttpClient(access is null ? handler : access.CreateHandler(handler))
        {
            Timeout = TimeSpan.FromSeconds(30),
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);

        var linkHandler = new SocketsHttpHandler
        {
            Proxy = new WebProxy(_proxy.Address),
            UseProxy = true,
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            UseCookies = false,
        };
        _links = new HttpClient(access is null ? linkHandler : access.CreateCredentialHandler(linkHandler))
        {
            // Each link has its own time limit.
            Timeout = Timeout.InfiniteTimeSpan,
        };
        _links.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
    }

    /// <summary>Reads the robots.txt of an origin (<c>https://example.com</c>).</summary>
    /// <remarks>
    /// As RFC 9309 says: a missing file (4xx) allows everything; a server error or an unreachable site allows
    /// nothing, because the site may be overloaded.
    /// </remarks>
    public async Task<(RobotsTxt Robots, ScanProblem? Problem)> GetRobotsAsync(string origin, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.GetAsync($"{origin}/robots.txt", HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            var status = (int)response.StatusCode;
            if (status is >= 400 and < 500)
            {
                return (RobotsTxt.AllowAll, null);
            }

            if (!response.IsSuccessStatusCode)
            {
                return (RobotsTxt.DisallowAll, ScanProblem.Of(ScanProblemCode.RobotsStatus, ("status", status)));
            }

            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            var buffer = new byte[RobotsTxt.MaxLength];
            var length = 0;
            int read;
            while (length < buffer.Length && (read = await body.ReadAsync(buffer.AsMemory(length), cancellationToken)) > 0)
            {
                length += read;
            }

            return (RobotsTxt.Parse(Encoding.UTF8.GetString(buffer, 0, length), ScannerOptions.ProductToken), null);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException ||
                                          (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogInformation("robots.txt of {Origin} could not be read: {Message}", origin, exception.Message);
            return (RobotsTxt.DisallowAll, ScanProblem.Of(ScanProblemCode.RobotsUnreadable));
        }
    }

    /// <summary>Reads one sitemap file, or returns null when it cannot be read.</summary>
    public async Task<SitemapContent?> GetSitemapAsync(Uri url, int maxEntries, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Sitemap {Url} answered with {Status}", url, (int)response.StatusCode);
                return null;
            }

            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await SitemapReader.ReadAsync(body, maxEntries, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or System.Xml.XmlException or InvalidDataException ||
                                          (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogInformation("Sitemap {Url} could not be read: {Message}", url, exception.Message);
            return null;
        }
    }

    /// <summary>
    /// Asks for a document's headers without downloading it: a <c>HEAD</c> request, or with
    /// <paramref name="peekBytes"/> a ranged <c>GET</c> of at most that many bytes from the start. A server that
    /// ignores the range still sends no more than that: the response is closed once the bytes are read.
    /// </summary>
    public async Task<DocumentResponse> InspectDocumentAsync(Uri url, int peekBytes, CancellationToken cancellationToken)
    {
        try
        {
            if (peekBytes > 0)
            {
                return await PeekAsync(url, peekBytes, cancellationToken);
            }

            using (var head = new HttpRequestMessage(HttpMethod.Head, url))
            using (var response = await _http.SendAsync(head, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                if (response.StatusCode is not (HttpStatusCode.MethodNotAllowed or HttpStatusCode.NotImplemented))
                {
                    return Describe(url, response, Size(response), null, false);
                }
            }

            // Some servers refuse HEAD; a range of one byte gives the same headers.
            return await PeekAsync(url, 0, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException ||
                                          (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            _logger.LogInformation("Document {Url} could not be checked: {Message}", url, exception.Message);
            return new DocumentResponse(null, null, null, null, false, _proxy.FindBlocked(url.Host) is not null, Unreachable: true);
        }
    }

    private async Task<DocumentResponse> PeekAsync(Uri url, int peekBytes, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, Math.Max(0, peekBytes - 1));
        // A range of compressed bytes could not be read; ask for the file as it is.
        request.Headers.AcceptEncoding.ParseAdd("identity");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var size = Size(response);
        if (!response.IsSuccessStatusCode || peekBytes == 0)
        {
            return Describe(url, response, size, null, false);
        }

        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        // One byte more than asked for shows whether the file goes on.
        var buffer = new byte[peekBytes + 1];
        var length = 0;
        int read;
        while (length < buffer.Length && (read = await body.ReadAsync(buffer.AsMemory(length), cancellationToken)) > 0)
        {
            length += read;
        }

        var complete = length <= peekBytes && (response.StatusCode == HttpStatusCode.OK || (size is { } total && total <= length));
        return Describe(url, response, size, buffer[..Math.Min(length, peekBytes)], complete);
    }

    private DocumentResponse Describe(Uri url, HttpResponseMessage response, long? size, byte[]? head, bool complete)
    {
        var status = (int)response.StatusCode;
        var blocked = status == 403 && _proxy.FindBlocked(url.Host) is not null;
        var type = response.Content.Headers.ContentType?.MediaType;
        return new DocumentResponse(status, type, size, head, complete, blocked, Unreachable: false);
    }

    /// <summary>The whole file's size: the total of a <c>Content-Range</c>, or the <c>Content-Length</c> of a full answer.</summary>
    private static long? Size(HttpResponseMessage response)
    {
        var headers = response.Content.Headers;
        if (headers.ContentRange is { Length: { } total })
        {
            return total;
        }

        return response.StatusCode == HttpStatusCode.PartialContent ? null : headers.ContentLength;
    }

    public async ValueTask DisposeAsync()
    {
        _http.Dispose();
        _links.Dispose();
        await _proxy.DisposeAsync();
    }
}

/// <summary>What a server said about a document.</summary>
/// <param name="Status">The HTTP status; null when the server could not be reached.</param>
/// <param name="Head">The first bytes, when they were asked for and the server sent them.</param>
/// <param name="Complete">Whether <paramref name="Head"/> is the whole file.</param>
/// <param name="Blocked">Whether the scan target checks refused the address.</param>
public sealed record DocumentResponse(
    int? Status, string? ContentType, long? Size, byte[]? Head, bool Complete, bool Blocked, bool Unreachable);
