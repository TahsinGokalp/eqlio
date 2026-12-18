using System.Buffers.Binary;
using System.IO.Compression;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Eqlio.Tests.AudioVersions;

/// <summary>Small PDF files for the audio version tests, written with the standard fonts.</summary>
public static class SamplePdfs
{
    /// <summary>
    /// Two pages with a title, two second-level headings, a running header and a page number on each page, a word
    /// broken at the end of a line and a paragraph that goes on over the page break.
    /// </summary>
    public static byte[] WithHeadings()
    {
        var builder = new PdfDocumentBuilder();
        builder.DocumentInformation.Title = "Annual report";
        var regular = builder.AddStandard14Font(Standard14Font.Helvetica);
        var bold = builder.AddStandard14Font(Standard14Font.HelveticaBold);

        var first = builder.AddPage(PageSize.A4);
        Running(first, regular, 1);
        first.AddText("Annual report 2026", 24, new PdfPoint(72, 740), bold);
        first.AddText("Our library opened two new reading rooms this year. Visitors can", 11, new PdfPoint(72, 700), regular);
        first.AddText("borrow books for four weeks. The opening hours did not change.", 11, new PdfPoint(72, 686), regular);
        first.AddText("Services", 16, new PdfPoint(72, 640), bold);
        first.AddText("We lend books, films and games. Members may reserve up to ten", 11, new PdfPoint(72, 610), regular);
        first.AddText("items online. The reading rooms have quiet desks and a children's cor-", 11, new PdfPoint(72, 596), regular);
        first.AddText("ner with picture books. Group visits are welcome when booked in", 11, new PdfPoint(72, 582), regular);

        var second = builder.AddPage(PageSize.A4);
        Running(second, regular, 2);
        second.AddText("advance by phone or by e-mail.", 11, new PdfPoint(72, 740), regular);
        second.AddText("Contact", 16, new PdfPoint(72, 700), bold);
        second.AddText("Write to us at any time. We answer within two working days.", 11, new PdfPoint(72, 670), regular);
        return builder.Build();
    }

    private static void Running(PdfPageBuilder page, PdfDocumentBuilder.AddedFont font, int number)
    {
        page.AddText("City Library - Annual report 2026", 9, new PdfPoint(72, 810), font);
        page.AddText($"Page {number} of 2", 9, new PdfPoint(270, 30), font);
    }

    /// <summary>Two pages that are images only, as a scanner makes them.</summary>
    public static byte[] Scanned()
    {
        var builder = new PdfDocumentBuilder();
        var png = Png();
        for (var i = 0; i < 2; i++)
        {
            var page = builder.AddPage(PageSize.A4);
            page.AddPng(png, new PdfRectangle(0, 0, 595, 842));
        }

        return builder.Build();
    }

    /// <summary>A page with nothing on it.</summary>
    public static byte[] Empty()
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(PageSize.A4);
        return builder.Build();
    }

    /// <summary>A 2 × 2 grey PNG image.</summary>
    public static byte[] Png()
    {
        using var output = new MemoryStream();
        output.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, 2);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), 2);
        header[8] = 8; // bit depth
        header[9] = 0; // greyscale
        Chunk(output, "IHDR", header);
        using var pixels = new MemoryStream();
        using (var zlib = new ZLibStream(pixels, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write([0, 0x80, 0x80, 0, 0x80, 0x80]);
        }

        Chunk(output, "IDAT", pixels.ToArray());
        Chunk(output, "IEND", []);
        return output.ToArray();
    }

    private static void Chunk(Stream output, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        output.Write(length);
        var typed = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        output.Write(typed);
        var crc = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(typed));
        output.Write(crc);
    }

    private static uint Crc32(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return ~crc;
    }
}
