using Eqlio.Core.Ai;
using Eqlio.Scanner.Fixes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>Checking a suggested fix with the same rule in an isolated page, in a real browser.</summary>
[Collection(CrawlCollection.Name)]
public sealed class FixCheckTests(CrawlFixture fixture)
{
    private TestSite Site { get; } = fixture.Site.Reset();

    private async Task<FixCheckResult> CheckAsync(string ruleId, string original, string fix)
    {
        await using var context = await fixture.Scanner.OpenFixCheckContextAsync();
        return await FixCheckPage.CheckAsync(context, ruleId, original, fix, CancellationToken.None);
    }

    [Theory]
    [InlineData("label", "<input type=\"email\" name=\"email\">", "<label>Email <input type=\"email\" name=\"email\"></label>")]
    [InlineData("label", "<input type=\"email\" id=\"e\">", "<label for=\"e\">Email</label><input type=\"email\" id=\"e\">")]
    [InlineData("button-name", "<button class=\"close\"><svg></svg></button>", "<button class=\"close\" aria-label=\"Close\"><svg aria-hidden=\"true\"></svg></button>")]
    [InlineData("html-has-lang", "<html class=\"no-js\">", "<html class=\"no-js\" lang=\"en\">")]
    [InlineData("image-alt", "<img src=\"/logo.png\">", "<img src=\"/logo.png\" alt=\"Example company\">")]
    public async Task A_working_fix_passes_the_rule_the_original_fails(string ruleId, string original, string fix)
    {
        var result = await CheckAsync(ruleId, original, fix);
        Assert.Equal(FixCheckStatus.Passed, result.Status);
        Assert.NotNull(result.EngineVersion);
    }

