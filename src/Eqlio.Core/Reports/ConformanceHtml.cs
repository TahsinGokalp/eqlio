using Eqlio.Core.Conformance;

namespace Eqlio.Core.Reports;

/// <summary>
/// Writes an accessibility conformance report as one self-contained HTML page (no script, no external style sheet or
/// image), which the worker also prints to a tagged PDF. Everything a person entered is written as text.
/// </summary>
public static class ConformanceHtml
{
    /// <param name="brand">The organisation's name, logo and colour; none when not given.</param>
    public static RenderedReport Render(ConformanceView view, ReportBrand? brand = null)
    {
        brand ??= ReportBrand.None;
        var document = ConformanceDocument.From(view);
        var writer = new ReportHtml.Writer();

        writer.Raw($"<!DOCTYPE html>\n<html lang=\"{document.Language}\">\n<head>\n<meta charset=\"utf-8\">\n");
        writer.Raw("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
        writer.Raw("<meta http-equiv=\"Content-Security-Policy\" content=\"").Raw(ReportBrand.ContentSecurityPolicy).Raw("\">\n");
        writer.Raw("<meta name=\"generator\" content=\"Eqlio\">\n");
        writer.Raw("<title>").Text(document.Title).Raw("</title>\n<style>").Raw(ReportHtml.Style).Raw(Style).Raw(brand.Style()).Raw("</style>\n</head>\n<body>\n");
        brand.WriteHeader(writer);
        writer.Raw("<main>\n<h1>").Text(document.Title).Raw("</h1>\n");
        writer.Raw("<p class=\"subtitle\">").Text(document.Edition).Raw("</p>\n");
        if (document.Incomplete is { } incomplete)
        {
            writer.Raw("<p class=\"notice\" id=\"incomplete\">").Text(incomplete).Raw("</p>\n");
        }

        writer.Raw("<dl class=\"facts\">\n");
        foreach (var fact in document.Facts)
        {
            writer.Raw("<dt>").Text(fact.Label).Raw("</dt><dd>");
            if (fact.Url is { } url)
            {
                writer.Link(url, fact.Value);
            }
            else
            {
                Lines(writer, fact.Value);
            }

            writer.Raw("</dd>\n");
        }

        writer.Raw("</dl>\n");

        writer.Raw("<section aria-labelledby=\"basis\">\n<h2 id=\"basis\">").Text(document.BasisHeading).Raw("</h2>\n<p>").Text(document.Basis).Raw("</p>\n");
        writer.Raw("<h3 id=\"standards\">").Text(document.StandardsHeading).Raw("</h3>\n");
        writer.Raw("<table aria-labelledby=\"standards\">\n<thead><tr><th scope=\"col\">").Text(document.StandardsColumns.Standard)
            .Raw("</th><th scope=\"col\">").Text(document.StandardsColumns.Included).Raw("</th></tr></thead>\n<tbody>\n");
        foreach (var (standard, included) in document.Standards)
        {
            writer.Raw("<tr><th scope=\"row\">").Text(standard).Raw("</th><td>").Text(included).Raw("</td></tr>\n");
        }

        writer.Raw("</tbody>\n</table>\n");
        writer.Raw("<h3>").Text(document.TermsHeading).Raw("</h3>\n<dl class=\"terms\">\n");
        foreach (var (term, meaning) in document.Terms)
        {
            writer.Raw("<dt>").Text(term).Raw("</dt><dd>").Text(meaning).Raw("</dd>\n");
        }

        writer.Raw("</dl>\n</section>\n");

        var index = 0;
        foreach (var section in document.Sections)
        {
            index++;
            writer.Raw($"<section aria-labelledby=\"section-{index}\">\n<h2 id=\"section-{index}\">").Text(section.Heading).Raw("</h2>\n");
            foreach (var chapter in section.Chapters)
            {
                var id = "chapter-" + chapter.Id.Replace('_', '-');
                writer.Raw($"<h3 id=\"{id}\">").Text(chapter.Title).Raw("</h3>\n");
                foreach (var note in chapter.Notes)
                {
                    writer.Raw("<p>");
                    Lines(writer, note);
                    writer.Raw("</p>\n");
                }

                if (chapter.Rows.Count == 0)
                {
                    continue;
                }

                writer.Raw($"<table class=\"criteria\" aria-labelledby=\"{id}\">\n<thead><tr><th scope=\"col\">").Text(document.Columns.Criterion)
                    .Raw("</th><th scope=\"col\">").Text(document.Columns.Level)
                    .Raw("</th><th scope=\"col\">").Text(document.Columns.Remarks).Raw("</th></tr></thead>\n<tbody>\n");
                foreach (var row in chapter.Rows)
                {
                    writer.Raw("<tr><th scope=\"row\">").Text(row.Criterion).Raw(" ").Text(row.Name, row.NameLanguage)
                        .Raw("</th><td>").Text(row.Level).Raw("</td><td>");
                    Lines(writer, row.Remarks);
                    writer.Raw("</td></tr>\n");
                }

                writer.Raw("</tbody>\n</table>\n");
            }

            writer.Raw("</section>\n");
        }

        if (document.Legal is { } legal)
        {
            writer.Raw("<section aria-labelledby=\"legal\">\n<h2 id=\"legal\">").Text(document.LegalHeading).Raw("</h2>\n<p>");
            Lines(writer, legal);
            writer.Raw("</p>\n</section>\n");
        }

        writer.Raw("</main>\n<footer>\n<p>").Text(document.Responsibility).Raw("</p>\n</footer>\n</body>\n</html>\n");
        return new RenderedReport(writer.ToString(), document.Title, writer.Links);
    }

    /// <summary>Text whose line breaks become <c>br</c> elements.</summary>
    private static void Lines(ReportHtml.Writer writer, string? text)
    {
        var lines = (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                writer.Raw("<br>");
            }

            writer.Text(lines[i]);
        }
    }

    private const string Style = """
        .terms dt { font-weight: bold; margin-top: .5rem; }
        .terms dd { margin: 0 0 .25rem; }
        table.criteria th[scope="row"] { width: 35%; }
        table.criteria td:nth-child(2) { width: 18%; }
        @media print { h2 { break-before: auto; page-break-before: auto; } table.criteria tr { break-inside: avoid-page; } }
        """;
}
