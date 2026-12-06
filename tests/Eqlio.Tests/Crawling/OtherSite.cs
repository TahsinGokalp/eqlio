using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Another site on the loopback interface (another port, so another origin): a page that works, one that limits
/// requests (429), one that turns bots away (403) and a missing one. It records every request.
/// </summary>
public sealed class OtherSite : IAsyncDisposable
{
    private readonly WebApplication _app;

    private OtherSite(WebApplication app)
    {
        _app = app;
    }

    public string Origin { get; private set; } = string.Empty;

    /// <summary>Method and path of every request, in order.</summary>
    public ConcurrentQueue<string> Requests { get; } = new();

    public static async Task<OtherSite> StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        var app = builder.Build();
        var site = new OtherSite(app);
        app.Use(async (context, next) =>
        {
            site.Requests.Enqueue($"{context.Request.Method} {context.Request.Path}");
            await next(context);
        });
        app.MapMethods("/ok", ["GET", "HEAD"], () => Results.Content("<!doctype html><title>OK</title><p id=\"x\">OK</p>", "text/html"));
        app.MapMethods("/busy", ["GET", "HEAD"], () => Results.StatusCode(StatusCodes.Status429TooManyRequests));
        app.MapMethods("/bots", ["GET", "HEAD"], () => Results.StatusCode(StatusCodes.Status403Forbidden));
        await app.StartAsync();
        site.Origin = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First().TrimEnd('/');
        return site;
    }

    public int RequestsTo(string path) => Requests.Count(request => request.EndsWith(" " + path, StringComparison.Ordinal));

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();
}
