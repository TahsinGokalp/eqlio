using Eqlio.Core.Data;
using Eqlio.Core.Evidence;
using Eqlio.Core.Flows;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Scripted user flows with a real browser: a sign-in form filled in before a site scan, a three-step form checked at
/// each step, and a step that fails. Secret values must reach the form and nothing else.
/// </summary>
[Collection(CrawlCollection.Name)]
public sealed class FlowScanTests(CrawlFixture fixture, FlowSiteFixture sites, ITestOutputHelper output) : IClassFixture<FlowSiteFixture>
{
    private FlowSite Site => sites.Site;

    private static readonly List<FlowStep> SignInSteps =
    [
        new(FlowAction.Goto, Url: "/login"),
        new(FlowAction.Fill, new FlowTarget(Label: "Email"), Text: FlowSite.Email),
        new(FlowAction.Fill, new FlowTarget(Label: "Password"), Secret: "password"),
        new(FlowAction.Click, new FlowTarget(Role: "button", Name: "Sign in")),
    ];

    [Fact]
    public async Task The_sign_in_flow_runs_once_and_the_protected_pages_are_scanned_signed_in()
    {
        Site.Reset();
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/"), settings =>
        {
            settings.ExcludePatterns = ["/logout"];
            settings.Viewports = [Core.Projects.ProjectRules.Desktop, Core.Projects.ProjectRules.Mobile];
        });
        await AddFlowAsync(db, scan.ProjectId, UserFlowKind.SignIn, SignInSteps, new() { ["password"] = FlowSite.Password });

        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.True(result.Status == ScanStatus.Completed, $"{result.Status}: {result.Problem?.Message}");
        var pages = result.Pages.ToDictionary(page => page.Url[Site.Origin.Length..]);
        foreach (var path in new[] { "/", "/account", "/account/orders" })
        {
            Assert.True(pages[path].Status == ScanPageStatus.Completed, $"{path}: {pages[path].Status} {pages[path].Error}");
            Assert.Null(pages[path].FinalUrl);
        }

        // The protected page's own problem is found, at both screen sizes, so the session reached every browser context.
        Assert.Contains(result.Issues, issue => issue.PageId == pages["/account/orders"].Id && issue.RuleId == "image-alt");
        Assert.Equal(["desktop", "mobile"], pages["/account/orders"].Viewports);
        Assert.DoesNotContain(result.Pages, page => page.Url.Contains("/login", StringComparison.Ordinal));

        // Signed in once, by the form, for the whole scan.
        Assert.Equal(1, Site.SignInPosts);
        Assert.Equal(1, Site.SignedIn);
        Assert.All(result.FlowSteps!, step => Assert.Equal(FlowStepStatus.Passed, step.Status));
        Assert.Equal(4, result.FlowSteps!.Count);
        Assert.All(result.FlowSteps!, step => Assert.Equal(UserFlowKind.SignIn, step.Flow));

