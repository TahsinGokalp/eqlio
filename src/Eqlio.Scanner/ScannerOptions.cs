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

    public static ScannerOptions FromConfiguration(IConfiguration configuration) => new()
    {
        UserAgent = configuration["Scanner:UserAgent"] is { Length: > 0 } agent ? agent : null,
        MobileUserAgent = configuration["Scanner:MobileUserAgent"] is { Length: > 0 } mobileAgent ? mobileAgent : null,
        PagesPerBrowserContext = Math.Max(1, configuration.GetValue("Scanner:PagesPerBrowserContext", 25)),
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
