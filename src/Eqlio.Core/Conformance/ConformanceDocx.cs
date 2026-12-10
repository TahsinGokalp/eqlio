using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace Eqlio.Core.Conformance;

/// <summary>
/// Writes a conformance report as an editable word-processing document (Office Open XML, <c>.docx</c>), with the same
/// content as the HTML page: real headings, tables with a header row that repeats on every page, the document's
/// language and title set, and names in another language marked with it.
/// </summary>
public static class ConformanceDocx
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public static byte[] Write(ConformanceView view, DateTimeOffset now)
    {
        var document = ConformanceDocument.From(view);
        var culture = Culture(document.Language);
        var body = new XElement(W + "body");

        body.Add(Paragraph(document.Title, "Title"));
        body.Add(Paragraph(document.Edition, "Subtitle"));
        if (document.Incomplete is { } incomplete)
        {
            body.Add(Paragraph(incomplete, "Notice"));
        }

        foreach (var fact in document.Facts)
        {
            body.Add(new XElement(W + "p", Run(fact.Label + ": ", bold: true), Runs(fact.Value)));
        }

        body.Add(Paragraph(document.BasisHeading, "Heading1"));
        body.Add(Paragraph(document.Basis));
        body.Add(Paragraph(document.StandardsHeading, "Heading2"));
        body.Add(Table(
            document.StandardsHeading,
            [document.StandardsColumns.Standard, document.StandardsColumns.Included],
            [.. document.Standards.Select(s => new[] { Cell(s.Standard), Cell(s.Included) })],
            [6500, 3000]));
        body.Add(Paragraph(document.TermsHeading, "Heading2"));
        foreach (var (term, meaning) in document.Terms)
        {
            body.Add(new XElement(W + "p", Run(term + ": ", bold: true), Run(meaning)));
        }

        foreach (var section in document.Sections)
        {
            body.Add(Paragraph(section.Heading, "Heading1"));
            foreach (var chapter in section.Chapters)
            {
                body.Add(Paragraph(chapter.Title, "Heading2"));
                foreach (var note in chapter.Notes)
                {
                    body.Add(new XElement(W + "p", Runs(note)));
                }

                if (chapter.Rows.Count > 0)
                {
                    body.Add(Table(
                        chapter.Title,
                        [document.Columns.Criterion, document.Columns.Level, document.Columns.Remarks],
                        [
                            .. chapter.Rows.Select(r => new[]
                            {
                                new XElement(W + "p", Run(r.Criterion + " "), Run(r.Name, r.NameLanguage is null ? null : Culture(r.NameLanguage))),
                                Cell(r.Level),
                                new XElement(W + "p", Runs(r.Remarks ?? string.Empty)),
                            }),
                        ],
                        [3300, 1900, 4300]));
                }
            }
        }

        if (document.Legal is { } legal)
        {
            body.Add(Paragraph(document.LegalHeading!, "Heading1"));
            body.Add(new XElement(W + "p", Runs(legal)));
        }

        body.Add(Paragraph(document.Responsibility));
        body.Add(new XElement(W + "sectPr",
            new XElement(W + "pgSz", new XAttribute(W + "w", 11906), new XAttribute(W + "h", 16838)),
            new XElement(W + "pgMar",
                new XAttribute(W + "top", 1000), new XAttribute(W + "right", 900), new XAttribute(W + "bottom", 1000),
                new XAttribute(W + "left", 900), new XAttribute(W + "header", 500), new XAttribute(W + "footer", 500), new XAttribute(W + "gutter", 0))));

        var xml = new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), new XElement(W + "document", new XAttribute(XNamespace.Xmlns + "w", W), body));

        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Entry(zip, "[Content_Types].xml", ContentTypes);
            Entry(zip, "_rels/.rels", PackageRelationships);
            Entry(zip, "word/_rels/document.xml.rels", DocumentRelationships);
            Entry(zip, "word/document.xml", Serialize(xml));
            Entry(zip, "word/styles.xml", Styles(culture));
            Entry(zip, "docProps/core.xml", Core(document.Title, culture, now));
        }

        return stream.ToArray();
    }

    private static string Culture(string language) => language switch
    {
        "tr" => "tr-TR",
        "de" => "de-DE",
        _ => "en-GB",
    };

    private static XElement Paragraph(string text, string? style = null) =>
        new(W + "p", style is null ? null : new XElement(W + "pPr", new XElement(W + "pStyle", new XAttribute(W + "val", style))), Runs(text));

    private static XElement Cell(string text) => new(W + "p", Runs(text));

    /// <summary>Text with its line breaks kept.</summary>
    private static IEnumerable<XElement> Runs(string text)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var run = new XElement(W + "r");
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
            {
                run.Add(new XElement(W + "br"));
            }

            run.Add(new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), Clean(lines[i])));
        }

        yield return run;
    }

    private static XElement Run(string text, string? language = null, bool bold = false)
    {
        var properties = new XElement(W + "rPr");
        if (bold)
        {
            properties.Add(new XElement(W + "b"));
        }

        if (language is not null)
        {
            properties.Add(new XElement(W + "lang", new XAttribute(W + "val", language)));
        }

        return new XElement(W + "r", properties.HasElements ? properties : null,
            new XElement(W + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), Clean(text)));
    }

    /// <summary>Characters XML cannot hold are left out.</summary>
    private static string Clean(string text) =>
        text.Any(c => char.IsControl(c) && c is not '\t')
            ? new string([.. text.Where(c => !char.IsControl(c) || c == '\t')])
            : text;

    private static XElement Table(string caption, string[] headers, IReadOnlyList<XElement[]> rows, int[] widths)
    {
        var border = (string side) => new XElement(W + side,
            new XAttribute(W + "val", "single"), new XAttribute(W + "sz", 4), new XAttribute(W + "space", 0), new XAttribute(W + "color", "6B6B6B"));
        var table = new XElement(W + "tbl",
            new XElement(W + "tblPr",
                new XElement(W + "tblStyle", new XAttribute(W + "val", "ReportTable")),
                new XElement(W + "tblW", new XAttribute(W + "w", 5000), new XAttribute(W + "type", "pct")),
                new XElement(W + "tblBorders", border("top"), border("left"), border("bottom"), border("right"), border("insideH"), border("insideV")),
                new XElement(W + "tblLayout", new XAttribute(W + "type", "fixed")),
                new XElement(W + "tblCaption", new XAttribute(W + "val", Clean(caption)))),
            new XElement(W + "tblGrid", widths.Select(w => new XElement(W + "gridCol", new XAttribute(W + "w", w)))));

        table.Add(new XElement(W + "tr",
            new XElement(W + "trPr", new XElement(W + "cantSplit"), new XElement(W + "tblHeader")),
            headers.Select((h, i) => new XElement(W + "tc",
                new XElement(W + "tcPr",
                    new XElement(W + "tcW", new XAttribute(W + "w", widths[i]), new XAttribute(W + "type", "dxa")),
                    new XElement(W + "shd", new XAttribute(W + "val", "clear"), new XAttribute(W + "color", "auto"), new XAttribute(W + "fill", "E8E8E8"))),
                new XElement(W + "p", Run(h, bold: true))))));
        foreach (var row in rows)
        {
            table.Add(new XElement(W + "tr",
                new XElement(W + "trPr", new XElement(W + "cantSplit")),
                row.Select((cell, i) => new XElement(W + "tc",
                    new XElement(W + "tcPr", new XElement(W + "tcW", new XAttribute(W + "w", widths[i]), new XAttribute(W + "type", "dxa"))),
                    cell))));
        }

        return table;
    }

    private static void Entry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string Serialize(XDocument document)
    {
        using var writer = new Utf8StringWriter();
        document.Save(writer, SaveOptions.DisableFormatting);
        return writer.ToString();
    }

    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding => new UTF8Encoding(false);
    }

    private static string Core(string title, string culture, DateTimeOffset now)
    {
        XNamespace cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
        XNamespace dc = "http://purl.org/dc/elements/1.1/";
        XNamespace dcterms = "http://purl.org/dc/terms/";
        XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";
        var created = now.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture);
        return Serialize(new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(cp + "coreProperties",
                new XAttribute(XNamespace.Xmlns + "cp", cp),
                new XAttribute(XNamespace.Xmlns + "dc", dc),
                new XAttribute(XNamespace.Xmlns + "dcterms", dcterms),
                new XAttribute(XNamespace.Xmlns + "xsi", xsi),
                new XElement(dc + "title", Clean(title)),
                new XElement(dc + "language", culture),
                new XElement(dc + "creator", "Eqlio"),
                new XElement(dcterms + "created", new XAttribute(xsi + "type", "dcterms:W3CDTF"), created))));
    }

    private const string ContentTypes = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/><Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/></Types>
        """;

    private const string PackageRelationships = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/></Relationships>
        """;

    private const string DocumentRelationships = """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>
        """;

    /// <summary>Plain styles with the built-in heading names, so the headings are headings in every program and in a PDF made from it.</summary>
    private static string Styles(string culture) => $"""
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
        <w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Arial" w:hAnsi="Arial" w:eastAsia="Arial" w:cs="Arial"/><w:sz w:val="22"/><w:szCs w:val="22"/><w:lang w:val="{culture}" w:eastAsia="{culture}" w:bidi="ar-SA"/></w:rPr></w:rPrDefault><w:pPrDefault><w:pPr><w:spacing w:after="120" w:line="276" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults>
        <w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/><w:qFormat/></w:style>
        <w:style w:type="paragraph" w:styleId="Title"><w:name w:val="Title"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:pPr><w:spacing w:after="120"/><w:outlineLvl w:val="0"/></w:pPr><w:rPr><w:b/><w:sz w:val="40"/><w:szCs w:val="40"/></w:rPr></w:style>
        <w:style w:type="paragraph" w:styleId="Subtitle"><w:name w:val="Subtitle"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:rPr><w:sz w:val="26"/><w:szCs w:val="26"/></w:rPr></w:style>
        <w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:pPr><w:keepNext/><w:spacing w:before="360" w:after="120"/><w:outlineLvl w:val="0"/></w:pPr><w:rPr><w:b/><w:sz w:val="32"/><w:szCs w:val="32"/></w:rPr></w:style>
        <w:style w:type="paragraph" w:styleId="Heading2"><w:name w:val="heading 2"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/><w:pPr><w:keepNext/><w:spacing w:before="240" w:after="120"/><w:outlineLvl w:val="1"/></w:pPr><w:rPr><w:b/><w:sz w:val="26"/><w:szCs w:val="26"/></w:rPr></w:style>
        <w:style w:type="paragraph" w:styleId="Notice"><w:name w:val="Notice"/><w:basedOn w:val="Normal"/><w:qFormat/><w:pPr><w:pBdr><w:top w:val="single" w:sz="12" w:space="4" w:color="1A1A1A"/><w:left w:val="single" w:sz="12" w:space="4" w:color="1A1A1A"/><w:bottom w:val="single" w:sz="12" w:space="4" w:color="1A1A1A"/><w:right w:val="single" w:sz="12" w:space="4" w:color="1A1A1A"/></w:pBdr></w:pPr><w:rPr><w:b/></w:rPr></w:style>
        <w:style w:type="table" w:styleId="ReportTable"><w:name w:val="Report Table"/><w:tblPr><w:tblCellMar><w:top w:w="60" w:type="dxa"/><w:left w:w="100" w:type="dxa"/><w:bottom w:w="60" w:type="dxa"/><w:right w:w="100" w:type="dxa"/></w:tblCellMar></w:tblPr></w:style>
        </w:styles>
        """;
}
