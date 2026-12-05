using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Eqlio.Api.Sharing;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// The pages a shared link shows besides the report (its password form, a link that does not work, too many attempts)
/// in a real browser, served with their own headers: axe-core, no request beyond the page, reflow at 320 CSS pixels and
/// a visible focus. The shared report itself is the report file, checked in <see cref="ReportScanTests"/>.
/// </summary>
[Collection(CrawlCollection.Name)]
public sealed class SharedReportPageTests(CrawlFixture fixture, ITestOutputHelper output)
{
    public static TheoryData<string> Languages => new(Eqlio.Core.Localization.InterfaceLanguages.All);

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task The_pages_of_a_shared_link_are_accessible_in_each_language(string language)
    {
        foreach (var (name, html) in new[]
                 {
                     ("password", SharedReportPages.Password(language, wrongPassword: false)),
                     ("wrong password", SharedReportPages.Password(language, wrongPassword: true)),
                     ("not found", SharedReportPages.NotFound(language)),
                     ("too many", SharedReportPages.TooMany(language)),
                 })
        {
            foreach (var dark in new[] { false, true })
            {
                await CheckAsync($"{name}, {language}{(dark ? ", dark" : string.Empty)}", html, language, dark);
            }
        }
    }

    private async Task CheckAsync(string name, string html, string language, bool dark)
    {
        await using var context = await fixture.Scanner.OpenFixCheckContextAsync();
        var page = await context.NewPageAsync();
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ColorScheme = dark ? ColorScheme.Dark : ColorScheme.Light });
        var requests = new List<string>();
        page.Request += (_, request) => requests.Add(request.Url);
        await page.RouteAsync("**/*", route => route.FulfillAsync(new RouteFulfillOptions
        {
            Status = 200,
            ContentType = "text/html; charset=utf-8",
            Body = html,
            Headers = new Dictionary<string, string> { ["Content-Security-Policy"] = SharedReportPages.ContentSecurityPolicy },
        }));
        await page.GotoAsync("https://eqlio.example.org/shared");

        Assert.Equal(language, await page.GetAttributeAsync("html", "lang"));
        var result = await page.RunAxe(new AxeRunOptions
        {
            RunOnly = new RunOnlyOptions
            {
                Type = "tag",
                Values = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"],
            },
        });
        foreach (var violation in result.Violations)
        {
            output.WriteLine($"{name}: {violation.Id}: {string.Join(", ", violation.Nodes.Select(n => n.Target?.ToString()))}");
        }

        Assert.Empty(result.Violations);
        Assert.Equal(["https://eqlio.example.org/shared"], requests);

        // Every control shows where the focus is.
        foreach (var selector in new[] { "input", "button" })
        {
            if (await page.Locator(selector).CountAsync() == 0)
            {
                continue;
            }

            await page.Locator(selector).FocusAsync();
            var outline = await page.Locator(selector).EvaluateAsync<string>("e => getComputedStyle(e).outlineStyle + ' ' + getComputedStyle(e).outlineWidth");
            Assert.True(outline.StartsWith("solid", StringComparison.Ordinal) && !outline.EndsWith(" 0px", StringComparison.Ordinal), $"{name}: no focus outline on {selector} ({outline})");
        }

        await page.SetViewportSizeAsync(320, 640);
        var overflow = await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - document.documentElement.clientWidth");
        Assert.True(overflow <= 0, $"{name} scrolls sideways by {overflow} px at 320 px.");
    }
}
