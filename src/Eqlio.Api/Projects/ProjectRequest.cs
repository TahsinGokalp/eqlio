using Eqlio.Core.Projects;
using Eqlio.Core.Scans;

namespace Eqlio.Api.Projects;

/// <summary>The body of create and update. A missing setting takes its default value.</summary>
public record ProjectRequest(string? Name, string? BaseUrl, string? DefaultLanguage, ScanSettingsRequest? Settings)
{
    /// <summary>Checks every field and returns the cleaned values, or the errors per field.</summary>
    public bool TryValidate(out ValidProject project, out Dictionary<string, string[]> errors)
    {
        errors = [];
        project = null!;

        var name = Name?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            errors["name"] = ["Enter a name."];
        }
        else if (name.Length > Project.NameMaxLength)
        {
            errors["name"] = [$"Use at most {Project.NameMaxLength} characters."];
        }

        if (!ScanUrl.TryNormalize(BaseUrl, out var baseUrl))
        {
            errors["baseUrl"] = ["Enter a full http or https address."];
        }

        var language = string.IsNullOrWhiteSpace(DefaultLanguage) ? ProjectRules.DefaultLanguage : DefaultLanguage.Trim();
        if (!ProjectRules.Languages.Contains(language))
        {
            errors["defaultLanguage"] = [$"Choose one of: {string.Join(", ", ProjectRules.Languages)}."];
        }

        var settings = (Settings ?? new ScanSettingsRequest()).Validate(errors);

        if (errors.Count > 0)
        {
            return false;
        }

        project = new ValidProject(name, baseUrl!, language, settings);
        return true;
    }
}

public record ScanSettingsRequest(
    int? MaxPages = null,
    bool? UseSitemap = null,
    bool? FollowLinks = null,
    int? MaxDepth = null,
    bool? RespectRobotsTxt = null,
    int? RequestDelayMs = null,
    List<string?>? IncludePatterns = null,
    List<string?>? ExcludePatterns = null,
    List<string?>? Viewports = null,
    string? WcagVersion = null,
    string? WcagLevel = null,
    int? Concurrency = null,
    bool? FullPageScreenshots = null)
{
    public ScanSettings Validate(Dictionary<string, string[]> errors)
    {
        var settings = new ScanSettings
        {
            MaxPages = MaxPages ?? ProjectRules.DefaultMaxPages,
            UseSitemap = UseSitemap ?? true,
            FollowLinks = FollowLinks ?? true,
            MaxDepth = MaxDepth ?? ProjectRules.DefaultMaxDepth,
            RespectRobotsTxt = RespectRobotsTxt ?? true,
            RequestDelayMs = RequestDelayMs ?? ProjectRules.DefaultRequestDelayMs,
            Concurrency = Concurrency ?? ProjectRules.DefaultConcurrency,
            FullPageScreenshots = FullPageScreenshots ?? false,
            WcagVersion = WcagVersion?.Trim() ?? ProjectRules.DefaultWcagVersion,
            WcagLevel = WcagLevel?.Trim().ToUpperInvariant() ?? ProjectRules.DefaultWcagLevel,
            IncludePatterns = CleanPatterns(IncludePatterns, "settings.includePatterns", errors),
            ExcludePatterns = CleanPatterns(ExcludePatterns, "settings.excludePatterns", errors),
            Viewports = Viewports is null
                ? [.. ProjectRules.Viewports]
                : [.. Viewports.Select(v => v?.Trim().ToLowerInvariant() ?? string.Empty).Distinct()],
        };

        if (settings.MaxPages is < 1 or > ProjectRules.MaxPagesLimit)
        {
            errors["settings.maxPages"] = [$"Enter a whole number from 1 to {ProjectRules.MaxPagesLimit}."];
        }

        if (settings.MaxDepth is < 1 or > ProjectRules.MaxDepthLimit)
        {
            errors["settings.maxDepth"] = [$"Enter a whole number from 1 to {ProjectRules.MaxDepthLimit}."];
        }

        if (settings.RequestDelayMs is < 0 or > ProjectRules.RequestDelayLimitMs)
        {
            errors["settings.requestDelayMs"] = [$"Enter a whole number from 0 to {ProjectRules.RequestDelayLimitMs}."];
        }

        if (settings.Concurrency is < 1 or > ProjectRules.ConcurrencyLimit)
        {
            errors["settings.concurrency"] = [$"Enter a whole number from 1 to {ProjectRules.ConcurrencyLimit}."];
        }

        if (settings.Viewports.Count == 0 || settings.Viewports.Any(v => !ProjectRules.Viewports.Contains(v)))
        {
            errors["settings.viewports"] = [$"Choose at least one of: {string.Join(", ", ProjectRules.Viewports)}."];
        }

        if (!ProjectRules.WcagVersions.Contains(settings.WcagVersion))
        {
            errors["settings.wcagVersion"] = [$"Choose one of: {string.Join(", ", ProjectRules.WcagVersions)}."];
        }

        if (!ProjectRules.WcagLevels.Contains(settings.WcagLevel))
        {
            errors["settings.wcagLevel"] = [$"Choose one of: {string.Join(", ", ProjectRules.WcagLevels)}."];
        }

        return settings;
    }

    /// <summary>Patterns are paths that start with "/" and may use "*" for any characters. Blank lines are dropped.</summary>
    private static List<string> CleanPatterns(List<string?>? input, string field, Dictionary<string, string[]> errors)
    {
        var patterns = (input ?? [])
            .Select(p => p?.Trim() ?? string.Empty)
            .Where(p => p.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (patterns.Count > ProjectRules.PatternLimit)
        {
            errors[field] = [$"Use at most {ProjectRules.PatternLimit} patterns."];
        }
        else if (patterns.FirstOrDefault(p => !IsPattern(p)) is { } invalid)
        {
            errors[field] = [$"Each pattern is a path that starts with / and has no spaces, for example /blog/*. Invalid: {invalid}"];
        }

        return patterns;
    }

    private static bool IsPattern(string pattern) =>
        pattern.Length <= ProjectRules.PatternMaxLength
        && pattern[0] == '/'
        && !pattern.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));
}

public record ValidProject(string Name, string BaseUrl, string DefaultLanguage, ScanSettings Settings);
