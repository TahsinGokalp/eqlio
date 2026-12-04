using System.Collections.Concurrent;
using Eqlio.Core.Ai;
using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Scanner;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Whole scans of a site that needs signing in, with a real browser: by basic authentication, by headers and by a
/// cookie. The sign-in details must reach the site and nothing else.
/// </summary>
[Collection(CrawlCollection.Name)]
public sealed class SignInScanTests(CrawlFixture fixture, SignInSitesFixture sites, ITestOutputHelper output)
    : IClassFixture<SignInSitesFixture>
{
    private SignInSites Sites => sites.Sites;

    public static TheoryData<SignInMode> Modes => [SignInMode.Basic, SignInMode.Headers, SignInMode.Cookie, SignInMode.All];

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_protected_site_is_scanned_and_the_sign_in_details_reach_no_other_site(SignInMode mode)
    {
        Sites.Reset(mode);
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await QueueAsync(db, Credentials(mode), signInPattern: "/login*", settings =>
        {
            settings.MaxDepth = 3;
            settings.ExcludePatterns = ["/*sign-out*"];
        });

        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        var pages = result.Pages.ToDictionary(page => page.Url[Sites.Origin.Length..]);

        // Pages found by links, through a redirect on the site and in the sitemap (read signed in) are checked.
        foreach (var path in new[] { "/", "/a", "/a/deep", "/hop", "/listed" })
        {
            Assert.True(pages[path].Status == ScanPageStatus.Completed, $"{path}: {pages[path].Status} {pages[path].Error}");
        }

        Assert.Equal("Home", result.PageTitle);
        Assert.Equal(Sites.Url("/b"), pages["/hop"].FinalUrl);

        // A page closed to this user fails on its own; the session is fine, so the scan goes on.
        Assert.Equal(ScanPageStatus.Failed, pages["/forbidden"].Status);
        Assert.Equal(403, pages["/forbidden"].HttpStatus);

        // The sign-in page is left out, not scanned as a result.
        Assert.Equal(ScanPageStatus.Skipped, pages["/login"].Status);
        Assert.Equal(ScanPageReason.SignInPage, pages["/login"].Reason);
        Assert.Equal(ScanProblemCode.SignInPage, pages["/login"].Problem!.Code);
        Assert.DoesNotContain(result.Issues, issue => issue.PageId == pages["/login"].Id);

        // The redirect to the other site is not followed into the scan.
        Assert.Equal(ScanPageReason.OffSite, pages["/out"].Reason);

        // The site saw the details on every request, the page's own data request included. (The browser sends basic
        // authentication when the site asks for it, so a first request may be refused and asked again.)
        Assert.All(Sites.Refused, path => Assert.Contains(path, Sites.Granted));
        Assert.Contains("/api/data", Sites.Granted);
        Assert.Contains("/pixel.png", Sites.Granted);
        Assert.Contains("/sitemap.xml", Sites.Granted);

        // The other site got the image, the script, the data request and the redirected page, without any of them.
        var other = Sites.OtherRequests.ToList();
        Assert.Contains(other, request => request.Path == "/pixel.png");
        Assert.Contains(other, request => request.Path == "/script.js");
        Assert.Contains(other, request => request.Path == "/api/data");
        Assert.Contains(other, request => request.Path == "/landing");
        foreach (var (path, headers) in other)
        {
            Assert.DoesNotContain("Authorization", headers, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("X-Api-Key", headers, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("X-Token", headers, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(SignInSites.SessionCookie + "=", headers, StringComparison.Ordinal);
            foreach (var secret in SignInSites.Secrets)
            {
                Assert.False(headers.Contains(secret, StringComparison.Ordinal), $"{path} got a secret");
            }
        }

        AssertNoSecretLogged();
        await AssertNoSecretStoredAsync(db, scan.Id);
    }

    [Fact]
    public async Task Both_screen_sizes_are_checked_signed_in()
    {
        Sites.Reset(SignInMode.Headers);
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await QueueAsync(db, Credentials(SignInMode.Headers), signInPattern: null, settings =>
        {
            settings.Viewports = [ProjectRules.Desktop, ProjectRules.Mobile];
            settings.FollowLinks = false;
            settings.UseSitemap = false;
        });

        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Completed, result.Status);
        var start = Assert.Single(result.Pages);
        Assert.Equal([ProjectRules.Desktop, ProjectRules.Mobile], start.Viewports);
        Assert.Null(start.ViewportProblems);
    }

    [Fact]
    public async Task A_sign_out_link_ends_the_session_and_the_scan_stops_with_the_reason()
    {
        Sites.Reset(SignInMode.Cookie);
        await using var db = await fixture.NewDatabaseAsync();

        // No sign-in pattern: the sign-in page is recognised as a redirect to a page that asks for a password.
        var scan = await QueueAsync(db, Credentials(SignInMode.Cookie), signInPattern: null, settings =>
        {
            settings.UseSitemap = false;
            settings.Concurrency = 1;
        });

        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Interrupted, result.Status);
        Assert.Equal(ScanProblemCode.SessionLostRedirect, result.Problem!.Code);
        Assert.Equal(Sites.Url("/sign-out"), result.Problem.Args!["url"]);
        Assert.Contains("/sign-out", Sites.Granted);
        Assert.StartsWith(Sites.Url("/login"), result.Problem.Args["signInUrl"]);

        // What was checked before keeps its results; the sign-in page is never a result.
        var pages = result.Pages.ToDictionary(page => page.Url[Sites.Origin.Length..]);
        Assert.Equal(ScanPageStatus.Completed, pages["/"].Status);
        Assert.Equal(ScanPageStatus.Completed, pages["/a"].Status);
        Assert.DoesNotContain(result.Pages, page => page.Status == ScanPageStatus.Completed && page.FinalUrl != null && page.FinalUrl.Contains("/login"));
        Assert.DoesNotContain(result.Pages, page => page.Status == ScanPageStatus.Queued || page.Status == ScanPageStatus.Running);

        // The reason was logged, with the addresses but none of the details.
        Assert.Contains(sites.Logs, line => line.Contains("session ended", StringComparison.Ordinal));
        AssertNoSecretLogged();
    }

    [Theory]
    [InlineData(SignInMode.Basic, 401)]
    [InlineData(SignInMode.Headers, 403)]
    public async Task Details_the_site_does_not_accept_fail_the_scan_on_its_start_page(SignInMode mode, int status)
    {
        Sites.Reset(mode);
        await using var db = await fixture.NewDatabaseAsync();
        var wrong = mode == SignInMode.Basic
            ? new SiteCredentials { BasicUserName = SignInSites.UserName, BasicPassword = "wrong" }
            : new SiteCredentials { Headers = [new NamedValue("Authorization", "Bearer wrong"), new NamedValue("X-Api-Key", "wrong")] };
        var scan = await QueueAsync(db, wrong, signInPattern: null);

        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Failed, result.Status);
        Assert.Equal(ScanProblemCode.SignInRejected, result.Problem!.Code);
        Assert.Equal(status.ToString(System.Globalization.CultureInfo.InvariantCulture), result.Problem.Args!["status"]);
        var start = Assert.Single(result.Pages);
        Assert.Equal(ScanPageStatus.Failed, start.Status);
        Assert.All(Sites.Refused, path => Assert.True(path is "/" or "/favicon.ico", path));
        Assert.Empty(Sites.Granted);
        Assert.Contains(sites.Logs, line => line.Contains("did not accept", StringComparison.Ordinal));
        AssertNoSecretLogged();
    }

    [Fact]
    public async Task A_cookie_the_site_does_not_accept_fails_the_scan_with_the_sign_in_page()
    {
        Sites.Reset(SignInMode.Cookie);
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await QueueAsync(db, new SiteCredentials { Cookies = [new NamedValue(SignInSites.SessionCookie, "expired")] }, signInPattern: "/login*");

        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Failed, result.Status);
        Assert.Equal(ScanProblemCode.SignInRedirected, result.Problem!.Code);
        Assert.StartsWith(Sites.Url("/login"), result.Problem.Args!["signInUrl"]);
    }

    [Fact]
    public async Task Details_that_cannot_be_read_fail_the_scan_without_loading_the_site()
    {
        Sites.Reset(SignInMode.Basic);
        await using var db = await fixture.NewDatabaseAsync();
        var scan = await QueueAsync(db, Credentials(SignInMode.Basic), signInPattern: null);

        // Encrypted with a key ring this worker does not have.
        var otherKeys = new SecretProtector(Path.Combine(Path.GetTempPath(), "eqlio-other-keys-" + Guid.NewGuid().ToString("N")));
        var project = await db.Projects.FirstAsync(project => project.Id == scan.ProjectId);
        project.Authentication!.Cipher = otherKeys.Protect(Credentials(SignInMode.Basic).ToJson(), SecretProtector.SiteCredentials);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await RunAsync(db, scan);

        var result = await ReloadAsync(db, scan.Id);
        Assert.Equal(ScanStatus.Failed, result.Status);
        Assert.Equal(ScanProblemCode.CredentialsUnreadable, result.Problem!.Code);
        Assert.Empty(Sites.Granted);
        Assert.Empty(Sites.Refused);
    }

    private static SiteCredentials Credentials(SignInMode mode) => mode switch
    {
        SignInMode.Basic => new SiteCredentials { BasicUserName = SignInSites.UserName, BasicPassword = SignInSites.Password },
        SignInMode.Headers => new SiteCredentials
        {
            Headers = [new NamedValue("Authorization", $"Bearer {SignInSites.Token}"), new NamedValue("X-Api-Key", SignInSites.ApiKey)],
        },
        SignInMode.Cookie => new SiteCredentials { Cookies = [new NamedValue(SignInSites.SessionCookie, SignInSites.SessionValue)] },
        _ => new SiteCredentials
        {
            BasicUserName = SignInSites.UserName,
            BasicPassword = SignInSites.Password,
            Headers = [new NamedValue("X-Token", SignInSites.Token), new NamedValue("X-Api-Key", SignInSites.ApiKey)],
            Cookies = [new NamedValue(SignInSites.SessionCookie, SignInSites.SessionValue)],
        },
    };

    private async Task<Scan> QueueAsync(
        EqlioDbContext db, SiteCredentials credentials, string? signInPattern, Action<ScanSettings>? configure = null)
    {
        var scan = await CrawlFixture.QueueScanAsync(db, Sites.Url("/"), configure);
        var project = await db.Projects.FirstAsync(project => project.Id == scan.ProjectId);
        project.Authentication = new SiteAuthentication
        {
            Cipher = sites.Secrets.Protect(credentials.ToJson(), SecretProtector.SiteCredentials),
            Origin = Sites.Origin,
            HasBasic = credentials.HasBasic,
            HeaderNames = [.. credentials.Headers.Select(header => header.Name)],
            CookieNames = [.. credentials.Cookies.Select(cookie => cookie.Name)],
            SignInPattern = signInPattern,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return scan;
    }

    private Task RunAsync(EqlioDbContext db, Scan scan) =>
        new ScanRunner(db, Sites.Scanner, fixture.Evidence, sites.Logger<ScanRunner>(output), alerts: null, secrets: sites.Secrets)
            .RunAsync(scan.Id, CancellationToken.None);

    private void AssertNoSecretLogged()
    {
        foreach (var line in sites.Logs)
        {
            foreach (var secret in SignInSites.Secrets)
            {
                Assert.False(line.Contains(secret, StringComparison.Ordinal), $"A log line holds a secret: {line}");
            }
        }
    }

    /// <summary>Every text column of the scan's rows, as the database holds them, is free of the secret values.</summary>
    private static async Task AssertNoSecretStoredAsync(EqlioDbContext db, Guid scanId)
    {
        var rows = await db.Database.SqlQueryRaw<string>(
            """
            SELECT row_to_json(s)::text AS "Value" FROM "Scans" s WHERE s."Id" = {0}
            UNION ALL SELECT row_to_json(p)::text FROM "ScanPages" p WHERE p."ScanId" = {0}
            UNION ALL SELECT row_to_json(i)::text FROM "ScanIssues" i WHERE i."ScanId" = {0}
            UNION ALL SELECT row_to_json(j)::text FROM "Projects" j
            """,
            scanId).ToListAsync();
        Assert.NotEmpty(rows);
        foreach (var row in rows)
        {
            foreach (var secret in SignInSites.Secrets.Append(SignInSites.UserName))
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
}

/// <summary>The sign-in sites, a key ring of their own and the log lines of the scans, for <see cref="SignInScanTests"/>.</summary>
public sealed class SignInSitesFixture : IAsyncLifetime
{
    private readonly string _keys = Path.Combine(Path.GetTempPath(), "eqlio-sign-in-keys-" + Guid.NewGuid().ToString("N"));

    public SignInSitesFixture()
    {
        Secrets = new SecretProtector(_keys);
    }

    public SignInSites Sites { get; } = new();

    public SecretProtector Secrets { get; }

    /// <summary>Every message the scanner and the scans logged, at every level.</summary>
    public ConcurrentQueue<string> Logs => Sites.Logs;

    public ILogger<T> Logger<T>(ITestOutputHelper output) => new CollectingLogger<T>(Logs, new TestOutputLogger<T>(output));

    public Task InitializeAsync() => Sites.InitializeAsync();

    public async Task DisposeAsync()
    {
        await Sites.DisposeAsync();
        if (Directory.Exists(_keys))
        {
            Directory.Delete(_keys, recursive: true);
        }
    }
}
