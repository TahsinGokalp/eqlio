using System.IO.Compression;
using System.Text;
using Eqlio.Core.Documents;
using Eqlio.Scanner.Documents;
using Eqlio.Tests.Crawling;

namespace Eqlio.Tests.Scanning;

public sealed class PdfFirstLookTests
{
    [Fact]
    public void A_tagged_pdf_with_its_catalog_at_the_start_is_recognised()
    {
        var facts = PdfFirstLook.Read(TestSite.TaggedPdf, complete: false);

        Assert.Equal(new PdfFacts(true, true, true, "en-GB"), facts);
    }

    [Fact]
    public void An_untagged_catalog_without_a_language_says_so_but_a_title_beyond_the_bytes_stays_unknown()
    {
        var facts = PdfFirstLook.Read(TestSite.UntaggedPdf.AsSpan(0, 64 * 1024), complete: false);

        Assert.Equal(new PdfFacts(false, null, false, null), facts);
    }

    [Fact]
    public void A_whole_small_file_without_a_title_has_none()
    {
        var pdf = Latin1("%PDF-1.4\n1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\ntrailer << /Root 1 0 R >>\n%%EOF");

        Assert.Equal(new PdfFacts(false, false, false, null), PdfFirstLook.Read(pdf, complete: true));
    }

    [Fact]
    public void Without_the_catalog_in_the_bytes_read_everything_is_unknown()
    {
        var pdf = Latin1("%PDF-1.7\n3 0 obj\n<< /Length 10 >>\nstream\n0123456789\nendstream\nendobj\n");

        Assert.Equal(PdfFacts.Unknown, PdfFirstLook.Read(pdf, complete: false));
    }

    [Fact]
    public void A_catalog_in_a_compressed_object_stream_is_read()
    {
        var objects = Latin1("1 0 2 60 << /Type /Catalog /Pages 2 0 R /StructTreeRoot 5 0 R /Lang <FEFF00740072> >> << /Type /Pages /Kids [] /Count 0 >>");
        using var packed = new MemoryStream();
        using (var zlib = new ZLibStream(packed, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(objects);
        }

        var data = packed.ToArray();
        var pdf = Latin1($"%PDF-1.7\n7 0 obj\n<< /Type /ObjStm /N 2 /First 10 /Filter /FlateDecode /Length {data.Length} >>\nstream\n")
            .Concat(data)
            .Concat(Latin1("\nendstream\nendobj\n"))
            .ToArray();

        var facts = PdfFirstLook.Read(pdf, complete: false);

        Assert.True(facts.Tagged);
        Assert.True(facts.HasLanguage);
        Assert.Equal("tr", facts.Language);
        Assert.Null(facts.HasTitle);
    }

    [Fact]
    public void A_title_in_the_xmp_metadata_counts_and_an_empty_one_does_not()
    {
        var withXmp = Latin1("%PDF-1.7\n<x:xmpmeta><dc:title><rdf:Alt><rdf:li xml:lang=\"x-default\">Plan</rdf:li></rdf:Alt></dc:title></x:xmpmeta>");
        var empty = Latin1("%PDF-1.7\n4 0 obj << /Title () >> endobj");

        Assert.True(PdfFirstLook.Read(withXmp, complete: false).HasTitle);
        Assert.False(PdfFirstLook.Read(empty, complete: false).HasTitle);
    }

    [Fact]
    public void Bytes_that_are_not_a_pdf_tell_nothing()
    {
        Assert.Equal(PdfFacts.Unknown, PdfFirstLook.Read(Latin1("<!doctype html><title>Sign in</title>"), complete: true));
    }

    [Theory]
    [InlineData("https://example.org/a/report.PDF", DocumentType.Pdf)]
    [InlineData("https://example.org/letter.docx?v=2", DocumentType.Word)]
    [InlineData("https://example.org/old.doc", DocumentType.Word)]
    [InlineData("https://example.org/budget.xlsx", DocumentType.Excel)]
    [InlineData("https://example.org/slides.pptx", DocumentType.PowerPoint)]
    [InlineData("https://example.org/page.html", null)]
    [InlineData("https://example.org/pdf", null)]
    [InlineData("https://example.org/files.pdf/", null)]
    public void The_type_comes_from_the_extension(string url, DocumentType? type)
    {
        Assert.Equal(type, ScanDocument.TypeOf(new Uri(url)));
    }

    [Theory]
    [InlineData("Annual report (PDF, 1.2 MB)", DocumentType.Pdf, true, true)]
    [InlineData("Yıllık rapor (PDF, 340 KB)", DocumentType.Pdf, true, true)]
    [InlineData("Rapport annuel (PDF, 2,5 Mo)", DocumentType.Pdf, true, true)]
    [InlineData("Budget, Excel, 12 kB", DocumentType.Excel, true, true)]
    [InlineData("Slides (PowerPoint)", DocumentType.PowerPoint, true, false)]
    [InlineData("Letter (DOCX, 800 bytes)", DocumentType.Word, true, true)]
    [InlineData("Annual report", DocumentType.Pdf, false, false)]
    [InlineData("Download PDF", DocumentType.Word, false, false)]
    [InlineData(null, DocumentType.Pdf, false, false)]
    public void A_link_text_names_the_type_and_the_size(string? text, DocumentType type, bool namesType, bool namesSize)
    {
        Assert.Equal(namesType, DocumentLinkText.NamesType(text, type));
        Assert.Equal(namesSize, DocumentLinkText.NamesSize(text));
    }

    private static byte[] Latin1(string text) => Encoding.Latin1.GetBytes(text);
}
