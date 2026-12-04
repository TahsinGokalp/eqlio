using System.Collections.Concurrent;
using Eqlio.Core.Network;
using Eqlio.Core.Projects;
using Eqlio.Scanner;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// A site on <c>127.0.0.1</c> for user flows: an account area behind a sign-in form, a three-step form on one address,
/// and a page that asks for a PIN, for a step that fails.
/// </summary>
public sealed class FlowSite : IAsyncLifetime
{
    public const string Email = "tester@example.org";
    public const string Password = "flow-secret-6b2d";
    public const string Pin = "pin-secret-93a1";
    public const string SessionCookie = "sid";

    /// <summary>Every secret value, to look for where none may appear.</summary>
    public static readonly IReadOnlyList<string> Secrets = [Password, Pin];

    private readonly ConcurrentDictionary<string, bool> _sessions = new();
    private WebApplication _site = null!;

    public FlowSite()
    {
        Scanner = new PageScanner(new ScanTargetPolicy(["127.0.0.1"]), new ScannerOptions(), new CollectingLogger<PageScanner>(Logs));
    }

    public PageScanner Scanner { get; }

    /// <summary>Every message the scanner and the scans logged, at every level.</summary>
    public ConcurrentQueue<string> Logs { get; } = new();

    /// <summary>Times the sign-in form was sent, and with the right password.</summary>
    public int SignInPosts;

    public int SignedIn;

    /// <summary>Paths answered signed in.</summary>
    public ConcurrentQueue<string> Granted { get; } = new();

    public string Origin { get; private set; } = string.Empty;

    public string Url(string path) => Origin + path;

    public ILogger<T> Logger<T>(ITestOutputHelper output) => new CollectingLogger<T>(Logs, new TestOutputLogger<T>(output));

    public void Reset()
    {
        SignInPosts = 0;
        SignedIn = 0;
        Granted.Clear();
        _sessions.Clear();
    }

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        _site = builder.Build();
        Map();
        await _site.StartAsync();
        Origin = _site.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First().TrimEnd('/');
    }

    public async Task DisposeAsync()
    {
        await Scanner.DisposeAsync();
        await _site.DisposeAsync();
    }

    private void Map()
    {
        // The home page and the account area need the session the sign-in form gives.
        _site.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value ?? "/";
            var open = path is "/login" or "/apply" or "/pin" or "/robots.txt" or "/pixel.png" or "/favicon.ico";
            if (!open)
            {
                if (context.Request.Cookies[SessionCookie] is not { } sid || !_sessions.ContainsKey(sid))
                {
                    context.Response.Redirect("/login");
                    return;
                }

                Granted.Enqueue(path);
            }

            await next(context);
        });

        _site.MapGet("/robots.txt", () => Results.Text("User-agent: *\nAllow: /\n"));
        _site.MapGet("/pixel.png", () => Results.Bytes(Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII="), "image/png"));
        _site.MapGet("/login", () => Page("Sign in", SignInForm(error: false)));
        _site.MapPost("/login", async (HttpContext context) =>
        {
            Interlocked.Increment(ref SignInPosts);
            var form = await context.Request.ReadFormAsync();
            if (form["email"] == Email && form["password"] == Password)
            {
                Interlocked.Increment(ref SignedIn);
                var sid = Guid.NewGuid().ToString("N");
                _sessions[sid] = true;
                context.Response.Cookies.Append(SessionCookie, sid, new CookieOptions { HttpOnly = true, Path = "/" });
                return Results.Redirect("/");
            }

            return Page("Sign in", SignInForm(error: true));
        });
        _site.MapGet("/", () => Page("Home", """<a href="/account">Account</a> <a href="/account/orders">Orders</a> <a href="/logout">Sign out</a>"""));
        _site.MapGet("/account", () => Page("Account", """<p>Signed in.</p> <a href="/account/orders">Orders</a>"""));
        _site.MapGet("/account/orders", () => Page("Orders", """<img src="/pixel.png"> <p>No orders yet.</p>"""));
        _site.MapGet("/logout", (HttpContext context) =>
        {
            _sessions.Clear();
            return Results.Redirect("/login");
        });

        // Three steps on one address; each step's section has a problem of its own.
        _site.MapGet("/apply", () => Page("Apply", """
            <section id="s1">
              <label for="name">Name</label> <input id="name">
              <input id="nickname">
              <button type="button" id="next1">Next</button>
            </section>
            <section id="s2" hidden>
              <label for="plan">Plan</label>
              <select id="plan"><option value="basic">Basic</option><option value="pro">Pro</option></select>
              <img src="/pixel.png" width="20" height="20">
              <button type="button" id="next2">Next</button>
            </section>
            <section id="s3" hidden>
              <label><input type="checkbox" id="terms"> I accept the terms</label>
              <button type="button" id="send">Send</button>
              <p id="error" role="alert" hidden style="color:#bbbbbb;background:#ffffff">Please accept the terms.</p>
            </section>
            <script>
              document.getElementById('next1').onclick = () => { s1.hidden = true; s2.hidden = false; };
              document.getElementById('next2').onclick = () => { s2.hidden = true; s3.hidden = false; };
              document.getElementById('send').onclick = () => { if (!terms.checked) error.hidden = false; };
            </script>
            """));

        // A PIN and a password typed in, at known places, and no button to go on with.
        _site.MapGet("/pin", () => Page("PIN", """
            <div style="position:absolute;left:40px;top:160px">
              <label for="pin">PIN</label>
              <input id="pin" type="text" style="display:block;width:300px;height:40px;font-size:24px;background:#ffffff;color:#000000;border:1px solid #767676">
            </div>
            <div style="position:absolute;left:40px;top:260px">
              <label for="pw">Password</label>
              <input id="pw" type="password" style="display:block;width:300px;height:40px;font-size:24px;background:#ffffff;color:#000000;border:1px solid #767676">
            </div>
            """));
    }

    private static string SignInForm(bool error) =>
        (error ? """<p role="alert">Wrong e-mail address or password.</p>""" : string.Empty) + """
        <form method="post" action="/login">
          <label for="email">Email</label> <input id="email" name="email" type="email">
          <label for="password">Password</label> <input id="password" name="password" type="password">
          <button type="submit">Sign in</button>
        </form>
        """;

    private static IResult Page(string title, string body) => Results.Content(
        $"""<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{title}</title></head><body style="margin:0;background:#ffffff"><main><h1>{title}</h1>{body}</main></body></html>""",
        "text/html; charset=utf-8");
}

/// <summary>The flow site with a key ring of its own, for <see cref="FlowScanTests"/>.</summary>
public sealed class FlowSiteFixture : IAsyncLifetime
{
    private readonly string _keys = Path.Combine(Path.GetTempPath(), "eqlio-flow-keys-" + Guid.NewGuid().ToString("N"));

    public FlowSiteFixture()
    {
        Secrets = new SiteCredentialProtector(_keys);
    }

    public FlowSite Site { get; } = new();

    public SiteCredentialProtector Secrets { get; }

    public Task InitializeAsync() => Site.InitializeAsync();

    public async Task DisposeAsync()
    {
        await Site.DisposeAsync();
        if (Directory.Exists(_keys))
        {
            Directory.Delete(_keys, recursive: true);
        }
    }
}
