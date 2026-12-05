using System.Text;
using System.Text.RegularExpressions;
using Eqlio.Core.Organization;
using Eqlio.Core.Reports;
using Eqlio.Core.Scans;
using Eqlio.Core.Scoring;
using Eqlio.Core.Wcag;

namespace Eqlio.Tests.Organization;

/// <summary>Report logos: what is accepted, how an SVG is cleaned, the report's colour and the banner in the HTML.</summary>
public sealed partial class ReportBrandingTests
{
    public const string HostileSvg = """
        <?xml version="1.0"?>
        <svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" xmlns:ev="http://example.org/ev" viewBox="0 0 120 40" onload="alert(1)">
          <script>alert(2)</script>
          <script type="text/javascript"><![CDATA[alert(3)]]></script>
          <title>Example Agency</title>
          <defs><linearGradient id="g"><stop offset="0" stop-color="#123456"/></linearGradient></defs>
          <a href="javascript:alert(4)"><rect id="box" width="120" height="40" fill="url(#g)" onclick="alert(5)"/></a>
          <rect width="10" height="10" fill="url(https://tracker.example/x.svg#a)"/>
          <rect width="10" height="10" style="fill: red; background: url('https://tracker.example/y')"/>
          <use xlink:href="https://tracker.example/z.svg#a"/>
          <use href="#box"/>
          <image href="https://tracker.example/logo.png" width="10" height="10"/>
          <foreignObject width="10" height="10"><div xmlns="http://www.w3.org/1999/xhtml"><script>alert(6)</script></div></foreignObject>
          <animate attributeName="href" to="javascript:alert(7)"/>
          <set attributeName="onmouseover" to="alert(8)"/>
          <style>@import url(https://tracker.example/s.css);</style>
          <ev:listener event="click" handler="#x"/>
          <text x="5" y="30" font-family="sans-serif" ev:event="click">Example</text>
        </svg>
        """;

