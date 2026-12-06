using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Eqlio.Tests.Crawling;

/// <summary>
/// Pages linking to documents: a tagged and an untagged PDF, a Word, an Excel and a PowerPoint file, a large PDF
/// that ignores ranges, a missing PDF, one on another site and one robots.txt refuses.
/// </summary>
public sealed partial class TestSite
{
    /// <summary>Size of <c>/docs/large.pdf</c>, far more than a first look reads.</summary>
    public const long LargePdfSize = 64L * 1024 * 1024;

    private long _largePdfBytesSent;

    /// <summary>Bytes of <c>/docs/large.pdf</c> written so far, in all requests.</summary>
    public long LargePdfBytesSent => Interlocked.Read(ref _largePdfBytesSent);

    /// <summary>Whether a request ever received the whole of <c>/docs/large.pdf</c>.</summary>
    public bool LargePdfSentWhole { get; private set; }

    /// <summary>
    /// A tagged PDF with a title and a language, with its catalog at the start as in a linearised file.
    /// </summary>
    public static byte[] TaggedPdf { get; } = Encoding.Latin1.GetBytes("""
        %PDF-1.7
        1 0 obj
        << /Type /Catalog /Pages 2 0 R /StructTreeRoot 3 0 R /MarkInfo << /Marked true >> /Lang (en-GB) >>
        endobj
        2 0 obj
        << /Type /Pages /Kids [] /Count 0 >>
        endobj
        3 0 obj
        << /Type /StructTreeRoot /K [] >>
        endobj
        4 0 obj
        << /Title (Annual report 2026) /Producer (Test) >>
        endobj
        trailer
        << /Root 1 0 R /Info 4 0 R >>
        %%EOF
        """);

    /// <summary>
    /// An untagged PDF without a language, larger than a first look reads; its information dictionary, and with it
    /// any title, is at the end.
    /// </summary>
    public static byte[] UntaggedPdf { get; } = Encoding.Latin1.GetBytes(
        """
        %PDF-1.4
        1 0 obj
        << /Type /Catalog /Pages 2 0 R >>
        endobj
        2 0 obj
        << /Type /Pages /Kids [] /Count 0 >>
        endobj

        """ +
        string.Concat(Enumerable.Repeat("% padding to push the end of the file beyond the bytes read\n", 2000)) +
        """
        3 0 obj
        << /Title (Price list) >>
        endobj
        trailer
        << /Root 1 0 R /Info 3 0 R >>
        %%EOF
        """);

    public void ResetDocuments()
    {
        Interlocked.Exchange(ref _largePdfBytesSent, 0);
        LargePdfSentWhole = false;
    }

    private void MapDocumentPages()
    {
        _app.MapGet("/documents", () => Page("Documents", """
            <ul>
              <li><a href="/docs/annual-report.pdf">Annual report (PDF, 1 KB)</a></li>
              <li><a href="/docs/price-list.pdf">Price list</a></li>
              <li><a href="/docs/letter.docx"><img src="/pixel.png" alt="Letter template"></a></li>
              <li><a href="/docs/budget.xlsx" aria-label="Budget, Excel, 12 KB">Budget</a></li>
              <li><a href="/docs/slides.pptx">Slides</a> <a href="/docs/slides.pptx#page=2">Slides again</a></li>
              <li><a href="/docs/large.pdf">Large brochure</a></li>
              <li><a href="/docs/missing.pdf">Old brochure</a></li>
              <li><a href="https://example.org/manual.pdf">Manual</a></li>
              <li><a href="/private/hidden.pdf">Hidden</a></li>
              <li><a href="/documents/more">More documents</a></li>
            </ul>
            """));
        _app.MapGet("/documents/more", () => Page("More documents", """
            <p><a href="/docs/annual-report.pdf">The annual report</a> and <a href="../docs/letter.docx">the letter</a>.</p>
            """));

        _app.MapMethods("/docs/annual-report.pdf", ["GET", "HEAD"], () => Results.Bytes(TaggedPdf, "application/pdf", enableRangeProcessing: true));
        _app.MapMethods("/docs/price-list.pdf", ["GET", "HEAD"], () => Results.Bytes(UntaggedPdf, "application/pdf", enableRangeProcessing: true));
        _app.MapMethods("/docs/letter.docx", ["GET", "HEAD"], () => Results.Bytes(
            new byte[2048], "application/vnd.openxmlformats-officedocument.wordprocessingml.document"));
        // GET only: a HEAD request is refused with 405, and the size comes from a one-byte range instead.
        _app.MapGet("/docs/budget.xlsx", () => Results.Bytes(
            new byte[12 * 1024], "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", enableRangeProcessing: true));
        _app.MapMethods("/docs/slides.pptx", ["GET", "HEAD"], () => Results.Bytes(
            new byte[4096], "application/vnd.openxmlformats-officedocument.presentationml.presentation"));

        // Ignores ranges and streams the whole file to whoever keeps reading.
        _app.MapMethods("/docs/large.pdf", ["GET", "HEAD"], async context =>
        {
            context.Response.ContentType = "application/pdf";
            context.Response.ContentLength = LargePdfSize;
            if (HttpMethods.IsHead(context.Request.Method))
            {
                return;
            }

            var chunk = new byte[16 * 1024];
            "%PDF-1.5\n"u8.CopyTo(chunk);
            long sent = 0;
            try
            {
                while (sent < LargePdfSize)
                {
                    await context.Response.Body.WriteAsync(chunk, context.RequestAborted);
                    sent += chunk.Length;
                    Interlocked.Add(ref _largePdfBytesSent, chunk.Length);
                }

                LargePdfSentWhole = true;
            }
            catch (Exception exception) when (exception is OperationCanceledException or IOException or InvalidOperationException)
            {
                // The reader went away.
            }
        });
    }
}