    [Fact]
    public async Task A_fix_that_still_fails_is_reported_with_the_engine_message()
    {
        var result = await CheckAsync("button-name", "<button></button>", "<button title=\"\"></button>");
        Assert.Equal(FixCheckStatus.Failed, result.Status);
        Assert.Contains("inner text that is visible to screen readers", result.Message!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_fix_the_rule_no_longer_applies_to_is_not_counted_as_passing()
    {
        // The button became a plain text: the rule cannot judge it, so it is not shown as fixed.
        var result = await CheckAsync("button-name", "<button></button>", "<span>Menu</span>");
        Assert.Equal(FixCheckStatus.NotApplicable, result.Status);
    }

    [Fact]
    public async Task An_original_that_passes_on_its_own_cannot_prove_the_fix()
    {
        // The label sits elsewhere on the page, so the element alone already passes.
        var result = await CheckAsync("label", "<input id=\"q\" aria-labelledby=\"search-label\" aria-label=\"Search\">", "<input id=\"q\" aria-label=\"Search\">");
        Assert.Equal(FixCheckStatus.NotReproduced, result.Status);
    }

    [Fact]
    public async Task The_check_page_runs_no_script_of_the_fix_and_reaches_no_network()
    {
        var origin = Site.Origin;
        var fix = $"""
            <button aria-label="Close" onclick="fetch('{origin}/from-click')" onfocus="fetch('{origin}/from-focus')" autofocus>
              <img src="{origin}/image.png" alt="" onerror="fetch('{origin}/from-onerror')">
            </button>
            <script>document.title = 'script ran'; fetch('{origin}/from-script'); new Image().src = '{origin}/from-image';</script>
            <link rel="stylesheet" href="{origin}/style.css">
            <iframe src="{origin}/frame"></iframe>
            <form action="{origin}/form"><input type="image" src="{origin}/input.png" alt="Send"></form>
            <video src="{origin}/video.mp4" poster="{origin}/poster.png"></video>
            <object data="{origin}/object"></object>
            <meta http-equiv="refresh" content="0; url={origin}/refresh">
            <div style="background-image: url({origin}/background.png)">Text</div>
            <a id="js" href="javascript:document.title='link ran';fetch('{origin}/from-link')">Run</a>
            <svg><image href="{origin}/svg.png" onload="document.title='svg ran'"></image></svg>
            """;

        await using var context = await fixture.Scanner.OpenFixCheckContextAsync();
        var result = await FixCheckPage.CheckAsync(context, "button-name", "<button></button>", fix, CancellationToken.None);
        Assert.Equal(FixCheckStatus.Passed, result.Status);

        // The same markup on a fresh page of the same context: no script, handler or link ran.
        var page = await FixCheckPage.OpenAsync(context);
        await FixCheckPage.LoadAsync(page, fix);
        await page.ClickAsync("#js");
        await page.FocusAsync("button");
        await Task.Delay(1500);
        Assert.Equal(string.Empty, await page.TitleAsync());
        Assert.Equal(2, await page.EvaluateAsync<int>("() => 1 + 1"));

        Assert.Empty(Site.Requests);
    }

    [Fact]
    public async Task The_element_lands_in_the_root_the_head_or_the_body()
    {
        await using var context = await fixture.Scanner.OpenFixCheckContextAsync();
        var page = await FixCheckPage.OpenAsync(context);

        await FixCheckPage.LoadAsync(page, "<html lang=\"de\" class=\"js\">");
        Assert.Equal("de", await page.EvaluateAsync<string>("() => document.documentElement.lang"));

        await FixCheckPage.LoadAsync(page, "<title>Start</title><meta http-equiv=\"refresh\" content=\"0\">");
        Assert.Equal("Start", await page.TitleAsync());
        Assert.Null(await page.EvaluateAsync<string?>("() => document.documentElement.getAttribute('lang')"));
        Assert.Equal(1, await page.EvaluateAsync<int>("() => document.querySelectorAll('meta[http-equiv]').length"));

        await FixCheckPage.LoadAsync(page, "<p>Hi</p>");
        Assert.Equal("<p>Hi</p>", await page.EvaluateAsync<string>("() => document.body.innerHTML"));
        Assert.Equal(string.Empty, await page.TitleAsync());
    }

    [Fact]
    public async Task The_worker_records_the_result_on_a_waiting_fix_only()
    {
        await using var db = await fixture.NewDatabaseAsync();
        var provider = new AiProvider { Id = Guid.CreateVersion7(), Name = "Local", Kind = AiProviderKind.OpenAiCompatible, BaseUrl = "http://local.test/v1" };
        db.AiProviders.Add(provider);
        var waiting = NewFix(provider.Id, "<input type=\"text\">", "<input type=\"text\" aria-label=\"Search\">");
        var done = NewFix(provider.Id, "<input type=\"text\">", "<input type=\"text\">");
        done.CheckStatus = FixCheckStatus.NotChecked;
        db.AiFixes.AddRange(waiting, done);
        await db.SaveChangesAsync();

        var checker = new FixChecker(db, fixture.Scanner, TimeProvider.System, NullLogger<FixChecker>.Instance);
        await checker.CheckAsync(waiting.Id, CancellationToken.None);
        await checker.CheckAsync(done.Id, CancellationToken.None);

        var stored = await db.AiFixes.AsNoTracking().OrderBy(f => f.Id).ToListAsync();
        var checkedFix = stored.Single(f => f.Id == waiting.Id);
        Assert.Equal(FixCheckStatus.Passed, checkedFix.CheckStatus);
        Assert.NotNull(checkedFix.CheckedAt);
        Assert.NotNull(checkedFix.CheckEngineVersion);
        Assert.Equal(FixCheckStatus.NotChecked, stored.Single(f => f.Id == done.Id).CheckStatus);
    }

    private static AiFix NewFix(Guid providerId, string original, string fix) => new()
    {
        Id = Guid.CreateVersion7(),
        RuleId = "label",
        ElementSignature = new string('a', 64),
        Language = "en",
        ProviderId = providerId,
        Model = "small-model",
        PromptVersion = FixPrompt.Version,
        OriginalHtml = original,
        FixedHtml = fix,
        Rationale = "Added a label.",
        CreatedAt = DateTimeOffset.UtcNow,
    };
}
