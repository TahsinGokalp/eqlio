using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Scans;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>Opens a page in a real browser and runs the rule engine against it.</summary>
public sealed class PageScanner : IAsyncDisposable
{
    private static readonly string[] RuleTags =
        ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"];

    private const int HtmlSnippetLimit = 2000;

    private readonly SemaphoreSlim _startLock = new(1, 1);
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public async Task<PageScanResult> ScanAsync(string url, CancellationToken cancellationToken)
    {
        var browser = await GetBrowserAsync();

        await using var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
        });

        var page = await context.NewPageAsync();
        await using var cancel = cancellationToken.Register(() => _ = context.CloseAsync());

        await page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.Load, Timeout = 45_000 });

        try
        {
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 5_000 });
        }
        catch (TimeoutException)
        {
            // Pages that never go idle (polling, analytics) are scanned as they are...
        }

        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. RuleTags] },
        });

        var issues = new List<ScanIssue>();
        foreach (var violation in result.Violations)
        {
            foreach (var node in violation.Nodes)
            {
                issues.Add(new ScanIssue
                {
                    RuleId = violation.Id,
                    Impact = node.Impact ?? violation.Impact ?? "minor",
                    Help = violation.Help,
                    Description = violation.Description,
                    HelpUrl = violation.HelpUrl,
                    Tags = violation.Tags ?? [],
                    Selector = node.Target?.ToString(),
                    Html = Truncate(node.Html),
                });
            }
        }

        return new PageScanResult(await page.TitleAsync(), result.TestEngine?.Version, issues);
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
            _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });

            return _browser;
        }
        finally
        {
            _startLock.Release();
        }
    }

    private static string? Truncate(string? value) =>
        value is { Length: > HtmlSnippetLimit } ? value[..HtmlSnippetLimit] : value;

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
