using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Eqlio.Tests.Crawling;

/// <summary>Pages for the keyboard checks: one done well, and one for each barrier the checks look for.</summary>
public sealed partial class TestSite
{
    /// <summary>A header with a skip link and five navigation links, as every keyboard page has unless it says otherwise.</summary>
    private const string KeyboardHeader = """
        <a class="skip" href="#main">Skip to main content</a>
        <header><nav aria-label="Main">
          <a href="/k/1">Home</a> <a href="/k/2">News</a> <a href="/k/3">Events</a> <a href="/k/4">Shop</a> <a href="/k/5">Contact</a>
        </nav></header>
        """;

    private const string KeyboardStyle = """
        <style>
          body { margin: 0; font: 16px/1.5 sans-serif; }
          .skip { position: absolute; left: -10000px; top: 0; background: #fff; padding: 8px; }
          .skip:focus { left: 8px; }
          header { padding: 16px; background: #eee; }
          main { padding: 16px; }
        </style>
        """;

    private void MapKeyboardPages()
    {
        // Done well: a working skip link, the browser's own focus indicator, nothing fixed, nothing trapping.
        _app.MapGet("/keyboard/good", () => KeyboardPage("Good", KeyboardHeader + """
            <main id="main" tabindex="-1">
              <h1>Good</h1>
              <p><a href="/k/6">Read more</a></p>
              <label>Name <input type="text"></label>
              <button type="button">Send</button>
              <details><summary>More</summary><p>Text</p></details>
            </main>
            <footer><a href="/k/7">Imprint</a></footer>
            """));

        // The focus indicator is taken away everywhere and nothing replaces it.
        _app.MapGet("/keyboard/no-focus", () => KeyboardPage("No focus", "<style>*:focus { outline: none; }</style>" + KeyboardHeader + """
            <main id="main" tabindex="-1">
              <h1>No focus</h1>
              <p><a href="/k/6">Read more</a></p>
              <button type="button">Send</button>
            </main>
            """));

        // A window open on load that keeps the focus in its two fields and ignores Escape.
        _app.MapGet("/keyboard/trap", () => KeyboardPage("Trap", KeyboardHeader + """
            <main id="main" tabindex="-1">
              <h1>Trap</h1>
              <div role="dialog" aria-modal="true" aria-label="Newsletter" id="box">
                <label>E-mail <input id="first" type="email"></label>
                <label>Name <input id="last" type="text"></label>
              </div>
              <p><a href="/k/6">After the window</a></p>
            </main>
            <script>
              const first = document.getElementById('first'), last = document.getElementById('last');
              document.getElementById('box').addEventListener('keydown', (event) => {
                if (event.key !== 'Tab') return;
                event.preventDefault();
                (document.activeElement === first ? last : first).focus();
              });
            </script>
            """));

        // The same window with a close button: one of its controls may let focus out, so a person needs to look.
        _app.MapGet("/keyboard/trap-button", () => KeyboardPage("Trap with a button", KeyboardHeader + """
            <main id="main" tabindex="-1">
              <h1>Trap with a button</h1>
              <div role="dialog" aria-modal="true" aria-label="Newsletter" id="box">
                <label>E-mail <input id="first" type="email"></label>
                <button id="last" type="button">Close</button>
              </div>
              <p><a href="/k/6">After the window</a></p>
            </main>
            <script>
              const first = document.getElementById('first'), last = document.getElementById('last');
              document.getElementById('box').addEventListener('keydown', (event) => {
                if (event.key !== 'Tab') return;
                event.preventDefault();
                (document.activeElement === first ? last : first).focus();
              });
            </script>
            """));

        // No skip link, and eight links before the main content.
        _app.MapGet("/keyboard/no-skip", () => KeyboardPage("No skip link", """
            <header><nav aria-label="Main">
              <a href="/k/1">Home</a> <a href="/k/2">News</a> <a href="/k/3">Events</a> <a href="/k/4">Shop</a>
              <a href="/k/5">Contact</a> <a href="/k/6">Jobs</a> <a href="/k/7">Press</a> <a href="/k/8">Help</a>
            </nav></header>
            <main id="main"><h1>No skip link</h1><p><a href="/k/9">Read more</a></p></main>
            """));

        // A skip link to a target that is not on the page.
        _app.MapGet("/keyboard/broken-skip", () => KeyboardPage("Broken skip link", KeyboardHeader.Replace("#main", "#content", StringComparison.Ordinal) + """
            <main id="main"><h1>Broken skip link</h1><p><a href="/k/9">Read more</a></p></main>
            """));

        // A fixed header over the top of the content: the first links of the content are under it.
        _app.MapGet("/keyboard/sticky", () => KeyboardPage("Fixed header", """
            <style>
              .bar { position: fixed; top: 0; left: 0; right: 0; height: 140px; background: #123; color: #fff; z-index: 10; }
              .bar a { color: #fff; }
              main { padding-top: 20px; }
            </style>
            <div class="bar"><a href="/k/1">Home</a></div>
            <main id="main">
              <p><a href="/k/2">Hidden one</a> <a href="/k/3">Hidden two</a></p>
              <h1 style="margin-top: 200px">Fixed header</h1>
              <p><a href="/k/4">Seen</a></p>
            </main>
            """));

        // Tab order against the reading order: a positive tabindex, a jump back up the page, and a clickable box
        // the keyboard cannot reach.
        _app.MapGet("/keyboard/order", () => KeyboardPage("Order", KeyboardHeader + """
            <main id="main" tabindex="-1" style="position: relative; height: 2400px">
              <h1>Order</h1>
              <a href="/k/8" style="position: absolute; top: 1800px">Far down</a>
              <a href="/k/9" style="position: absolute; top: 120px">Back up</a>
              <div style="position: absolute; top: 200px; width: 120px; height: 40px; cursor: pointer" onclick="void 0">Open</div>
              <a href="/k/10" tabindex="3" style="position: absolute; top: 300px">First of all</a>
            </main>
            """));
    }

    private static IResult KeyboardPage(string title, string body) => Results.Content(
        $"""<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{title}</title>{KeyboardStyle}</head><body>{body}</body></html>""",
        "text/html; charset=utf-8");
}
