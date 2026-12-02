using Eqlio.Scanner.Network;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>Owns the browser and hands out <see cref="BrowserSlot"/>s, each a browser context behind its own proxy.</summary>
/// <remarks>
/// All browser traffic goes through a <see cref="FilteringProxy"/>, so internal addresses stay out of reach unless
/// <see cref="ScanTargetPolicy"/> allows them.
/// </remarks>
public sealed class PageScanner(ScanTargetPolicy policy, ScannerOptions options, ILogger<PageScanner> logger) : IAsyncDisposable
{
    private readonly SemaphoreSlim _startLock = new(1, 1);
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public ScanTargetPolicy Policy => policy;

    public ScannerOptions Options => options;

    /// <summary>The User-Agent sent with every request of a scan.</summary>
    public async Task<string> GetUserAgentAsync() => options.UserAgentFor((await GetBrowserAsync()).Version);

    public async Task<BrowserSlot> OpenSlotAsync()
    {
        var browser = await GetBrowserAsync();
        var proxy = FilteringProxy.Start(policy, logger);
        try
        {
            var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
                Proxy = new Proxy { Server = proxy.Address },
                UserAgent = options.UserAgentFor(browser.Version),
            });

            return new BrowserSlot(policy, proxy, context, logger);
        }
        catch
        {
            await proxy.DisposeAsync();
            throw;
        }
    }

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
