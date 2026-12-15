using Eqlio.Core.Documents.AudioVersions;

namespace Eqlio.Tests.AudioVersions;

public sealed class DocumentTextTests
{
    [Fact]
    public void A_pdf_is_split_into_sections_by_its_headings_without_its_running_header_and_page_numbers()
    {
        var result = DocumentText.FromPdf(SamplePdfs.WithHeadings());

        Assert.Null(result.Problem);
        Assert.Equal("Annual report", result.Title);
        Assert.Equal(
            [("Annual report 2026", 1), ("Services", 2), ("Contact", 2)],
            result.Sections.Select(s => (s.Heading, s.Level)).ToList());
        Assert.Equal(
            "Our library opened two new reading rooms this year. Visitors can borrow books for four weeks. The opening hours did not change.",
            result.Sections[0].Text);
        // The word broken at the end of a line is whole again, and the paragraph carried over to the next page is one.
        Assert.Equal(
            "We lend books, films and games. Members may reserve up to ten items online. The reading rooms have quiet desks and a children's corner with picture books. Group visits are welcome when booked in advance by phone or by e-mail.",
            result.Sections[1].Text);
        var all = string.Join(" ", result.Sections.Select(s => s.Heading + " " + s.Text));
        Assert.DoesNotContain("City Library", all);
        Assert.DoesNotContain("Page 1", all);
        Assert.Empty(result.ImageOnlyPages);
    }

    [Fact]
    public void A_scanned_pdf_is_refused_as_scanned_and_an_empty_one_as_without_text()
    {
        Assert.Equal(ExtractionProblem.Scanned, DocumentText.FromPdf(SamplePdfs.Scanned()).Problem);
        Assert.Equal(ExtractionProblem.NoText, DocumentText.FromPdf(SamplePdfs.Empty()).Problem);
        Assert.Equal(ExtractionProblem.Unreadable, DocumentText.FromPdf("not a pdf at all"u8.ToArray()).Problem);
    }

    [Fact]
    public void Html_gives_its_headings_and_paragraphs_without_navigation_scripts_or_footer()
    {
        var result = DocumentText.FromHtml("""
            <!doctype html><html lang="de"><head><title>Öffnungszeiten &amp; Kontakt</title><style>p{}</style></head>
            <body><nav><a href="/">Start</a></nav><header>Stadtbibliothek</header>
            <main><h1>Öffnungszeiten</h1><p>Wir haben von <strong>Montag</strong> bis Freitag geöffnet.</p>
            <script>alert(1)</script><!-- a note -->
            <h2>Kontakt</h2><ul><li>Telefon: 030 123</li><li>E-Mail: info@example.org</li></ul></main>
            <footer>Impressum</footer></body></html>
            """);

        Assert.Equal("de", result.Language);
        Assert.Equal("Öffnungszeiten & Kontakt", result.Title);
        Assert.Equal([("Öffnungszeiten", 1), ("Kontakt", 2)], result.Sections.Select(s => (s.Heading, s.Level)).ToList());
        Assert.Equal("Wir haben von Montag bis Freitag geöffnet.", result.Sections[0].Text);
        Assert.Equal("Telefon: 030 123\n\nE-Mail: info@example.org", result.Sections[1].Text);
    }

    [Fact]
    public void Markdown_gives_its_headings_and_plain_text()
    {
        var result = DocumentText.FromMarkdown("""
            Giriş metni burada.

            # Başvuru
            Formu **doldurun** ve [buradan](https://example.org) gönderin.
            Ikinci satır.

            Alt başlık
            ----------
            - Kimlik
            - Fotoğraf ![resim](a.png)
            """);

        Assert.Equal([(null, 1), ("Başvuru", 1), ("Alt başlık", 2)], result.Sections.Select(s => (s.Heading, s.Level)).ToList());
        Assert.Equal("Giriş metni burada.", result.Sections[0].Text);
        Assert.Equal("Formu doldurun ve buradan gönderin. Ikinci satır.", result.Sections[1].Text);
        Assert.Equal("Kimlik\n\nFotoğraf", result.Sections[2].Text);
    }

    [Fact]
    public void Plain_text_is_one_section_of_paragraphs()
    {
        var result = DocumentText.FromText("First line\nsame paragraph.\n\nSecond paragraph.");
        Assert.Equal([new AudioSection(null, 1, "First line same paragraph.\n\nSecond paragraph.")], result.Sections);
        Assert.Equal(ExtractionProblem.NoText, DocumentText.FromText("  \n ").Problem);
    }

    [Theory]
    [InlineData("Dr. Smith arrived. He sat down! Was he late? No.", new[] { "Dr. Smith arrived.", "He sat down!", "Was he late?", "No." })]
    [InlineData("Toplantı 3. katta yapılacak. Prof. Dr. Ayşe Kaya katılacak vb. kişiler de gelecek. Sonra çay içildi.",
        new[] { "Toplantı 3. katta yapılacak.", "Prof. Dr. Ayşe Kaya katılacak vb. kişiler de gelecek.", "Sonra çay içildi." })]
    [InlineData("Wir öffnen am 3. Mai, z. B. um 9 Uhr. Bitte kommen Sie pünktlich.", new[] { "Wir öffnen am 3. Mai, z. B. um 9 Uhr.", "Bitte kommen Sie pünktlich." })]
    [InlineData("He said \"Stop.\" Then he left.", new[] { "He said \"Stop.\"", "Then he left." })]
    [InlineData("Version 2.5 is out. See www.example.org for more.", new[] { "Version 2.5 is out.", "See www.example.org for more." })]
    public void Sentences_are_split_at_their_end_but_not_at_abbreviations_initials_or_ordinals(string text, string[] expected) =>
        Assert.Equal(expected, Sentences.Split(text));

    [Fact]
    public void Reading_units_are_each_heading_then_the_sentences_of_its_section()
    {
        var units = Sentences.Of([new AudioSection(null, 1, "Intro. More."), new AudioSection("Next", 2, "One.\n\nTwo.")]);
        Assert.Equal(
            [(0, 0, false, 0, "Intro."), (1, 0, false, 0, "More."), (2, 1, true, -1, "Next"), (3, 1, false, 0, "One."), (4, 1, false, 1, "Two.")],
            units.Select(u => (u.Index, u.Section, u.IsHeading, u.Paragraph, u.Text)).ToList());
    }
}
