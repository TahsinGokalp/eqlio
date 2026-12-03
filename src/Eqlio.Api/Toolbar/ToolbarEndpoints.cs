using Microsoft.Net.Http.Headers;

namespace Eqlio.Api.Toolbar;

public static class ToolbarEndpoints
{
    /// <summary>A versioned address never changes its content, so it can be cached for good.</summary>
    private const string ImmutableCache = "public, max-age=31536000, immutable";

    /// <summary>The unversioned address follows upgrades, so caches check it again after an hour.</summary>
    private const string ShortCache = "public, max-age=3600";

    /// <summary>
    /// The script for other sites: no session, no cookies, readable from any origin (so the
    /// browser can check its integrity value) and served as JavaScript.
    /// </summary>
    public static void MapToolbarScript(this IEndpointRouteBuilder app)
    {
        app.MapMethods($"/toolbar/{ToolbarScript.FileName}", ["GET", "HEAD"], (HttpContext context, ToolbarScript script) =>
                Serve(context, script, ShortCache))
            .AllowAnonymous()
            .ExcludeFromDescription();
        app.MapMethods($"/toolbar/{{release}}/{ToolbarScript.FileName}", ["GET", "HEAD"], (string release, HttpContext context, ToolbarScript script) =>
                release == script.Release ? Serve(context, script, ImmutableCache) : NotFound(context))
            .AllowAnonymous()
            .ExcludeFromDescription();
    }

    /// <summary>What a project page needs to write the embed code.</summary>
    public static void MapToolbarEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/toolbar", (ToolbarScript script, PublicAddress publicAddress) => Results.Ok(new ToolbarScriptInfo(
                script.Available,
                script.Version,
                script.VersionedPath,
                $"/toolbar/{ToolbarScript.FileName}",
                script.Integrity,
                script.Contents?.Length,
                publicAddress.Url)))
            .WithTags("Toolbar")
            .WithSummary("The visitor toolbar script on this installation: its versioned address and integrity value")
            .Produces<ToolbarScriptInfo>();
    }

    private static IResult Serve(HttpContext context, ToolbarScript script, string cacheControl)
    {
        if (script.Contents is null)
        {
            return NotFound(context);
        }

        var headers = context.Response.Headers;
        headers.CacheControl = cacheControl;
        headers.AccessControlAllowOrigin = "*";
        headers["Cross-Origin-Resource-Policy"] = "cross-origin";
        headers.XContentTypeOptions = "nosniff";
        return Results.Bytes(
            script.Contents,
            "text/javascript; charset=utf-8",
            entityTag: new EntityTagHeaderValue($"\"{script.Release}\""));
    }

    private static IResult NotFound(HttpContext context)
    {
        context.Response.Headers.AccessControlAllowOrigin = "*";
        return Results.NotFound();
    }
}

/// <param name="Available">False when the installation was started without the built script.</param>
/// <param name="Version">The toolbar's version.</param>
/// <param name="Path">The versioned address, cached for good; the embed code uses it with <paramref name="Integrity"/>.</param>
/// <param name="LatestPath">The address that always serves the current script.</param>
/// <param name="Integrity">The Subresource Integrity value of the script.</param>
/// <param name="Bytes">The script's size.</param>
/// <param name="PublicUrl">The installation's public address (the <c>PublicUrl</c> setting) for the embed code; null when not set.</param>
public record ToolbarScriptInfo(
    bool Available, string? Version, string? Path, string LatestPath, string? Integrity, int? Bytes, string? PublicUrl);
