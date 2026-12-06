using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Pages for the layout checks: one done well, one with a wide data table, and one for each problem the checks look
/// for: a fixed width at 320 pixels, text cut off with wider spacing, text cut off at 200 % zoom, small controls.
/// </summary>
public sealed partial class TestSite
{
    private const string LayoutStyle = """
        <style>
          body { margin: 0 8px; font: 16px/1.5 sans-serif; }
          main { max-width: 60rem; }
          img { max-width: 100%; height: auto; }
          .button { display: inline-block; min-width: 44px; min-height: 44px; padding: 10px 16px; box-sizing: border-box; }
        </style>
        """;

    private const string LongSentence =
        "Accessible pages keep working when people zoom, narrow the window or widen the spacing of the text.";

    private void MapLayoutPages()
    {
        // Done well: fluid boxes that grow with their text, large controls, a link in a sentence and a small control
        // with room around it.
        _app.MapGet("/layout/good", () => LayoutPage("Good", $$"""
            <header><nav aria-label="Main"><a class="button" href="/l/1">Home</a> <a class="button" href="/l/2">News</a></nav></header>
            <main>
              <h1>Good</h1>
              <p>{{LongSentence}} Read <a href="/l/3">the guide</a> for more.</p>
              <div style="border: 1px solid #333; padding: 8px; overflow: hidden">{{LongSentence}} {{LongSentence}}</div>
              <p><button type="button" class="button">Send</button></p>
              <p style="margin-top: 40px"><button type="button" aria-label="Close" style="width: 16px; height: 16px; padding: 0">×</button></p>
              <div style="height: 60px"></div>
            </main>
            """));

        // A data table wider than 320 pixels: it scrolls sideways, which the criterion allows.
        _app.MapGet("/layout/table", () => LayoutPage("Table", $$"""
            <main>
              <h1>Timetable</h1>
              <p>{{LongSentence}}</p>
              <table>
                <caption>Departures</caption>
                <thead><tr>{{string.Concat(Enumerable.Range(1, 8).Select(n => $"<th scope=\"col\">Platform {n}</th>"))}}</tr></thead>
                <tbody><tr>{{string.Concat(Enumerable.Range(1, 8).Select(n => $"<td>{n:00}:15 Westbound</td>"))}}</tr></tbody>
              </table>
            </main>
            """));

        // A fixed width that makes the page scroll sideways at 320 pixels.
        _app.MapGet("/layout/reflow", () => LayoutPage("Reflow", $$"""
            <main>
              <h1>Reflow</h1>
              <div class="wide" style="width: 700px">{{LongSentence}} {{LongSentence}}</div>
              <p>{{LongSentence}}</p>
            </main>
            """));

        // A box of fixed height that holds two lines of text as long as the spacing is the page's own.
        _app.MapGet("/layout/spacing", () => LayoutPage("Spacing", $$"""
            <main>
              <h1>Spacing</h1>
              <div class="card" style="width: 200px; height: 40px; overflow: hidden; line-height: 1.2">Short notice that takes up two lines here.</div>
              <p>{{LongSentence}}</p>
            </main>
            """));

        // A box half the window wide and one line high: at 200 % its text needs a second line, which is cut off.
        _app.MapGet("/layout/zoom", () => LayoutPage("Zoom", $$"""
            <main style="max-width: none">
              <h1>Zoom</h1>
              <div class="teaser" style="width: 50%; height: 24px; overflow: hidden">Opening hours change next week for the summer.</div>
              <p>{{LongSentence}}</p>
            </main>
            """));

        // Problems that may be meant: a title shortened with an ellipsis, a picture wider than a phone.
        _app.MapGet("/layout/review", () => LayoutPage("Review", $$"""
            <main style="max-width: none">
              <h1>Review</h1>
              <p class="title" style="width: 50%; white-space: nowrap; overflow: hidden; text-overflow: ellipsis">Opening hours change next week for the summer.</p>
              <img src="/pixel.png" alt="Floor plan" width="600" height="40" style="max-width: none">
              <p>{{LongSentence}}</p>
            </main>
            """));

        // Small controls side by side: links the rule engine judges, and clickable boxes it does not.
        _app.MapGet("/layout/targets", () => LayoutPage("Targets", """
            <main>
              <h1>Targets</h1>
              <p class="links"><a href="/l/4" style="display: inline-block; width: 14px; height: 14px">1</a><a href="/l/5" style="display: inline-block; width: 14px; height: 14px">2</a></p>
              <div class="icons" style="display: flex; gap: 2px">
                <div class="icon" onclick="void 0" style="width: 16px; height: 16px; background: #333"></div>
                <div class="icon" onclick="void 0" style="width: 16px; height: 16px; background: #333"></div>
              </div>
            </main>
            """));
    }

    private static IResult LayoutPage(string title, string body) => Results.Content(
        $"""<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{title}</title>{LayoutStyle}</head><body>{body}</body></html>""",
        "text/html; charset=utf-8");
}