        AssertNoSecretLogged();
        await AssertNoSecretStoredAsync(db, scan.Id);
    }

    [Fact]
    public async Task A_wrong_password_stops_the_scan_at_the_start_page_and_a_tried_sign_in_flow_at_the_session_check()
    {
        Site.Reset();
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await CrawlFixture.QueueScanAsync(db, Site.Url("/"), settings => settings.ExcludePatterns = ["/logout"]);
        var flow = await AddFlowAsync(db, scan.ProjectId, UserFlowKind.SignIn, SignInSteps, new() { ["password"] = "wrong-password" });

        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Failed, result.Status);
        Assert.Equal(ScanProblemCode.SignInRedirected, result.Problem!.Code);
        Assert.Equal(1, Site.SignInPosts);
        Assert.Equal(0, Site.SignedIn);

        // Tried on its own, the flow opens the home address afterwards and says the session was not taken.
        var trial = await QueueFlowScanAsync(db, scan.ProjectId, flow.Id);
        await RunAsync(db, trial);

        var tried = await ReloadAsync(db, trial.Id);
        Assert.Equal(ScanStatus.Failed, tried.Status);
        Assert.Equal(ScanProblemCode.FlowStepFailed, tried.Problem!.Code);
        Assert.Equal("5", tried.Problem.Args!["step"]);
        Assert.Equal(FlowAction.Verify, tried.Problem.Args["action"]);
        var verify = tried.FlowSteps![^1];
        Assert.Equal(FlowAction.Verify, verify.Action);
        Assert.Equal(FlowStepStatus.Failed, verify.Status);
        Assert.Equal(ScanProblemCode.SignInRedirected, verify.Problem!.Code);
        Assert.Empty(tried.Pages);
    }

    [Fact]
    public async Task Each_scan_step_of_a_three_step_form_is_a_page_state_with_its_own_results()
    {
        Site.Reset();
        await using var db = await fixture.NewDatabaseAsync();
        var project = await CrawlFixture.QueueScanAsync(db, Site.Url("/"));
        var flow = await AddFlowAsync(db, project.ProjectId, UserFlowKind.Journey,
        [
            new(FlowAction.Goto, Url: "/apply"),
            new(FlowAction.Fill, new FlowTarget(Label: "Name"), Text: "Ada"),
            new(FlowAction.Scan, State: "Step 1"),
            new(FlowAction.Click, new FlowTarget(Role: "button", Name: "Next")),
            new(FlowAction.Select, new FlowTarget(Label: "Plan"), Option: "Pro"),
            new(FlowAction.Scan, State: "Step 2 — plan"),
            new(FlowAction.Click, new FlowTarget(Css: "#next2")),
            new(FlowAction.Click, new FlowTarget(Role: "button", Name: "Send")),
            new(FlowAction.Wait, new FlowTarget(Role: "alert")),
            new(FlowAction.Scan, State: "Step 3 — error shown"),
        ], []);

        var scan = await QueueFlowScanAsync(db, project.ProjectId, flow.Id);
        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.True(result.Status == ScanStatus.Completed, $"{result.Status}: {result.Problem?.Message}");
        Assert.Equal(ScanMode.Flow, result.Mode);
        Assert.Equal(10, result.FlowSteps!.Count);
        Assert.All(result.FlowSteps!, step => Assert.Equal(FlowStepStatus.Passed, step.Status));

        var states = result.Pages.OrderBy(page => page.Sequence).ToList();
        Assert.Equal(["Step 1", "Step 2 — plan", "Step 3 — error shown"], states.Select(page => page.State));
        Assert.All(states, page => Assert.Equal(ScanPageStatus.Completed, page.Status));
        Assert.Equal(Site.Url("/apply#state=Step%201"), states[0].Url);
        Assert.All(states, page => Assert.StartsWith(Site.Url("/apply#state="), page.Url));

        // Each state is checked as it was: the unlabelled field only in the first, the image in the second, the faint
        // error message in the third.
        HashSet<string> Rules(ScanPage page) => [.. result.Issues.Where(issue => issue.PageId == page.Id && issue.Kind == ScanIssueKind.Violation).Select(issue => issue.RuleId)];
        Assert.Contains("label", Rules(states[0]));
        Assert.DoesNotContain("image-alt", Rules(states[0]));
        Assert.Contains("image-alt", Rules(states[1]));
        Assert.DoesNotContain("label", Rules(states[1]));
        Assert.Contains("color-contrast", Rules(states[2]));
        Assert.DoesNotContain("image-alt", Rules(states[2]));
        Assert.DoesNotContain("color-contrast", Rules(states[0]));
        Assert.Equal(Site.Url("/apply"), states[0].FinalUrl);

        // A second run of the journey is compared with the first, state by state.
        var again = await QueueFlowScanAsync(db, project.ProjectId, flow.Id);
        await RunAsync(db, again);
        var second = await ReloadAsync(db, again.Id);
        Assert.Equal(ScanStatus.Completed, second.Status);
        Assert.Equal(scan.Id, second.ComparedScanId);
        Assert.Equal(3, second.ComparedPageCount);
    }

    [Fact]
    public async Task A_failed_step_stops_the_scan_with_the_step_the_reason_and_a_masked_screenshot()
    {
        Site.Reset();
        await using var db = await fixture.NewDatabaseAsync();
        var project = await CrawlFixture.QueueScanAsync(db, Site.Url("/"));
        var flow = await AddFlowAsync(db, project.ProjectId, UserFlowKind.Journey,
        [
            new(FlowAction.Goto, Url: "/pin"),
            new(FlowAction.Fill, new FlowTarget(Label: "PIN"), Secret: "pin"),
            new(FlowAction.Fill, new FlowTarget(Label: "Password"), Secret: "password"),
            new(FlowAction.Click, new FlowTarget(Role: "button", Name: "Continue")),
            new(FlowAction.Scan, State: "Done"),
        ], new() { ["pin"] = FlowSite.Pin, ["password"] = FlowSite.Password });

        var scan = await QueueFlowScanAsync(db, project.ProjectId, flow.Id);
        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Failed, result.Status);
        Assert.Equal(ScanProblemCode.FlowStepFailed, result.Problem!.Code);
        Assert.Equal("4", result.Problem.Args!["step"]);
        Assert.Equal(FlowAction.Click, result.Problem.Args["action"]);

        var steps = result.FlowSteps!;
        Assert.Equal([FlowStepStatus.Passed, FlowStepStatus.Passed, FlowStepStatus.Passed, FlowStepStatus.Failed, FlowStepStatus.NotRun], steps.Select(step => step.Status));
        var failed = steps[3];
        Assert.Equal(ScanProblemCode.FlowElementNotFound, failed.Problem!.Code);
        Assert.Equal("button \"Continue\"", failed.Problem.Args!["target"]);
        Assert.Equal("button \"Continue\"", failed.Description);
        Assert.Equal(Site.Url("/pin"), failed.Url);
        Assert.Empty(result.Pages);

        // The screenshot shows the page, with the field holding the PIN and the password field covered.
        Assert.NotNull(failed.ScreenshotPath);
        Assert.Equal(EvidenceStore.FlowPathFor(scan.Id, 3), failed.ScreenshotPath);
        var image = await File.ReadAllBytesAsync(fixture.Evidence.Resolve(failed.ScreenshotPath)!);
        var pixels = await ReadPixelsAsync(image, [(190, 205), (190, 305), (600, 400), (45, 205)]);
        Assert.True(IsDark(pixels[0]), $"The PIN field is not masked: {pixels[0]}");
        Assert.True(IsDark(pixels[1]), $"The password field is not masked: {pixels[1]}");
        Assert.True(IsLight(pixels[2]), $"The page around the fields is not shown: {pixels[2]}");

        AssertNoSecretLogged();
        await AssertNoSecretStoredAsync(db, scan.Id);
    }

    [Fact]
    public async Task A_secret_is_never_typed_into_another_site()
    {
        Site.Reset();
        await using var db = await fixture.NewDatabaseAsync();
        var project = await CrawlFixture.QueueScanAsync(db, Site.Url("/"));
        var flow = await AddFlowAsync(db, project.ProjectId, UserFlowKind.Journey,
        [
            new(FlowAction.Goto, Url: "/pin"),
            new(FlowAction.Fill, new FlowTarget(Label: "PIN"), Secret: "pin"),
            new(FlowAction.Scan, State: "Typed"),
        ], new() { ["pin"] = FlowSite.Pin }, secretsOrigin: "https://elsewhere.example.org");

        var scan = await QueueFlowScanAsync(db, project.ProjectId, flow.Id);
        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Failed, result.Status);
        var failed = result.FlowSteps![1];
        Assert.Equal(FlowStepStatus.Failed, failed.Status);
        Assert.Equal(ScanProblemCode.FlowSecretOrigin, failed.Problem!.Code);
    }

    [Fact]
    public async Task A_step_to_an_internal_address_is_refused()
    {
        Site.Reset();
        await using var db = await fixture.NewDatabaseAsync();
        var project = await CrawlFixture.QueueScanAsync(db, Site.Url("/"));
        var flow = await AddFlowAsync(db, project.ProjectId, UserFlowKind.Journey,
        [
            new(FlowAction.Goto, Url: "/apply"),
            new(FlowAction.Goto, Url: "http://10.0.0.1/admin"),
            new(FlowAction.Scan, State: "Internal"),
        ], []);

        var scan = await QueueFlowScanAsync(db, project.ProjectId, flow.Id);
        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Failed, result.Status);
        Assert.Equal(ScanProblemCode.PrivateAddress, result.FlowSteps![1].Problem!.Code);
        Assert.Empty(result.Pages);
    }

    private async Task<UserFlow> AddFlowAsync(
        EqlioDbContext db, Guid projectId, UserFlowKind kind, List<FlowStep> steps, Dictionary<string, string> secrets, string? secretsOrigin = null)
    {
        var flow = new UserFlow
        {
            Id = Guid.CreateVersion7(),
            ProjectId = projectId,
            Name = kind == UserFlowKind.SignIn ? "Sign in" : "Journey",
            Kind = kind,
            Steps = steps,
            SecretNames = [.. secrets.Keys],
            SecretsCipher = secrets.Count > 0 ? sites.Secrets.Protect(new FlowSecrets { Values = secrets }) : null,
            SecretsOrigin = secrets.Count > 0 ? secretsOrigin ?? Site.Origin : null,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        db.UserFlows.Add(flow);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return flow;
    }

    private static async Task<Scan> QueueFlowScanAsync(EqlioDbContext db, Guid projectId, Guid flowId)
    {
        var project = await db.Projects.AsNoTracking().FirstAsync(p => p.Id == projectId);
        var scan = new Scan
        {
            Id = Guid.CreateVersion7(),
            ProjectId = projectId,
            Url = project.BaseUrl,
            Mode = ScanMode.Flow,
            FlowId = flowId,
            FlowName = "Journey",
            Settings = project.Settings.Copy(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Scans.Add(scan);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return scan;
    }

    private Task RunAsync(EqlioDbContext db, Scan scan) =>
        new ScanRunner(db, Site.Scanner, fixture.Evidence, Site.Logger<ScanRunner>(output), alerts: null, secrets: sites.Secrets)
            .RunAsync(scan.Id, CancellationToken.None);

    private void AssertNoSecretLogged()
    {
        foreach (var line in Site.Logs)
        {
            foreach (var secret in FlowSite.Secrets)
            {
                Assert.False(line.Contains(secret, StringComparison.Ordinal), $"A log line holds a secret: {line}");
            }
        }
    }

    /// <summary>Every row of the scan and of the flows, as the database holds them, is free of the secret values.</summary>
    private static async Task AssertNoSecretStoredAsync(EqlioDbContext db, Guid scanId)
    {
        var rows = await db.Database.SqlQueryRaw<string>(
            """
            SELECT row_to_json(s)::text AS "Value" FROM "Scans" s WHERE s."Id" = {0}
            UNION ALL SELECT row_to_json(p)::text FROM "ScanPages" p WHERE p."ScanId" = {0}
            UNION ALL SELECT row_to_json(i)::text FROM "ScanIssues" i WHERE i."ScanId" = {0}
            UNION ALL SELECT row_to_json(f)::text FROM "UserFlows" f
            """,
            scanId).ToListAsync();
        Assert.NotEmpty(rows);
        foreach (var row in rows)
        {
            foreach (var secret in FlowSite.Secrets)
            {
                Assert.False(row.Contains(secret, StringComparison.Ordinal), $"A stored row holds a secret: {row}");
            }
        }
    }

    private static async Task<Scan> ReloadAsync(EqlioDbContext db, Guid id)
    {
        db.ChangeTracker.Clear();
        return await db.Scans.AsNoTracking().Include(s => s.Pages).Include(s => s.Issues).FirstAsync(s => s.Id == id);
    }

    /// <summary>Decodes the WebP screenshot in a browser and reads the colour at each point.</summary>
    private static async Task<IReadOnlyList<(int R, int G, int B)>> ReadPixelsAsync(byte[] webp, (int X, int Y)[] points)
    {
        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var page = await browser.NewPageAsync();
        var values = await page.EvaluateAsync<int[][]>(
            """
            async ([data, points]) => {
              const image = new Image();
              image.src = 'data:image/webp;base64,' + data;
              await image.decode();
              const canvas = document.createElement('canvas');
              canvas.width = image.width; canvas.height = image.height;
              const context = canvas.getContext('2d');
              context.drawImage(image, 0, 0);
              return points.map(([x, y]) => Array.from(context.getImageData(x, y, 1, 1).data.slice(0, 3)));
            }
            """,
            new object[] { Convert.ToBase64String(webp), points.Select(point => new[] { point.X, point.Y }).ToArray() });
        return [.. values.Select(value => (value[0], value[1], value[2]))];
    }

    private static bool IsDark((int R, int G, int B) pixel) => pixel.R < 40 && pixel.G < 40 && pixel.B < 40;

    private static bool IsLight((int R, int G, int B) pixel) => pixel.R > 215 && pixel.G > 215 && pixel.B > 215;
}
