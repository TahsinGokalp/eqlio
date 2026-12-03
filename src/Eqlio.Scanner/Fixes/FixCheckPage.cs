using System.Net;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Core.Ai;
using Microsoft.Playwright;

namespace Eqlio.Scanner.Fixes;

/// <summary>The outcome of checking a fix: how the rule judged it, the engine's message, and the engine's version.</summary>
public record FixCheckResult(FixCheckStatus Status, string? Message, string? EngineVersion);

/// <summary>
/// Checks a suggested fix with the same rule in a page that holds nothing but the element. The page is isolated:
/// <list type="bullet">
/// <item>its browser context is offline and aborts every request, and the page starts with a content security policy
/// that allows no source at all, so nothing is fetched and no script, event handler or <c>javascript:</c> link runs;</item>
/// <item>the element is parsed with <c>DOMParser</c>, which builds an inert document whose scripts never run, and moved
/// into the page from there; <c>meta</c> elements with <c>http-equiv</c> (a refresh, or a policy) are left out.</item>
/// </list>
/// The rule engine is put in by the browser driver, which the policy does not apply to. Scripts are not switched off
/// for the whole context, because the engine needs timers that a context without scripts never runs.
/// </summary>
public static class FixCheckPage
{
    /// <summary>
    /// Allows nothing to load or run, scripts included; inline styles are kept, as some rules depend on them. A policy
    /// can only be tightened later, never loosened.
    /// </summary>
    public const string ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'";

    /// <summary>The empty page the element is put into.</summary>
    public static readonly string Skeleton =
        $"""<!DOCTYPE html><html><head><meta charset="utf-8" data-eqlio><meta http-equiv="Content-Security-Policy" content="{WebUtility.HtmlEncode(ContentSecurityPolicy)}" data-eqlio></head><body></body></html>""";

    /// <summary>
    /// Replaces the page's root attributes, head and body with those of the parsed element. The rule engine reports
    /// the root element as its start tag only (such as <c>&lt;html class="js"&gt;</c>), which parses to a root with
    /// those attributes; head elements such as <c>title</c> land in the head, everything else in the body.
    /// </summary>
    private const string Insert = """
        html => {
          const parsed = new DOMParser().parseFromString(html, 'text/html');
          parsed.querySelectorAll('meta[http-equiv]').forEach(meta => meta.remove());
          const copy = (from, to) => {
            for (const attribute of [...to.attributes]) to.removeAttribute(attribute.name);
            for (const attribute of from.attributes) to.setAttribute(attribute.name, attribute.value);
          };
          copy(parsed.documentElement, document.documentElement);
          copy(parsed.body, document.body);
          document.head.querySelectorAll(':scope > :not([data-eqlio])').forEach(node => node.remove());
          document.head.append(...[...parsed.head.childNodes].map(node => document.adoptNode(node)));
          document.body.replaceChildren(...[...parsed.body.childNodes].map(node => document.adoptNode(node)));
        }
        """;

    /// <summary>The options of every context a fix is checked in.</summary>
    public static BrowserNewContextOptions ContextOptions() => new()
    {
        Offline = true,
        BypassCSP = false,
        ServiceWorkers = ServiceWorkerPolicy.Block,
        AcceptDownloads = false,
        ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
    };

    /// <summary>
    /// Checks the original element and the fix one after the other. The original has to fail on its own as well;
    /// if it does not, the check cannot show that the fix is what made the rule pass.
    /// </summary>
    public static async Task<FixCheckResult> CheckAsync(
        IBrowserContext context, string ruleId, string originalHtml, string fixedHtml, CancellationToken cancellationToken)
    {
        var page = await OpenAsync(context);
        try
        {
            var original = await RunAsync(page, ruleId, originalHtml);
            cancellationToken.ThrowIfCancellationRequested();
            var fix = await RunAsync(page, ruleId, fixedHtml);

            var reproduced = original.Status is FixCheckStatus.Failed or FixCheckStatus.Inconclusive;
            var status = fix.Status == FixCheckStatus.Failed || reproduced ? fix.Status : FixCheckStatus.NotReproduced;
            return fix with { Status = status };
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    /// <summary>A new page of <paramref name="context"/> with the empty, locked-down document.</summary>
    public static async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.RouteAsync("**/*", route => route.AbortAsync());
        page.Download += async (_, download) => await download.CancelAsync();
        await page.SetContentAsync(Skeleton, new PageSetContentOptions { Timeout = 15_000 });
        return page;
    }

    /// <summary>Puts <paramref name="fragment"/> into a page from <see cref="OpenAsync"/>, in place of what it held.</summary>
    public static async Task LoadAsync(IPage page, string fragment) => await page.EvaluateAsync(Insert, fragment.Trim());

    private static async Task<FixCheckResult> RunAsync(IPage page, string ruleId, string fragment)
    {
        await LoadAsync(page, fragment);

        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions { Type = "rule", Values = [ruleId] },
        });

        var version = result.TestEngine?.Version;
        if (First(result.Violations, ruleId) is { } violation)
        {
            return new FixCheckResult(FixCheckStatus.Failed, Message(violation), version);
        }

        if (First(result.Incomplete, ruleId) is { } incomplete)
        {
            return new FixCheckResult(FixCheckStatus.Inconclusive, Message(incomplete), version);
        }

        return First(result.Passes, ruleId) is not null
            ? new FixCheckResult(FixCheckStatus.Passed, null, version)
            : new FixCheckResult(FixCheckStatus.NotApplicable, null, version);
    }

    private static AxeResultItem? First(AxeResultItem[]? items, string ruleId) =>
        items?.FirstOrDefault(item => item.Id == ruleId && item.Nodes is { Length: > 0 });

    /// <summary>The messages of the engine's checks on the first element, such as "Element has no title attribute".</summary>
    private static string? Message(AxeResultItem item)
    {
        var node = item.Nodes?.FirstOrDefault();
        if (node is null)
        {
            return null;
        }

        var messages = new[] { node.All, node.None, node.Any }
            .SelectMany(checks => checks ?? [])
            .Select(check => check.Message?.Trim())
            .Where(text => !string.IsNullOrEmpty(text))
            .Distinct()
            .Take(8)
            .ToList();
        if (messages.Count == 0)
        {
            return null;
        }

        var message = string.Join("; ", messages);
        return message.Length <= AiFix.MessageMaxLength ? message : message[..AiFix.MessageMaxLength];
    }
}
