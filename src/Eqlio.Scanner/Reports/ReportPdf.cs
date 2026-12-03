using Eqlio.Core.Reports;
using Microsoft.Playwright;

namespace Eqlio.Scanner.Reports;

/// <summary>Prints a rendered report to a tagged PDF with the browser, then completes it for PDF/UA (<see cref="PdfAccessibility"/>).</summary>
public static class ReportPdf
{
    public static async Task<byte[]> PrintAsync(IBrowserContext context, RenderedReport report, string language, CancellationToken cancellationToken)
    {
        var page = await context.NewPageAsync();
        try
        {
            // Every request is refused: the report is self-contained, so nothing it needs is lost.
            await page.RouteAsync("**/*", route => route.AbortAsync());
            await page.SetContentAsync(report.Html, new PageSetContentOptions { WaitUntil = WaitUntilState.Load });
            cancellationToken.ThrowIfCancellationRequested();
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { Media = Media.Print });
            var pdf = await page.PdfAsync(new PagePdfOptions
            {
                Format = "A4",
                PreferCSSPageSize = true,
                PrintBackground = true,
                Tagged = true,
                Outline = true,
            });
            return PdfAccessibility.Complete(pdf, report.Title, language, report.Links);
        }
        finally
        {
            await page.CloseAsync();
        }
    }
}
