using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Eqlio.Core.Projects;
using Eqlio.Scanner.Crawling;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>
/// The sign-in details of one scan and the one origin they belong to. Every way they reach the site checks the
/// origin of each request, so they never go to another site: not to images, scripts or frames from elsewhere, and
/// not along a redirect that leaves the origin.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Basic authentication is the browser's own, limited to the origin, and answers the site's challenge.</item>
/// <item>Cookies are host-only cookies of the origin's host (secure on https, hidden from the page's scripts).</item>
/// <item>
/// Headers are added to each request to the origin as the browser sends it, through the DevTools protocol's request
/// interception on every page. The browser does not carry such added headers along a redirect: each hop is a request
/// of its own and gets them only if it goes to the origin again.
/// </item>
/// </list>
/// </remarks>
public sealed class SiteAccess
{
    private readonly Uri _origin;
    private readonly PathPattern? _signInPattern;

    public SiteAccess(string origin, SiteCredentials credentials, string? signInPattern)
    {
        _origin = new Uri(origin);
        Origin = CrawlUrl.Origin(_origin);
        Credentials = credentials;
        _signInPattern = string.IsNullOrWhiteSpace(signInPattern) ? null : new PathPattern(signInPattern);
    }

    /// <summary>For example <c>https://example.com</c>; the port only when it is not the default.</summary>
    public string Origin { get; }

    public SiteCredentials Credentials { get; }

    /// <summary>
    /// The session a sign-in flow left (cookies and local storage, as Playwright's storage state JSON); every browser
    /// context of the scan starts with it. Null without a sign-in flow, or before it ran. Kept in memory only.
    /// </summary>
    public string? StorageState { get; set; }

    public bool IsOwnOrigin(Uri uri) => uri.IsAbsoluteUri && string.Equals(CrawlUrl.Origin(uri), Origin, StringComparison.Ordinal);

    private bool IsOwnOrigin(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) && IsOwnOrigin(uri);

    /// <summary>Whether <paramref name="uri"/> is on the site's sign-in page, by the project's pattern.</summary>
    public bool IsSignInPage(Uri uri) => _signInPattern is not null && IsOwnOrigin(uri) && _signInPattern.IsMatch(CrawlUrl.PathAndQuery(uri));

    /// <summary>The settings a browser context needs: basic authentication for the origin, and no service workers.</summary>
    public void Configure(BrowserNewContextOptions options)
    {
        if (Credentials.HasBasic)
        {
            options.HttpCredentials = new HttpCredentials
            {
                Username = Credentials.BasicUserName!,
                Password = Credentials.BasicPassword ?? string.Empty,
                Origin = Origin,
            };
        }

        if (StorageState is not null)
        {
            options.StorageState = StorageState;
        }

        // Requests a service worker makes are not intercepted on the page, so they would go without the headers.
        options.ServiceWorkers = ServiceWorkerPolicy.Block;
    }

    /// <summary>Adds the cookies and the header interception to a new browser context.</summary>
    public async Task ApplyAsync(IBrowserContext context)
    {
        if (Credentials.Cookies.Count > 0)
        {
            var secure = _origin.Scheme == Uri.UriSchemeHttps;
            await context.AddCookiesAsync(Credentials.Cookies.Select(cookie => new Cookie
            {
                Name = cookie.Name,
                Value = cookie.Value,
                // A domain left out makes a host-only cookie: not sent to subdomains.
                Url = Origin + "/",
                Secure = secure,
                HttpOnly = true,
                SameSite = SameSiteAttribute.Lax,
            }));
        }
    }

    /// <summary>
    /// Starts adding the headers to the requests a new page sends to the origin. Requests to other sites, and redirect
    /// hops to them, are let through as they are.
    /// </summary>
    public async Task AttachAsync(IBrowserContext context, IPage page)
    {
        if (Credentials.Headers.Count == 0)
        {
            return;
        }

        var session = await context.NewCDPSessionAsync(page);
        session.Event("Fetch.requestPaused").OnEvent += (_, paused) =>
        {
            if (paused is { } value)
            {
                _ = ContinueAsync(session, value);
            }
        };
        await session.SendAsync("Fetch.enable", new Dictionary<string, object>
        {
            ["patterns"] = new[] { new Dictionary<string, object> { ["urlPattern"] = Origin + "/*", ["requestStage"] = "Request" } },
        });
    }

