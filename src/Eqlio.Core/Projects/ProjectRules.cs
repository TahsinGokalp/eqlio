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

    public static readonly IReadOnlyList<string> Viewports = [Desktop, Mobile];
    public static readonly IReadOnlyList<string> WcagVersions = ["2.1", "2.2"];
    public static readonly IReadOnlyList<string> WcagLevels = ["A", "AA"];
    public static readonly IReadOnlyList<string> Languages = ["en", "tr", "de"];

    /// <summary>
    /// The rule engine tags for a WCAG version and level, plus best practices.
    /// Each version includes the criteria of the earlier ones.
    /// </summary>
    public static string[] RuleTags(string wcagVersion, string wcagLevel)
    {
        var aa = wcagLevel == "AA";
        List<string> tags = ["wcag2a", "wcag21a"];
        if (aa)
        {
            tags.AddRange(["wcag2aa", "wcag21aa"]);
        }

        // The 2.2 additions the engine checks automatically are all level AA.
        if (aa && wcagVersion == "2.2")
        {
            tags.Add("wcag22aa");
        }

        tags.Add("best-practice");
        return [.. tags];
    }
}
