using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Pages for the extra modes: one whose contrast only breaks in its dark colour scheme, one without a dark scheme,
/// one with motion that ignores the reduced motion preference, and one whose controls, icon and focus need colours
/// that forced colours take away.
/// </summary>
public sealed partial class TestSite
{
    private const string ModeStyle = """
        <style>
          body { margin: 0 8px; font: 16px/1.5 sans-serif; color: #111; background: #fff; }
        </style>
        """;

    private void MapModePages()
    {
        // In the light scheme every text passes; in the dark scheme the note is dark grey on near black. The hint
        // fails in both schemes.
        _app.MapGet("/modes/dark", () => ModePage("Dark", """
            <style>
              .hint { color: #b0b0b0; }
              @media (prefers-color-scheme: dark) {
                body { background: #111; color: #eee; }
                .note { color: #3a3a3a; }
                .hint { color: #333; }
              }
            </style>
            <main>
              <h1>Dark</h1>
              <p class="note">This note is easy to read in the light scheme only.</p>
              <p class="hint">This hint is hard to read in both schemes.</p>
            </main>
            """));

        // No dark scheme at all.
        _app.MapGet("/modes/plain", () => ModePage("Plain", """
            <main>
              <h1>Plain</h1>
              <p>This page looks the same in a light and in a dark colour scheme.</p>
            </main>
            """));

        // A spinner that turns forever whatever the preference, a pulse that stops when less motion is asked for, and
        // a ticker moved by a script.
        _app.MapGet("/modes/motion", () => ModePage("Motion", """
            <style>
              @keyframes turn { to { transform: rotate(360deg); } }
              .spinner { width: 40px; height: 40px; border: 4px solid #333; border-top-color: transparent; border-radius: 50%; animation: turn 1s linear infinite; }
              @media (prefers-reduced-motion: no-preference) {
                .pulse { animation: turn 2s linear infinite; }
              }
              .pulse { width: 40px; height: 40px; background: #333; }
              .track { position: relative; width: 300px; height: 40px; overflow: hidden; border: 1px solid #333; }
              .ticker { position: absolute; left: 0; top: 8px; width: 200px; height: 24px; white-space: nowrap; }
            </style>
            <main>
              <h1>Motion</h1>
              <div class="spinner" role="img" aria-label="Loading"></div>
              <div class="pulse" role="img" aria-label="Pulse"></div>
              <div class="track"><div class="ticker">News of the day</div></div>
            </main>
            <script>
              let left = 0;
              setInterval(() => { left = (left + 5) % 100; document.querySelector('.ticker').style.left = left + 'px'; }, 100);
            </script>
            """));

        // A button drawn only with its background, a button with a border, an icon drawn with a mask and a link whose
        // focus is shown only with a shadow.
        _app.MapGet("/modes/forced", () => ModePage("Forced", """
            <style>
              .filled { background: #0b5394; color: #fff; border: 0; padding: 10px 16px; }
              .framed { background: #0b5394; color: #fff; border: 2px solid #0b5394; padding: 10px 16px; }
              .icon { display: inline-block; width: 32px; height: 32px; background-color: #222;
                -webkit-mask: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'%3E%3Ccircle cx='5' cy='5' r='4'/%3E%3C/svg%3E") center / contain no-repeat;
                mask: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'%3E%3Ccircle cx='5' cy='5' r='4'/%3E%3C/svg%3E") center / contain no-repeat; }
              .shadow { color: #0b5394; }
              .shadow:focus { outline: none; box-shadow: 0 0 0 4px #d1006a; }
            </style>
            <main>
              <h1>Forced</h1>
              <p><button type="button" class="filled">Send</button> <button type="button" class="framed">Save</button></p>
              <p><span class="icon" role="img" aria-label="Status"></span></p>
              <p><a class="shadow" href="/l/forced">Read more</a></p>
            </main>
            """));
    }

    private static IResult ModePage(string title, string body) => Results.Content(
        $"""<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{title}</title>{ModeStyle}</head><body>{body}</body></html>""",
        "text/html; charset=utf-8");
}
