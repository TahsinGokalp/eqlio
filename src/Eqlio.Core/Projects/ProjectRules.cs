namespace Eqlio.Core.Projects;

/// <summary>Allowed values and limits for projects and their scan settings.</summary>
public static class ProjectRules
{
    public const string Desktop = "desktop";
    public const string Mobile = "mobile";

    public const int DefaultMaxPages = 100;
    public const int MaxPagesLimit = 10_000;

    public const int DefaultMaxDepth = 10;
    public const int MaxDepthLimit = 100;

    public const int DefaultRequestDelayMs = 500;
    public const int RequestDelayLimitMs = 60_000;

    public const int DefaultConcurrency = 2;
    public const int ConcurrencyLimit = 10;

    public const int PatternLimit = 50;
    public const int PatternMaxLength = 500;

    public const string DefaultWcagVersion = "2.2";
    public const string DefaultWcagLevel = "AA";
    public const string DefaultLanguage = "en";

    /// <summary>The viewports in the order a page is checked in them; a new project uses all of them.</summary>
    public static readonly IReadOnlyList<string> Viewports = [Desktop, Mobile];

    /// <summary>The known viewports of <paramref name="chosen"/> in check order; desktop when none is known.</summary>
    public static IReadOnlyList<string> OrderViewports(IEnumerable<string>? chosen)
    {
        var set = (chosen ?? []).ToHashSet(StringComparer.Ordinal);
        var ordered = Viewports.Where(set.Contains).ToList();
        return ordered.Count > 0 ? ordered : [Desktop];
    }

    /// <summary>The page as the browser shows it by default: light colours, motion allowed, no forced colours.</summary>
    public const string DefaultMode = "default";

    /// <summary>A dark colour scheme (<c>prefers-color-scheme: dark</c>).</summary>
    public const string DarkMode = "dark";

    /// <summary>A request for less motion (<c>prefers-reduced-motion: reduce</c>).</summary>
    public const string ReducedMotionMode = "reduced-motion";

    /// <summary>Forced colours, as with a high contrast theme (<c>forced-colors: active</c>).</summary>
    public const string ForcedColorsMode = "forced-colors";

    /// <summary>
    /// The extra modes a project can have its pages checked in besides <see cref="DefaultMode"/>, in check order
    /// (<c>docs/display-modes.md</c>); a new project uses none of them.
    /// </summary>
    public static readonly IReadOnlyList<string> ExtraModes = [DarkMode, ReducedMotionMode, ForcedColorsMode];

    /// <summary>Every mode a finding can be found in, the default first.</summary>
    public static readonly IReadOnlyList<string> Modes = [DefaultMode, .. ExtraModes];

    /// <summary>The known modes of <paramref name="chosen"/> in the order of <see cref="Modes"/>.</summary>
    public static IReadOnlyList<string> OrderModes(IEnumerable<string>? chosen)
    {
        var set = (chosen ?? []).ToHashSet(StringComparer.Ordinal);
        return [.. Modes.Where(set.Contains)];
    }

    public static readonly IReadOnlyList<string> WcagVersions = ["2.1", "2.2"];
    public static readonly IReadOnlyList<string> WcagLevels = ["A", "AA"];
    public static readonly IReadOnlyList<string> Languages = Localization.InterfaceLanguages.All;
}
