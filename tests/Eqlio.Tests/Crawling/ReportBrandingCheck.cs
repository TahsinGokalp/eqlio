using System.Text;
using System.Text.RegularExpressions;
using Eqlio.Core.Data;
using Eqlio.Core.Organization;
using Eqlio.Tests.Organization;
using UglyToad.PdfPig;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Gives an installation a report name and logo, and checks that a built report shows them: the name as text and the
/// logo as an image with its text alternative in the HTML, and as a tagged figure with that alternative in the PDF.
/// </summary>
public static partial class ReportBrandingCheck
{
    public const string OrganisationName = "Beispiel Amt — ığüşöçİ";

    /// <summary>A small SVG logo with a script that must not reach the report.</summary>
    private const string Svg = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 120 40" onload="alert(1)"><script>alert(2)</script><rect width="120" height="40" fill="#0f766e"/><text x="10" y="27" fill="#ffffff" font-size="20">Amt</text></svg>
        """;

    /// <summary>Sets the name and the installation's SVG logo, and a PNG logo of the project when one is given.</summary>
    public static async Task SeedAsync(EqlioDbContext db, string altText, Guid? projectWithOwnLogo = null, string? projectAltText = null)
    {
        db.OrganizationSettings.Add(new OrganizationSettings
        {
            Appearance = new AppearanceSettings { Palette = "teal" },
            ReportOrganisationName = OrganisationName,
        });
        Assert.Null(ReportLogoRules.TryRead(ReportBrandingTests.SvgDataUri(Svg), out var type, out var data));
        db.ReportLogos.Add(new ReportLogo { Id = Guid.CreateVersion7(), ContentType = type, Data = data, AltText = altText });
        if (projectWithOwnLogo is { } projectId)
        {
            db.ReportLogos.Add(new ReportLogo
            {
                Id = Guid.CreateVersion7(),
                ProjectId = projectId,
                ContentType = ReportLogoRules.Png,
                Data = ReportBrandingTests.TinyPng,
                AltText = projectAltText ?? altText,
            });
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    public static void AssertInHtml(string html, string altText, string contentType)
    {
        Assert.Contains("<header class=\"brand\">", html, StringComparison.Ordinal);
        Assert.Contains($"<img class=\"brand-logo\" src=\"data:{contentType};base64,", html, StringComparison.Ordinal);
        Assert.Contains($"alt=\"{altText}\">", html, StringComparison.Ordinal);
        Assert.Contains($"<p class=\"brand-name\">{OrganisationName}</p>", html, StringComparison.Ordinal);
        Assert.Contains("--brand: #0f766e;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("alert(", html, StringComparison.Ordinal);
    }

    /// <summary>The PDF has the name in its text and a <c>Figure</c> structure element with the logo's alternative.</summary>
    public static void AssertInPdf(string pdfPath, string altText)
    {
        using (var pdf = PdfDocument.Open(pdfPath))
        {
            var text = string.Concat(string.Join("\n", pdf.GetPages().Select(page => page.Text)).Where(c => !char.IsWhiteSpace(c)));
            Assert.Contains(string.Concat(OrganisationName.Where(c => !char.IsWhiteSpace(c))), text, StringComparison.Ordinal);
        }

        var raw = Encoding.Latin1.GetString(File.ReadAllBytes(pdfPath));
        var figures = FigurePattern().Matches(raw).Select(m => m.Value).ToList();
        Assert.NotEmpty(figures);
        var alternatives = figures
            .Select(f => AltPattern().Match(f))
            .Where(m => m.Success)
            .Select(m => DecodeString(m.Groups[1].Value))
            .ToList();
        Assert.Contains(altText, alternatives);
    }

    private static string DecodeString(string token)
    {
        if (token.StartsWith('<'))
        {
            var hex = new string(token.Where(char.IsAsciiHexDigit).ToArray());
            var bytes = Convert.FromHexString(hex);
            return bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF
                ? Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2)
                : Encoding.Latin1.GetString(bytes);
        }

        var literal = Regex.Unescape(token[1..^1].Replace("\\(", "(").Replace("\\)", ")"));
        var raw = Encoding.Latin1.GetBytes(literal);
        return raw.Length >= 2 && raw[0] == 0xFE && raw[1] == 0xFF
            ? Encoding.BigEndianUnicode.GetString(raw, 2, raw.Length - 2)
            : literal;
    }

    [GeneratedRegex(@"<<(?:(?!>>\s*endobj).)*?/S\s*/Figure(?:(?!endobj).)*", RegexOptions.Singleline)]
    private static partial Regex FigurePattern();

    [GeneratedRegex(@"/Alt\s*(\((?:\\.|[^\\)])*\)|<[0-9A-Fa-f\s]*>)", RegexOptions.Singleline)]
    private static partial Regex AltPattern();
}
