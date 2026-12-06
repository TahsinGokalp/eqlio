using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Pages for the broken-link check: skip links, links to working, missing, slow and redirected pages, fragments that
/// exist and that do not, and links to another site (<see cref="OtherSite"/>) and to a host that does not exist.
/// </summary>
public sealed partial class TestSite
{
    /// <summary>The origin of the other site the link pages point at; set by the test.</summary>
    public string OtherOrigin { get; set; } = "http://127.0.0.1:9";

    private void MapLinkPages()
    {
        _app.MapGet("/links", () => Results.Content($$"""
            <!doctype html><html lang="en"><head><meta charset="utf-8"><title>Links</title></head><body>
            <a href="#main">Skip to the content</a>
            <a href="#search">Skip to the search</a>
            <nav><a href="/links/more">More links</a></nav>
            <main id="main"><h1>Links</h1>
            <ul>
              <li><a href="/links/ok">A page that works</a></li>
              <li><a href="/links/gone">A page that is gone</a></li>
              <li><a href="/links/slow">A slow page</a></li>
              <li><a href="/links/target#section-2">The second section</a></li>
              <li><a href="/links/target#nowhere">A section that is not there</a></li>
              <li><a href="#main">Back to the content</a></li>
              <li><a href="/links/hop-1">A page that moved twice</a></li>
              <li><a href="/links/loop">A redirect loop</a></li>
              <li><a href="/links/head-refused">A page that refuses HEAD</a></li>
              <li><a href="/private/secret">A page robots.txt refuses</a></li>
              <li><a href="mailto:someone@example.org">Write to us</a></li>
              <li><a href="javascript:void(0)">Nothing</a></li>
              <li><a href="{{OtherOrigin}}/ok">Another site</a></li>
              <li><a href="{{OtherOrigin}}/ok#part">Another site, a part of it</a></li>
              <li><a href="{{OtherOrigin}}/busy">Another site that limits requests</a></li>
              <li><a href="{{OtherOrigin}}/bots">Another site that turns bots away</a></li>
              <li><a href="{{OtherOrigin}}/missing">A missing page on another site</a></li>
              <li><a href="http://no-such-host.invalid/">A host that does not exist</a></li>
            </ul></main></body></html>
            """, "text/html; charset=utf-8"));
        _app.MapGet("/links/more", () => Page("More links", $$"""
            <p><a href="/links/gone">The gone page again</a>, <a href="{{OtherOrigin}}/ok">the other site again</a>,
            <a href="/links">back</a>.</p>
            """));

        _app.MapMethods("/links/ok", ["GET", "HEAD"], () => Page("Fine", "<p>Fine.</p>"));
        _app.MapMethods("/links/target", ["GET", "HEAD"], () => Page("Target", """
            <h2 id="section-1">One</h2><h2 id="section-2">Two</h2>
            """));
        _app.MapMethods("/links/slow", ["GET", "HEAD"], async (HttpContext context) =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), context.RequestAborted);
            }
            catch (OperationCanceledException)
            {
                // The checker gave up.
            }

            return Page("Slow", "<p>Slow.</p>");
        });
        _app.MapMethods("/links/hop-1", ["GET", "HEAD"], () => Results.Redirect("/links/hop-2", permanent: true));
        _app.MapMethods("/links/hop-2", ["GET", "HEAD"], () => Results.Redirect("/links/ok", permanent: true));
        _app.MapMethods("/links/loop", ["GET", "HEAD"], () => Results.Redirect("/links/loop-back"));
        _app.MapMethods("/links/loop-back", ["GET", "HEAD"], () => Results.Redirect("/links/loop"));
        _app.MapGet("/links/head-refused", () => Page("No HEAD", "<p>GET only.</p>"));
        _app.MapMethods("/private/secret", ["GET", "HEAD"], () => Page("Secret", "<p>Secret.</p>"));
    }
}