    private async Task ContinueAsync(ICDPSession session, JsonElement paused)
    {
        var requestId = paused.GetProperty("requestId").GetString()!;
        var request = paused.GetProperty("request");
        var arguments = new Dictionary<string, object> { ["requestId"] = requestId };
        if (IsOwnOrigin(request.GetProperty("url").GetString() ?? string.Empty))
        {
            var names = Credentials.Headers.Select(header => header.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var headers = new List<Dictionary<string, string>>();
            if (request.TryGetProperty("headers", out var original) && original.ValueKind == JsonValueKind.Object)
            {
                headers.AddRange(original.EnumerateObject()
                    .Where(header => !names.Contains(header.Name))
                    .Select(header => new Dictionary<string, string> { ["name"] = header.Name, ["value"] = header.Value.ToString() }));
            }

            headers.AddRange(Credentials.Headers.Select(header => new Dictionary<string, string> { ["name"] = header.Name, ["value"] = header.Value }));
            arguments["headers"] = headers;
        }

        try
        {
            await session.SendAsync("Fetch.continueRequest", arguments);
        }
        catch (PlaywrightException)
        {
            // The page was closed meanwhile.
        }
    }

    /// <summary>
    /// A handler for the scanner's own requests (robots.txt and sitemaps): adds the details to requests to the
    /// origin and follows redirects itself, so that each hop is checked again.
    /// </summary>
    public HttpMessageHandler CreateHandler(HttpMessageHandler inner) =>
        new RedirectHandler(new CredentialHandler(this, inner));

    /// <summary>A handler that adds the details to requests to the origin and leaves redirects to the caller.</summary>
    public HttpMessageHandler CreateCredentialHandler(HttpMessageHandler inner) => new CredentialHandler(this, inner);

    private sealed class CredentialHandler(SiteAccess access, HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri is { } uri && access.IsOwnOrigin(uri))
            {
                var credentials = access.Credentials;
                if (credentials.HasBasic)
                {
                    var pair = Encoding.UTF8.GetBytes($"{credentials.BasicUserName}:{credentials.BasicPassword}");
                    request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(pair));
                }

                foreach (var header in credentials.Headers)
                {
                    request.Headers.Remove(header.Name);
                    request.Headers.TryAddWithoutValidation(header.Name, header.Value);
                }

                if (credentials.Cookies.Count > 0)
                {
                    request.Headers.Remove("Cookie");
                    request.Headers.TryAddWithoutValidation("Cookie", string.Join("; ", credentials.Cookies.Select(c => $"{c.Name}={c.Value}")));
                }
            }

            return base.SendAsync(request, cancellationToken);
        }
    }

    /// <summary>Follows up to five redirects of GET requests, each as a new request.</summary>
    private sealed class RedirectHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        private const int MaxRedirects = 5;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = await base.SendAsync(request, cancellationToken);
            for (var hop = 0; hop < MaxRedirects && IsRedirect(response) && response.Headers.Location is { } location; hop++)
            {
                var next = new Uri(request.RequestUri!, location);
                if (next.Scheme != Uri.UriSchemeHttp && next.Scheme != Uri.UriSchemeHttps)
                {
                    break;
                }

                response.Dispose();
                var follow = new HttpRequestMessage(HttpMethod.Get, next) { Version = request.Version };
                foreach (var header in request.Headers.Where(header => IsCarried(header.Key)))
                {
                    follow.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }

                request = follow;
                response = await base.SendAsync(request, cancellationToken);
            }

            return response;
        }

        private static bool IsRedirect(HttpResponseMessage response) => (int)response.StatusCode is 301 or 302 or 303 or 307 or 308;

        /// <summary>Only the scanner's own headers go along; the sign-in details are added again per hop.</summary>
        private static bool IsCarried(string name) =>
            name.Equals("User-Agent", StringComparison.OrdinalIgnoreCase) || name.Equals("Accept", StringComparison.OrdinalIgnoreCase);
    }
}
