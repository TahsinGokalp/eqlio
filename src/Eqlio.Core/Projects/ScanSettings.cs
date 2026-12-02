namespace Eqlio.Core.Projects;

/// <summary>How a project's site is scanned. Stored with the project as JSON.</summary>
public class ScanSettings
{
    /// <summary>Most pages one scan visits.</summary>
    public int MaxPages { get; set; } = ProjectRules.DefaultMaxPages;

    /// <summary>Path patterns a page must match to be scanned; empty means every page.</summary>
    public List<string> IncludePatterns { get; set; } = [];

    /// <summary>Path patterns of pages that are never scanned.</summary>
    public List<string> ExcludePatterns { get; set; } = [];

    /// <summary>Viewports each page is scanned in: <c>desktop</c>, <c>mobile</c>.</summary>
    public List<string> Viewports { get; set; } = [ProjectRules.Desktop];

    /// <summary><c>2.1</c> or <c>2.2</c>.</summary>
    public string WcagVersion { get; set; } = ProjectRules.DefaultWcagVersion;

    /// <summary><c>A</c> or <c>AA</c>.</summary>
    public string WcagLevel { get; set; } = ProjectRules.DefaultWcagLevel;

    /// <summary>Pages opened at the same time during one scan.</summary>
    public int Concurrency { get; set; } = ProjectRules.DefaultConcurrency;
}
