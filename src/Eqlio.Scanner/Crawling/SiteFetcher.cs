using System.Net;
using System.Text;
using Eqlio.Core.Scans;
using Eqlio.Core.Network;
using Eqlio.Scanner.Network;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner.Crawling;

/// <summary>
/// Downloads robots.txt and sitemaps. Requests go through a <see cref="FilteringProxy"/> like the browser's, so
/// the same target checks apply, also to redirects.
/// </summary>
public sealed class SiteFetcher : IAsyncDisposable
{
    private readonly FilteringProxy _proxy;
    private readonly HttpClient _http;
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

    public async ValueTask DisposeAsync()
    {
        _http.Dispose();
        await _proxy.DisposeAsync();
    }
}
