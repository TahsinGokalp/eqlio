using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Rules;
using Eqlio.Core.Wcag;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>The WCAG success criteria and the rule engine's rules.</summary>
public static class RuleEndpoints
{
    public static void MapRuleEndpoints(this RouteGroupBuilder api)
    {
        var rules = api.MapGroup("").WithTags("Rules");
        rules.MapGet("/wcag/criteria", Criteria)
            .WithSummary("The success criteria of a WCAG version and level, with their automation status and rules")
            .Produces<CriterionList>()
            .ProducesValidationProblem();
        rules.MapGet("/rules", Rules)
            .WithSummary("The rules of the latest rule catalog with their severity and success criteria")
            .Produces<RuleList>();
    }

    /// <summary>
    /// The success criteria of a WCAG version and level (default 2.2 AA), each with its automation status and the
    /// rules of the latest stored rule catalog that check it.
    /// </summary>
    private static async Task<IResult> Criteria(
        string? version, string? level, string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        version ??= ProjectRules.DefaultWcagVersion;
        level ??= ProjectRules.DefaultWcagLevel;
        var errors = new Dictionary<string, string[]>();
        if (!WcagCatalog.Versions.Contains(version))
        {
            errors["version"] = [$"Use one of {string.Join(", ", WcagCatalog.Versions)}."];
        }

        if (!WcagCatalog.Levels.Contains(level))
        {
            errors["level"] = [$"Use one of {string.Join(", ", WcagCatalog.Levels)}."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var (engineVersion, rules) = await LatestRulesAsync(db, cancellationToken);
        var language = CriterionDto.Language(lang);
        var byCriterion = rules
            .Where(rule => RuleSelection.Runs(rule, version, level))
            .SelectMany(rule => rule.Criteria.Select(number => (number, rule.RuleId)))
            .ToLookup(pair => pair.number, pair => pair.RuleId);

        var criteria = WcagCatalog.For(version, level)
            .Select(c => new CriterionListItem(
                c.Number,
                c.Name(language),
                c.Level,
                c.Version,
                c.Automation,
                c.UnderstandingUrl,
                [.. byCriterion[c.Number].Order(StringComparer.Ordinal)]))
            .ToList();

        return Results.Ok(new CriterionList(version, level, engineVersion, criteria));
    }

    /// <summary>The rules of the latest stored rule catalog, with the criteria each checks.</summary>
    private static async Task<IResult> Rules(string? lang, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var (engineVersion, rules) = await LatestRulesAsync(db, cancellationToken);
        var language = CriterionDto.Language(lang);
        return Results.Ok(new RuleList(
            engineVersion,
            [.. rules.Select(rule => new RuleDto(
                rule.RuleId,
                rule.Impact,
                rule.BestPractice,
                rule.Experimental,
                rule.Deprecated,
                rule.Help,
                rule.Description,
                rule.HelpUrl,
                CriterionDto.For(rule.Criteria, language)))]));
    }

    private static async Task<(string? EngineVersion, List<EngineRule> Rules)> LatestRulesAsync(
        EqlioDbContext db, CancellationToken cancellationToken)
    {
        var engineVersion = await RuleCatalogStore.LatestVersionAsync(db, cancellationToken);
        var rules = engineVersion is null
            ? []
            : await db.EngineRules
                .AsNoTracking()
                .Where(rule => rule.EngineVersion == engineVersion)
                .OrderBy(rule => rule.RuleId)
                .ToListAsync(cancellationToken);
        return (engineVersion, rules);
    }
}

/// <summary>A success criterion as issues and rules show it.</summary>
public record CriterionDto(string Number, string Name, string Level, string Version)
{
    /// <summary>A supported language, or English.</summary>
    public static string Language(string? lang) => lang is not null && ProjectRules.Languages.Contains(lang) ? lang : "en";

    public static IReadOnlyList<CriterionDto> For(IEnumerable<string> numbers, string language) =>
    [
        .. numbers
            .Select(WcagCatalog.Find)
            .OfType<WcagCriterion>()
            .Select(c => new CriterionDto(c.Number, c.Name(language), c.Level, c.Version)),
    ];
}

/// <param name="EngineVersion">The rule catalog the rules come from; empty until a worker has run a scan.</param>
public record CriterionList(string Version, string Level, string? EngineVersion, IReadOnlyList<CriterionListItem> Criteria);

/// <param name="Rules">The rules a project with this version and level runs for the criterion.</param>
public record CriterionListItem(
    string Number,
    string Name,
    string Level,
    string Version,
    WcagAutomation Automation,
    string? UnderstandingUrl,
    IReadOnlyList<string> Rules);

public record RuleList(string? EngineVersion, IReadOnlyList<RuleDto> Rules);

public record RuleDto(
    string Id,
    string Impact,
    bool BestPractice,
    bool Experimental,
    bool Deprecated,
    string Help,
    string? Description,
    string? HelpUrl,
    IReadOnlyList<CriterionDto> Criteria);
