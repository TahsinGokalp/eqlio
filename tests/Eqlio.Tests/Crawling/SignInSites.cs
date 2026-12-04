using System.Collections.Concurrent;
using System.Text;
using Eqlio.Core.Network;
using Eqlio.Scanner;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Eqlio.Tests.Crawling;

/// <summary>How <see cref="SignInSites"/>' protected site wants its visitors to sign in.</summary>
public enum SignInMode
{
    /// <summary>HTTP basic authentication: <c>401</c> with a challenge without it.</summary>
    Basic,

    /// <summary>Two headers, <c>Authorization: Bearer …</c> and <c>X-Api-Key</c>: <c>403</c> without them.</summary>
    Headers,

    /// <summary>A session cookie: a redirect to the sign-in page without it.</summary>
    Cookie,

    /// <summary>All three at once: basic authentication, the headers and the cookie; <c>401</c> with a challenge without them.</summary>
    All,
}

/// <summary>
/// A site that needs signing in, on <c>127.0.0.1</c>, and another site on <c>127.0.0.2</c> that its pages load
/// images, scripts and data from and redirect to. The other site records the headers of every request it gets, so a
/// test can tell whether any sign-in detail reached it.
/// </summary>
public sealed class SignInSites : IAsyncLifetime
{
    public const string UserName = "scanner";
    public const string Password = "basic-secret-7c1e";
    public const string Token = "bearer-secret-52ad";
    public const string ApiKey = "key-secret-9f03";
    public const string SessionCookie = "session";
    public const string SessionValue = "cookie-secret-e4b8";

    /// <summary>Every secret value, to look for where none may appear.</summary>
    public static readonly IReadOnlyList<string> Secrets = [Password, Token, ApiKey, SessionValue];

    private WebApplication _site = null!;
    private WebApplication _other = null!;

    public SignInSites()
    {
        Scanner = new PageScanner(new ScanTargetPolicy(["127.0.0.1", "127.0.0.2"]), new ScannerOptions(), new CollectingLogger<PageScanner>(Logs));
    }

    /// <summary>Allows both loopback addresses the sites listen on, and nothing else that is internal.</summary>
    public PageScanner Scanner { get; }

    /// <summary>Every message the scanner and the scans logged, at every level.</summary>
    public ConcurrentQueue<string> Logs { get; } = new();

    /// <summary>The protected site, for example <c>http://127.0.0.1:41234</c>.</summary>
    public string Origin { get; private set; } = string.Empty;

    /// <summary>The other site, for example <c>http://127.0.0.2:41235</c>.</summary>
    public string OtherOrigin { get; private set; } = string.Empty;

    public SignInMode Mode { get; set; }

    /// <summary>Set by visiting <c>/sign-out</c>: every request is refused afterwards.</summary>
    public bool SignedOut { get; set; }

    /// <summary>Paths the protected site answered as signed in.</summary>
    public ConcurrentQueue<string> Granted { get; } = new();

    /// <summary>Paths the protected site refused.</summary>
    public ConcurrentQueue<string> Refused { get; } = new();

    /// <summary>Every request the other site got: its path and all of its headers.</summary>
    public ConcurrentQueue<(string Path, string Headers)> OtherRequests { get; } = new();

    public string Url(string path) => Origin + path;

    public SignInSites Reset(SignInMode mode)
    {
        Mode = mode;
        SignedOut = false;
        Granted.Clear();
        Refused.Clear();
        OtherRequests.Clear();
        return this;
    }

    public async Task InitializeAsync()
    {
        _other = Build("http://127.0.0.2:0");
        MapOther();
        await _other.StartAsync();
        OtherOrigin = Address(_other);

        _site = Build("http://127.0.0.1:0");
        MapSite();
        await _site.StartAsync();
        Origin = Address(_site);
    }

    public async Task DisposeAsync()
    {
        await Scanner.DisposeAsync();
        await _site.DisposeAsync();
        await _other.DisposeAsync();
    }

