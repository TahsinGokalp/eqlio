using Eqlio.Core.Projects;

namespace Eqlio.Scanner;

/// <summary>A screen a page is checked on: its size, whether it is a touch phone, and which User-Agent it sends.</summary>
public sealed record ScanViewport(string Name, int Width, int Height, bool IsMobile, float DeviceScaleFactor)
{
    public static readonly ScanViewport Desktop = new(ProjectRules.Desktop, 1280, 800, IsMobile: false, DeviceScaleFactor: 1);

    /// <summary>A phone held upright, with touch input and a mobile User-Agent.</summary>
    public static readonly ScanViewport Mobile = new(ProjectRules.Mobile, 390, 844, IsMobile: true, DeviceScaleFactor: 2);

    public static ScanViewport For(string name) => name == ProjectRules.Mobile ? Mobile : Desktop;

    /// <summary>The scan's viewports in check order (desktop first); desktop when none is known.</summary>
    public static IReadOnlyList<ScanViewport> ForSettings(ScanSettings settings) =>
        [.. ProjectRules.OrderViewports(settings.Viewports).Select(For)];
}