    [Fact]
    public void Scripts_handlers_and_outside_references_are_removed_from_an_svg()
    {
        var error = ReportLogoRules.TryRead(SvgDataUri(HostileSvg), out var type, out var data);
        Assert.Null(error);
        Assert.Equal(ReportLogoRules.Svg, type);
        var svg = Encoding.UTF8.GetString(data);

        foreach (var removed in new[]
                 {
                     "<script", "alert(", "onload", "onclick", "javascript:", "tracker.example", "foreignObject", "<image",
                     "<animate", "<set", "<style", "@import", "listener", "ev:", "http://example.org/ev", "<a ",
                 })
        {
            Assert.DoesNotContain(removed, svg, StringComparison.OrdinalIgnoreCase);
        }

        // The drawing itself stays: shapes, the gradient referred to inside the file, the text and the title.
        Assert.Contains("viewBox=\"0 0 120 40\"", svg, StringComparison.Ordinal);
        Assert.Contains("fill=\"url(#g)\"", svg, StringComparison.Ordinal);
        Assert.Contains("<use href=\"#box\"", svg, StringComparison.Ordinal);
        Assert.Contains("<title>Example Agency</title>", svg, StringComparison.Ordinal);
        Assert.Contains(">Example</text>", svg, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""<!DOCTYPE svg [<!ENTITY a "aaaaaaaaaa">]><svg xmlns="http://www.w3.org/2000/svg">&a;</svg>""")]
    [InlineData("""<html><body>not a logo</body></html>""")]
    [InlineData("""<svg>no namespace</svg>""")]
    [InlineData("""<svg xmlns="http://www.w3.org/2000/svg"><rect></svg>""")]
    public void A_file_that_is_not_a_plain_svg_is_refused(string svg)
    {
        Assert.NotNull(ReportLogoRules.TryRead(SvgDataUri(svg), out _, out _));
    }

    [Fact]
    public void A_png_must_be_a_png_of_at_most_256_KiB()
    {
        Assert.Null(ReportLogoRules.TryRead("data:image/png;base64," + Convert.ToBase64String(TinyPng), out var type, out var data));
        Assert.Equal(ReportLogoRules.Png, type);
        Assert.Equal(TinyPng, data);

        Assert.NotNull(ReportLogoRules.TryRead("data:image/png;base64," + Convert.ToBase64String("GIF89a"u8.ToArray()), out _, out _));
        var large = new byte[ReportLogoRules.MaxBytes + 1];
        TinyPng.CopyTo(large, 0);
        Assert.NotNull(ReportLogoRules.TryRead("data:image/png;base64," + Convert.ToBase64String(large), out _, out _));
        Assert.NotNull(ReportLogoRules.TryRead("data:image/gif;base64,R0lGODlh", out _, out _));
        Assert.NotNull(ReportLogoRules.TryRead("data:image/png,plain", out _, out _));
        Assert.NotNull(ReportLogoRules.TryRead("https://example.com/logo.png", out _, out _));
        Assert.NotNull(ReportLogoRules.TryRead("data:image/png;base64,not base64!", out _, out _));
    }

    [Theory]
    [InlineData("teal", null, "#0f766e")]
    [InlineData("custom", "#7a1fa2", "#7a1fa2")]
    [InlineData("custom", "#ffcc00", "#3b3fd8")]
    [InlineData("custom", "not a colour", "#3b3fd8")]
    [InlineData("neon", null, "#3b3fd8")]
    public void The_report_colour_is_the_theme_colour_or_the_default_without_enough_contrast(string palette, string? custom, string expected)
    {
        Assert.Equal(expected, AppearanceRules.ReportColor(new AppearanceSettings { Palette = palette, CustomColor = custom }));
        Assert.Equal("#3b3fd8", AppearanceRules.ReportColor(null));
    }

    [Fact]
    public void Every_palette_has_enough_contrast_on_white_and_matches_the_interface()
    {
        var source = File.ReadAllText(Path.Combine(RepositoryRoot(), "web", "src", "lib", "palette.ts"));
        var block = source[source.IndexOf("paletteColors", StringComparison.Ordinal)..];
        block = block[..block.IndexOf('}', StringComparison.Ordinal)];
        var interfaceColors = PaletteEntry().Matches(block).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);

        Assert.Equal(AppearanceRules.Palettes.Order(), AppearanceRules.PaletteColors.Keys.Order());
        Assert.Equal(interfaceColors.OrderBy(p => p.Key), AppearanceRules.PaletteColors.OrderBy(p => p.Key));
        Assert.All(AppearanceRules.PaletteColors.Values, color => Assert.True(AppearanceRules.ContrastWithWhite(color) >= 4.5, color));
    }

    [Fact]
    public void A_branded_scan_report_shows_the_logo_with_its_text_alternative_and_the_name_as_text()
    {
        var brand = new ReportBrand("Beispiel <b>Amt</b> — ığüşöçİ", "data:image/png;base64," + Convert.ToBase64String(TinyPng), "Logo of \"Amt\"", "#0f766e");
        var html = ReportHtml.Render(Data() with { Brand = brand }).Html;

        Assert.Contains("<header class=\"brand\">", html, StringComparison.Ordinal);
        Assert.Contains($"<img class=\"brand-logo\" src=\"data:image/png;base64,{Convert.ToBase64String(TinyPng)}\" alt=\"Logo of &quot;Amt&quot;\">", html, StringComparison.Ordinal);
        Assert.Contains("<p class=\"brand-name\">Beispiel &lt;b&gt;Amt&lt;/b&gt; — ığüşöçİ</p>", html, StringComparison.Ordinal);
        Assert.Contains("--brand: #0f766e;", html, StringComparison.Ordinal);
        Assert.Contains("img-src data:", html, StringComparison.Ordinal);
        Assert.True(html.IndexOf("<header", StringComparison.Ordinal) < html.IndexOf("<main>", StringComparison.Ordinal));
        // The note that the report was made with Eqlio stays at the bottom.
        Assert.Contains("<footer>\n<p>" + ReportText.For("en")["generatedBy"], html, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_name_or_logo_there_is_no_banner()
    {
        var html = ReportHtml.Render(Data()).Html;
        Assert.DoesNotContain("<header", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", html, StringComparison.Ordinal);
        Assert.Contains("--brand: #3b3fd8;", html, StringComparison.Ordinal);

        var nameOnly = ReportHtml.Render(Data() with { Brand = ReportBrand.None with { OrganisationName = "Agency" } }).Html;
        Assert.Contains("<p class=\"brand-name\">Agency</p>", nameOnly, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", nameOnly, StringComparison.Ordinal);
    }

    /// <summary>A 1×1 transparent PNG.</summary>
    public static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    public static string SvgDataUri(string svg) => "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));

    private static ReportData Data() => new()
    {
        Language = "en",
        ProjectName = "Example",
        StartUrl = "https://example.com/",
        Mode = ScanMode.Page,
        Status = ScanStatus.Completed,
        WcagVersion = "2.2",
        WcagLevel = "AA",
        Viewports = ["desktop"],
        ScanStartedAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
        CreatedAt = new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero),
        Score = new ScanScore(100, AccessibilityScore.Version, new SeverityCounts(0, 0, 0, 0)),
        Pages = [new ReportPage("https://example.com/", ScanPageStatus.Completed, null, 200, "Home", 0)],
        Issues = [],
        BestPractices = [],
        ManualCriteria = [.. WcagCatalog.For("2.2", "AA").Where(c => c.Automation == WcagAutomation.Manual)],
        PartialCriteriaCount = 0,
    };

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Eqlio.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }

    [GeneratedRegex("""(\w+):\s*'(#[0-9a-f]{6})'""")]
    private static partial Regex PaletteEntry();
}