    private static WebApplication Build(string url)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls(url);
        builder.Logging.ClearProviders();
        return builder.Build();
    }

    private static string Address(WebApplication app) =>
        app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First().TrimEnd('/');

    private bool IsSignedIn(HttpRequest request)
    {
        if (SignedOut)
        {
            return false;
        }

        var basic = request.Headers.Authorization.ToString() == "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{UserName}:{Password}"));
        var cookie = request.Cookies[SessionCookie] == SessionValue;
        return Mode switch
        {
            SignInMode.Basic => basic,
            SignInMode.Headers => request.Headers.Authorization.ToString() == $"Bearer {Token}" && request.Headers["X-Api-Key"].ToString() == ApiKey,
            SignInMode.Cookie => cookie,
            // Basic authentication takes the Authorization header, so the token comes in a header of its own.
            _ => basic && cookie && request.Headers["X-Api-Key"].ToString() == ApiKey && request.Headers["X-Token"].ToString() == Token,
        };
    }

    private void MapSite()
    {
        // Everything but the sign-in page and robots.txt needs signing in.
        _site.Use(async (context, next) =>
        {
            var path = context.Request.Path + context.Request.QueryString;
            if (context.Request.Path == "/login" || context.Request.Path == "/robots.txt")
            {
                await next(context);
                return;
            }

            if (IsSignedIn(context.Request))
            {
                Granted.Enqueue(path);
                await next(context);
                return;
            }

            Refused.Enqueue(path);
            switch (Mode)
            {
                case SignInMode.Basic or SignInMode.All:
                    context.Response.StatusCode = 401;
                    context.Response.Headers.WWWAuthenticate = "Basic realm=\"test\"";
                    await context.Response.WriteAsync("Sign in first.");
                    break;
                case SignInMode.Headers:
                    context.Response.StatusCode = 403;
                    await context.Response.WriteAsync("Forbidden.");
                    break;
                default:
                    context.Response.Redirect("/login?next=" + Uri.EscapeDataString(path));
                    break;
            }
        });

        _site.MapGet("/robots.txt", () => Results.Text($"User-agent: *\nAllow: /\n\nSitemap: {Origin}/sitemap.xml\n"));
        _site.MapGet("/sitemap.xml", () => Results.Text(
            $"""<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9"><url><loc>{Origin}/listed</loc></url></urlset>""",
            "application/xml"));

        _site.MapGet("/", () => Page("Home", $"""
            <img src="{OtherOrigin}/pixel.png" alt="Partner logo">
            <script src="{OtherOrigin}/script.js"></script>
            <script>fetch('/api/data'); fetch('{OtherOrigin}/api/data');</script>
            <a href="/a">A</a> <a href="/hop">Hop</a> <a href="/forbidden">Admins only</a> <a href="/out">Partner</a>
            <a href="/login">Sign in</a> <a href="/sign-out">Sign out</a>
            """));
        _site.MapGet("/a", () => Page("A", """<img src="/pixel.png" alt="Dot"> <a href="/a/deep">Deep</a>"""));
        _site.MapGet("/a/deep", () => Page("Deep", "Bottom."));
        _site.MapGet("/b", () => Page("B", "B."));
        _site.MapGet("/listed", () => Page("Listed", "From the sitemap."));
        _site.MapGet("/hop", () => Results.Redirect("/b"));
        _site.MapGet("/out", () => Results.Redirect(OtherOrigin + "/landing"));
        // Closed to this user even while signed in.
        _site.MapGet("/forbidden", () => Results.Text("Only for administrators.", statusCode: 403));
        _site.MapGet("/sign-out", () =>
        {
            SignedOut = true;
            return Results.Redirect("/login");
        });
        _site.MapGet("/login", () => Page("Sign in", """
            <form method="post"><label>User <input name="user"></label> <label>Password <input type="password" name="password"></label> <button>Sign in</button></form>
            """));
        _site.MapGet("/api/data", () => Results.Json(new { ok = true }));
        _site.MapGet("/pixel.png", Pixel);
    }

    private void MapOther()
    {
        _other.Use(async (context, next) =>
        {
            var headers = string.Join("\n", context.Request.Headers.Select(header => $"{header.Key}: {header.Value}"));
            OtherRequests.Enqueue((context.Request.Path.ToString(), headers));
            context.Response.Headers.AccessControlAllowOrigin = "*";
            await next(context);
        });

        _other.MapGet("/pixel.png", Pixel);
        _other.MapGet("/script.js", () => Results.Text("window.partner = true;", "text/javascript"));
        _other.MapGet("/api/data", () => Results.Json(new { ok = true }));
        _other.MapGet("/landing", () => Page("Partner", "Elsewhere."));
    }

    private static IResult Pixel() => Results.Bytes(Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII="), "image/png");

    private static IResult Page(string title, string body) => Results.Content(
        $"""<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{title}</title></head><body><main><h1>{title}</h1>{body}</main></body></html>""",
        "text/html; charset=utf-8");
}

/// <summary>Keeps every log message, at every level, and passes it on.</summary>
public sealed class CollectingLogger<T>(ConcurrentQueue<string> logs, ILogger<T>? inner = null) : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        logs.Enqueue($"{formatter(state, exception)} {exception}");
        inner?.Log(logLevel, eventId, state, exception, formatter);
    }
}
