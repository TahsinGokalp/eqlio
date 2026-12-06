using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Eqlio.Core.Links;
using Eqlio.Core.Scans;
using Microsoft.Extensions.Logging;

namespace Eqlio.Scanner.Crawling;

public sealed partial class SiteFetcher
{
    /// <summary>Most bytes of a page read to find the places its fragments point at.</summary>
    private const int AnchorReadLimit = 2 * 1024 * 1024;

    /// <summary>
    /// Checks one link address for the broken-link check: a <c>HEAD</c> request, and a <c>GET</c> (headers only)
    /// when the server refuses <c>HEAD</c> or answers it with an error. Redirects are followed one by one, each hop
    /// through the target checks, up to <see cref="ScanLink.MaxRedirects"/>. With <paramref name="readAnchors"/> the
    /// page is fetched with <c>GET</c> and its ids and anchor names are read from the HTML.
    /// </summary>
    public async Task<LinkResponse> CheckLinkAsync(Uri url, bool readAnchors, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        var current = url;
        var redirects = 0;
        var visited = new HashSet<string>(StringComparer.Ordinal) { url.AbsoluteUri };
        try
        {
            while (true)
            {
                using var response = await SendLinkAsync(current, readAnchors, limit.Token);
                var status = (int)response.StatusCode;
                if (status == 403 && _proxy.FindBlocked(current.Host) is { } refused)
                {
                    var failure = refused.Problem?.Code == ScanProblemCode.HostNotFound ? LinkFailure.DnsError : LinkFailure.Blocked;
                    return new LinkResponse(null, current, redirects, failure);
                }

                if (status is 301 or 302 or 303 or 307 or 308 && response.Headers.Location is { } location)
                {
                    var next = location.IsAbsoluteUri ? location : new Uri(current, location);
                    redirects++;
                    if (next.Scheme != Uri.UriSchemeHttp && next.Scheme != Uri.UriSchemeHttps)
                    {
                        // A redirect to mail, a phone number or an app is where the link leads; nothing more to ask.
                        return new LinkResponse(status, next, redirects, LinkFailure.None);
                    }

                    if (redirects > ScanLink.MaxRedirects || !visited.Add(next.AbsoluteUri))
                    {
                        return new LinkResponse(status, next, redirects, LinkFailure.TooManyRedirects);
                    }

                    current = next;
                    continue;
                }

                IReadOnlySet<string>? anchors = null;
                if (readAnchors && response.IsSuccessStatusCode &&
                    response.Content.Headers.ContentType?.MediaType is "text/html" or "application/xhtml+xml")
                {
                    anchors = await ReadAnchorsAsync(response, limit.Token);
                }

                return new LinkResponse(status, current, redirects, LinkFailure.None, anchors);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new LinkResponse(null, current, redirects, LinkFailure.Timeout);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            _logger.LogInformation("Link {Url} could not be checked: {Message}", current, exception.Message);
            if (_proxy.FindBlocked(current.Host) is { } refused)
            {
                return new LinkResponse(null, current, redirects,
                    refused.Problem?.Code == ScanProblemCode.HostNotFound ? LinkFailure.DnsError : LinkFailure.Blocked);
            }

            return new LinkResponse(null, current, redirects, LinkFailure.Unreachable);
        }
    }

    private async Task<HttpResponseMessage> SendLinkAsync(Uri url, bool get, CancellationToken cancellationToken)
    {
        if (!get)
        {
            var head = await _links.SendAsync(new HttpRequestMessage(HttpMethod.Head, url), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            var status = (int)head.StatusCode;
            // Many servers answer HEAD wrongly; an error is asked again with GET before it counts. 429 is not asked again.
            if (status < 400 || status == 429)
            {
                return head;
            }

            head.Dispose();
        }

        return await _links.SendAsync(new HttpRequestMessage(HttpMethod.Get, url), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }

    private static async Task<IReadOnlySet<string>> ReadAnchorsAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        var buffer = new byte[AnchorReadLimit];
        var length = 0;
        int read;
        while (length < buffer.Length && (read = await body.ReadAsync(buffer.AsMemory(length), cancellationToken)) > 0)
        {
            length += read;
        }

        return AnchorsIn(Encoding.UTF8.GetString(buffer, 0, length));
    }

    /// <summary>The ids, and the names of <c>a</c> elements, in an HTML text, with character references decoded.</summary>
    public static IReadOnlySet<string> AnchorsIn(string html)
    {
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in IdAttribute().Matches(html))
        {
            anchors.Add(WebUtility.HtmlDecode(match.Groups["value"].Value));
        }

        foreach (Match match in AnchorName().Matches(html))
        {
            anchors.Add(WebUtility.HtmlDecode(match.Groups["value"].Value));
        }

        return anchors;
    }

    [GeneratedRegex("""<[a-zA-Z][^>]*?\sid\s*=\s*(?:"(?<value>[^"]*)"|'(?<value>[^']*)'|(?<value>[^\s>"']+))""", RegexOptions.CultureInvariant)]
    private static partial Regex IdAttribute();

    [GeneratedRegex("""<a\s[^>]*?\bname\s*=\s*(?:"(?<value>[^"]*)"|'(?<value>[^']*)'|(?<value>[^\s>"']+))""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AnchorName();
}

/// <summary>Why a link could not be followed to an answer.</summary>
public enum LinkFailure
{
    None,
    Timeout,
    DnsError,
    Unreachable,
    Blocked,
    TooManyRedirects,
}

/// <summary>What a link's address answered.</summary>
/// <param name="Status">The status of the last answer; null without one.</param>
/// <param name="FinalUrl">The address of the last answer, after redirects.</param>
/// <param name="Anchors">The ids and anchor names on the page, when they were asked for and it is HTML.</param>
public sealed record LinkResponse(
    int? Status, Uri FinalUrl, int Redirects, LinkFailure Failure, IReadOnlySet<string>? Anchors = null);
