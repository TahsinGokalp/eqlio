using Eqlio.Core.Rules;
using Eqlio.Core.Network;
using Eqlio.Scanner.Network;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>
/// Owns the browser and hands out <see cref="BrowserSlot"/>s, each with its own proxy and a browser context per viewport.
/// </summary>
/// <remarks>
/// All browser traffic goes through a <see cref="FilteringProxy"/>, so internal addresses stay out of reach unless
/// <see cref="ScanTargetPolicy"/> allows them.
/// </remarks>
public sealed class PageScanner(ScanTargetPolicy policy, ScannerOptions options, ILogger<PageScanner> logger) : IAsyncDisposable
{
    private readonly SemaphoreSlim _startLock = new(1, 1);
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private RuleCatalogBuild? _catalog;

    public ScanTargetPolicy Policy => policy;

    public ScannerOptions Options => options;

    /// <summary>Results of links to other sites, kept for later scans of this worker.</summary>
    public Crawling.LinkResultCache LinkCache { get; } = new(TimeSpan.FromMinutes(options.ExternalLinkCacheMinutes));

    /// <summary>The User-Agent sent with every request of a scan.</summary>
    public async Task<string> GetUserAgentAsync() => options.UserAgentFor((await GetBrowserAsync()).Version);

    /// <summary>The bundled rule engine's catalog, read once per process.</summary>
    public async Task<RuleCatalogBuild> GetRuleCatalogAsync()
    {
        if (_catalog is not null)
        {
            return _catalog;
        }

        var browser = await GetBrowserAsync();
        await using var context = await browser.NewContextAsync();
        var build = await RuleCatalogReader.ReadAsync(context);
        foreach (var problem in build.Problems)
        {
            logger.LogWarning("Rule catalog {EngineVersion}: {Problem}", build.Catalog.EngineVersion, problem);
        }

        return _catalog = build;
    }

    /// <param name="access">The scan's sign-in details, added to the requests to their origin; null for none.</param>
    public async Task<BrowserSlot> OpenSlotAsync(SiteAccess? access = null)
    {
        var browser = await GetBrowserAsync();
        var proxy = FilteringProxy.Start(policy, logger);

        // Contexts are opened when a viewport is first needed; all of them send their traffic through the slot's proxy.
        return new BrowserSlot(policy, options, proxy, async viewport =>
        {
            var contextOptions = new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = viewport.Width, Height = viewport.Height },
                ScreenSize = new ScreenSize { Width = viewport.Width, Height = viewport.Height },
                DeviceScaleFactor = viewport.DeviceScaleFactor,
                IsMobile = viewport.IsMobile,
                HasTouch = viewport.IsMobile,
                Proxy = new Proxy { Server = proxy.Address },
                UserAgent = options.UserAgentFor(viewport, browser.Version),
            };
            access?.Configure(contextOptions);
            var context = await browser.NewContextAsync(contextOptions);
            if (access is not null)
            {
                await access.ApplyAsync(context);
            }

            return context;
        }, logger, access);
    }

    /// <summary>A context for checking a suggested fix: no scripts and no network (see <see cref="Fixes.FixCheckPage"/>).</summary>
    public async Task<IBrowserContext> OpenFixCheckContextAsync() =>
        await (await GetBrowserAsync()).NewContextAsync(Fixes.FixCheckPage.ContextOptions());

    /// <summary>A context for printing a report: offline and without scripts, as the report has neither links to load nor code.</summary>
    public async Task<IBrowserContext> OpenReportContextAsync() =>
        await (await GetBrowserAsync()).NewContextAsync(new BrowserNewContextOptions
        {
            Offline = true,
            JavaScriptEnabled = false,
            ServiceWorkers = ServiceWorkerPolicy.Block,
            AcceptDownloads = false,
        });

    private async Task<IBrowser> GetBrowserAsync()
    {
        if (_browser is { IsConnected: true })
        {
            return _browser;
        }

        await _startLock.WaitAsync();
        try
        {
            if (_browser is { IsConnected: true })
            {
                return _browser;
            }

            _playwright ??= await Playwright.CreateAsync();
            _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true,
                // WebRTC can send UDP around the proxy; keep it to proxied connections only.
                Args = ["--force-webrtc-ip-handling-policy=disable_non_proxied_udp"],
            });

            return _browser;
        }
        finally
        {
            _startLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
        _startLock.Dispose();
    }
}
