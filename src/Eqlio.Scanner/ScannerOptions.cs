using Microsoft.Extensions.Configuration;

namespace Eqlio.Scanner;

/// <summary>Worker-wide scanner settings from the <c>Scanner</c> configuration section.</summary>
public sealed class ScannerOptions
{
    /// <summary>The name sites see in the User-Agent and that robots.txt groups are matched against.</summary>
    public const string ProductToken = "Eqlio";

    public const string InfoUrl = "https://github.com/TahsinGokalp/eqlio";

    /// <summary>Replaces the whole User-Agent header when set.</summary>
    public string? UserAgent { get; init; }

    /// <summary>Replaces the whole User-Agent header of the mobile viewport when set; falls back to <see cref="UserAgent"/>.</summary>
    public string? MobileUserAgent { get; init; }

    /// <summary>Pages one browser context loads before it is replaced, which keeps the browser's memory in check.</summary>
    public int PagesPerBrowserContext { get; init; } = 25;

    /// <summary>Most screenshots of one rule's elements per page and viewport; 0 takes none.</summary>
    public int ScreenshotsPerRule { get; init; } = 5;

    /// <summary>Largest screenshot file kept, in bytes; a larger one is retried at a lower quality, then dropped.</summary>
    public int ScreenshotMaxBytes { get; init; } = 512 * 1024;

    /// <summary>WebP quality of screenshots, 1 to 100.</summary>
    public int ScreenshotQuality { get; init; } = 75;

    /// <summary>Tallest full-page screenshot, in CSS pixels; a longer page is cut off there.</summary>
    public int FullPageMaxHeight { get; init; } = 8000;

    /// <summary>Most Tab stops the keyboard walk records per page.</summary>
    public int KeyboardMaxStops { get; init; } = 100;

    /// <summary>Longest the keyboard walk of one page may take, in seconds; the stops reached by then are kept.</summary>
    public int KeyboardSeconds { get; init; } = 20;

    /// <summary>
    /// Most bytes read from the start of a linked PDF for the first look at it (tagged, title, language); 0 reads
    /// none. Other documents are never read, only their headers asked for.
    /// </summary>
    public int DocumentPeekBytes { get; init; } = 64 * 1024;

    /// <summary>Most documents one scan lists.</summary>
    public int MaxDocuments { get; init; } = 500;

    /// <summary>Most distinct link addresses one scan checks for broken links.</summary>
    public int MaxLinks { get; init; } = 5000;

    /// <summary>Longest one link may take to answer, redirects included, in seconds.</summary>
    public int LinkTimeoutSeconds { get; init; } = 10;

    /// <summary>Milliseconds between two requests to the same host on another site.</summary>
    public int ExternalLinkDelayMs { get; init; } = 1000;

    /// <summary>Minutes a worker keeps the result of a link to another site for later scans; 0 keeps none.</summary>
    public int ExternalLinkCacheMinutes { get; init; } = 60;

    /// <summary>Links checked at the same time; requests to one host still wait their turn.</summary>
    public int LinkConcurrency { get; init; } = 4;

    public static ScannerOptions FromConfiguration(IConfiguration configuration) => new()
    {
        ScreenshotsPerRule = Math.Max(0, configuration.GetValue("Scanner:ScreenshotsPerRule", 5)),
        ScreenshotMaxBytes = Math.Max(16 * 1024, configuration.GetValue("Scanner:ScreenshotMaxBytes", 512 * 1024)),
        ScreenshotQuality = Math.Clamp(configuration.GetValue("Scanner:ScreenshotQuality", 75), 1, 100),
        FullPageMaxHeight = Math.Clamp(configuration.GetValue("Scanner:FullPageMaxHeight", 8000), 800, 30000),
        UserAgent = configuration["Scanner:UserAgent"] is { Length: > 0 } agent ? agent : null,
        MobileUserAgent = configuration["Scanner:MobileUserAgent"] is { Length: > 0 } mobileAgent ? mobileAgent : null,
        PagesPerBrowserContext = Math.Max(1, configuration.GetValue("Scanner:PagesPerBrowserContext", 25)),
        KeyboardMaxStops = Math.Clamp(configuration.GetValue("Scanner:KeyboardMaxStops", 100), 1, 1000),
        KeyboardSeconds = Math.Clamp(configuration.GetValue("Scanner:KeyboardSeconds", 20), 1, 300),
        DocumentPeekBytes = Math.Clamp(configuration.GetValue("Scanner:DocumentPeekBytes", 64 * 1024), 0, 1024 * 1024),
        MaxDocuments = Math.Clamp(configuration.GetValue("Scanner:MaxDocuments", 500), 0, 10_000),
        MaxLinks = Math.Clamp(configuration.GetValue("Scanner:MaxLinks", 5000), 0, 50_000),
        LinkTimeoutSeconds = Math.Clamp(configuration.GetValue("Scanner:LinkTimeoutSeconds", 10), 1, 120),
        ExternalLinkDelayMs = Math.Clamp(configuration.GetValue("Scanner:ExternalLinkDelayMs", 1000), 0, 60_000),
        ExternalLinkCacheMinutes = Math.Clamp(configuration.GetValue("Scanner:ExternalLinkCacheMinutes", 60), 0, 7 * 24 * 60),
        LinkConcurrency = Math.Clamp(configuration.GetValue("Scanner:LinkConcurrency", 4), 1, 16),
    };

    /// <summary>A Chrome User-Agent with Eqlio's name, version and an address that explains the visits.</summary>
    public string UserAgentFor(string browserVersion)
    {
        if (UserAgent is not null)
        {
            return UserAgent;
        }

        return $"Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{browserVersion} Safari/537.36 {Suffix}";
    }

    /// <summary>A Chrome for Android User-Agent with the same additions, sent by the mobile viewport.</summary>
    public string MobileUserAgentFor(string browserVersion)
    {
        if ((MobileUserAgent ?? UserAgent) is { } custom)
        {
            return custom;
        }

        return $"Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{browserVersion} Mobile Safari/537.36 {Suffix}";
    }

    /// <summary>The User-Agent of <paramref name="viewport"/>.</summary>
    public string UserAgentFor(ScanViewport viewport, string browserVersion) =>
        viewport.IsMobile ? MobileUserAgentFor(browserVersion) : UserAgentFor(browserVersion);

    private static string Suffix
    {
        get
        {
            var version = typeof(ScannerOptions).Assembly.GetName().Version ?? new Version(1, 0);
            return $"{ProductToken}/{version.Major}.{version.Minor} (+{InfoUrl})";
        }
    }
}
