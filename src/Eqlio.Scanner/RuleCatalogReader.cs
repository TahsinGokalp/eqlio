using System.Text.Json;
using Deque.AxeCore.Commons;
using Eqlio.Core.Rules;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>Reads the rule list of the bundled rule engine in a blank page, with Eqlio's own keyboard rules added.</summary>
public static class RuleCatalogReader
{
    // getRules() gives the texts and tags; the severity and the default on/off state are only on the rule objects.
    private const string ReadRules = """
        () => {
          const internal = new Map((axe._audit?.rules ?? []).map(rule => [rule.id, rule]));
          return JSON.stringify({
            version: axe.version,
            rules: axe.getRules().map(rule => ({
              id: rule.ruleId,
              impact: internal.get(rule.ruleId)?.impact ?? null,
              enabled: internal.get(rule.ruleId)?.enabled !== false,
              tags: rule.tags ?? [],
              help: rule.help,
              description: rule.description ?? null,
              helpUrl: rule.helpUrl ?? null,
            })),
          });
        }
        """;

    /// <summary>Loads the engine into a blank page of <paramref name="context"/> and builds its catalog.</summary>
    public static async Task<RuleCatalogBuild> ReadAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        try
        {
            // Nothing in here needs the network.
            await page.RouteAsync("**/*", route => route.AbortAsync());
            await page.AddScriptTagAsync(new PageAddScriptTagOptions { Content = new BundledAxeScriptProvider().GetScript() });
            var json = await page.EvaluateAsync<string>(ReadRules);
            var engine = JsonSerializer.Deserialize<EngineRules>(json, JsonSerializerOptions.Web)
                ?? throw new InvalidOperationException("The rule engine returned no rules.");
            var rules = engine.Rules.Select(rule => new EngineRuleInfo(
                rule.Id, rule.Impact, rule.Enabled, rule.Tags, rule.Help, rule.Description, rule.HelpUrl));
            // Eqlio's own keyboard rules are run by the scanner, not the engine, but are catalogued with its rules.
            return RuleCatalogBuilder.Build(engine.Version, rules.Concat(KeyboardRules.Rules), DateTimeOffset.UtcNow);
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    private sealed record EngineRules(string Version, List<EngineRuleJson> Rules);

    private sealed record EngineRuleJson(
        string Id, string? Impact, bool Enabled, string[] Tags, string Help, string? Description, string? HelpUrl);
}
