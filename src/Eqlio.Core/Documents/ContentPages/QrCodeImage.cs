using System.Collections;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using QRCoder;

namespace Eqlio.Core.Documents.ContentPages;

/// <summary>The error correction level of a QR code: how much of it may be damaged or covered and still be read.</summary>
public enum QrErrorCorrection
{
    /// <summary>About 7%.</summary>
    L,

    /// <summary>About 15%.</summary>
    M,

    /// <summary>About 25%; the default for print.</summary>
    Q,

    /// <summary>About 30%.</summary>
    H,
}

/// <summary>How a QR code is drawn: its error correction, a frame around it and the lines of text under it.</summary>
/// <param name="Caption">A short text under the code ("Audio and sign-language version"), up to <see cref="QrCodeImage.CaptionMaxLength"/> characters.</param>
/// <param name="Address">The address the code holds, written under it for people who type it.</param>
public sealed record QrCodeStyle(QrErrorCorrection Level, bool Frame, string? Caption, string? Address);

/// <summary>
/// A QR code that holds an address, drawn dark on light with its quiet zone of four modules: as SVG, with an optional
/// frame and lines of text under it, and as PNG (code and frame only; text needs a font, which the SVG leaves to the
/// device that shows or prints it).
/// </summary>
public static class QrCodeImage
{
    public const int CaptionMaxLength = 60;

    /// <summary>The light margin around the code, in modules, that readers need to find it.</summary>
    public const int QuietZone = 4;

    public const int PngMaxPixels = 4000;

    private const int CaptionLineLength = 22;

    /// <summary>The code's modules without the quiet zone, row by row; true is dark.</summary>
    public static bool[][] Modules(string text, QrErrorCorrection level)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, level switch
        {
            QrErrorCorrection.L => QRCodeGenerator.ECCLevel.L,
            QrErrorCorrection.M => QRCodeGenerator.ECCLevel.M,
            QrErrorCorrection.H => QRCodeGenerator.ECCLevel.H,
            _ => QRCodeGenerator.ECCLevel.Q,
        });

        // QRCoder's matrix carries a quiet zone of four modules on every side.
        var matrix = data.ModuleMatrix;
        var size = matrix.Count - 8;
        var rows = new bool[size][];
        for (var y = 0; y < size; y++)
        {
            BitArray row = matrix[y + 4];
            rows[y] = new bool[size];
            for (var x = 0; x < size; x++)
            {
                rows[y][x] = row[x + 4];
            }
        }

        return rows;
    }

    /// <summary>The caption broken into lines of about 22 characters at spaces, at most three.</summary>
    public static IReadOnlyList<string> CaptionLines(string? caption)
    {
        if (string.IsNullOrWhiteSpace(caption))
        {
            return [];
        }

        var lines = new List<string>();
        var line = new StringBuilder();
        foreach (var word in caption.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.Length > 0 && line.Length + 1 + word.Length > CaptionLineLength)
            {
                lines.Add(line.ToString());
                line.Clear();
            }

            line.Append(line.Length > 0 ? " " : string.Empty).Append(word);
        }

        if (line.Length > 0)
        {
            lines.Add(line.ToString());
        }

        return lines.Count <= 3 ? lines : [lines[0], lines[1], string.Join(' ', lines.Skip(2))];
    }

    /// <summary>The code as an SVG document in module units, which scales to any print size without loss.</summary>
    public static string Svg(string text, QrCodeStyle style)
    {
        var modules = Modules(text, style.Level);
        var size = modules.Length;
        var width = size + 2 * QuietZone;
        var captionLines = CaptionLines(style.Caption);
        var address = string.IsNullOrWhiteSpace(style.Address) ? null : style.Address.Trim();

        // Text goes under the quiet zone, never into it.
        var captionSize = width / 13.0;
        var addressSize = width / 20.0;
        var textHeight = captionLines.Count * captionSize * 1.25 + (address is null ? 0 : addressSize * 1.5);
        var height = width + (textHeight > 0 ? textHeight + 1.5 : 0) + (style.Frame && textHeight > 0 ? 1 : 0);
        string N(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
        string E(string value) => WebUtility.HtmlEncode(value);

        var label = string.Join(" ", new[] { style.Caption?.Trim(), address ?? text }.Where(s => !string.IsNullOrEmpty(s)));
        var svg = new StringBuilder();
        svg.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {N(width)} {N(height)}\" width=\"{N(width * 8)}\" height=\"{N(height * 8)}\" role=\"img\" aria-label=\"{E("QR code: " + label)}\" shape-rendering=\"crispEdges\">");
        svg.Append($"<title>{E("QR code: " + label)}</title>");
        svg.Append($"<rect width=\"{N(width)}\" height=\"{N(height)}\" fill=\"#ffffff\"/>");
        if (style.Frame)
        {
            svg.Append($"<rect x=\"0.25\" y=\"0.25\" width=\"{N(width - 0.5)}\" height=\"{N(height - 0.5)}\" rx=\"1.5\" fill=\"none\" stroke=\"#000000\" stroke-width=\"0.5\" shape-rendering=\"geometricPrecision\"/>");
        }

        svg.Append("<path fill=\"#000000\" d=\"");
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                if (!modules[y][x])
                {
                    continue;
                }

                // Runs of dark modules in a row become one rectangle.
                var run = 1;
                while (x + run < size && modules[y][x + run])
                {
                    run++;
                }

                svg.Append($"M{x + QuietZone} {y + QuietZone}h{run}v1h-{run}z");
                x += run - 1;
            }
        }

        svg.Append("\"/>");

        var baseline = (double)width;
        const string font = "font-family=\"Arial, Helvetica, sans-serif\" text-anchor=\"middle\" fill=\"#000000\"";
        foreach (var line in captionLines)
        {
            baseline += captionSize * 1.25;
            svg.Append($"<text x=\"{N(width / 2.0)}\" y=\"{N(baseline - captionSize * 0.25)}\" font-size=\"{N(captionSize)}\" font-weight=\"700\" {font}{FitWidth(line, captionSize, width)}>{E(line)}</text>");
        }

        if (address is not null)
        {
            baseline += addressSize * 1.5;
            svg.Append($"<text x=\"{N(width / 2.0)}\" y=\"{N(baseline - addressSize * 0.4)}\" font-size=\"{N(addressSize)}\" {font}{FitWidth(address, addressSize, width)}>{E(address)}</text>");
        }

        svg.Append("</svg>");
        return svg.ToString();

        // A line that may be wider than the code is squeezed to its width instead of being cut off.
        string FitWidth(string line, double fontSize, int available) =>
            line.Length * fontSize * 0.56 > available - 2
                ? $" textLength=\"{N(available - 2)}\" lengthAdjust=\"spacingAndGlyphs\""
                : string.Empty;
    }

    /// <summary>
    /// The code as a greyscale PNG about <paramref name="pixels"/> wide (whole pixels per module, so its edges stay
    /// sharp), with its quiet zone and, if asked, the frame. Text is in the SVG only.
    /// </summary>
    public static byte[] Png(string text, QrErrorCorrection level, bool frame, int pixels)
    {
        var modules = Modules(text, level);
        var width = modules.Length + 2 * QuietZone;
        var scale = Math.Max(1, Math.Min(pixels, PngMaxPixels) / width);
        var side = width * scale;
        var image = new byte[side * side];
        Array.Fill(image, (byte)0xFF);
        for (var y = 0; y < modules.Length; y++)
        {
            for (var x = 0; x < modules.Length; x++)
            {
                if (!modules[y][x])
                {
                    continue;
                }

                for (var py = 0; py < scale; py++)
                {
                    Array.Fill(image, (byte)0, ((y + QuietZone) * scale + py) * side + (x + QuietZone) * scale, scale);
                }
            }
        }

        if (frame)
        {
            var thickness = Math.Max(1, scale / 2);
            for (var y = 0; y < side; y++)
            {
                for (var x = 0; x < side; x++)
                {
                    if (x < thickness || y < thickness || x >= side - thickness || y >= side - thickness)
                    {
                        image[y * side + x] = 0;
                    }
                }
            }
        }

        return EncodePng(image, side, side);
    }

    /// <summary>An 8-bit greyscale PNG of <paramref name="pixels"/>, row by row.</summary>
    private static byte[] EncodePng(byte[] pixels, int width, int height)
    {
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            for (var y = 0; y < height; y++)
            {
                zlib.WriteByte(0); // no filter
                zlib.Write(pixels, y * width, width);
            }
        }

        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var header = new byte[13];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header, width);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8; // bit depth
        header[9] = 0; // greyscale
        Chunk(png, "IHDR", header);

        // 300 dots per inch, so that print programs place it at its intended size.
        var physical = new byte[9];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(physical, 11811);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(physical.AsSpan(4), 11811);
        physical[8] = 1; // metres
        Chunk(png, "pHYs", physical);
        Chunk(png, "IDAT", compressed.ToArray());
        Chunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void Chunk(Stream stream, string type, byte[] data)
    {
        Span<byte> number = stackalloc byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        stream.Write(number);
        var typeBytes = Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);
        var crc = Crc32(Crc32(0xFFFFFFFF, typeBytes), data) ^ 0xFFFFFFFF;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(number, crc);
        stream.Write(number);
    }

    private static readonly uint[] CrcTable = Enumerable.Range(0, 256).Select(n =>
    {
        var c = (uint)n;
        for (var k = 0; k < 8; k++)
        {
            c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
        }

        return c;
    }).ToArray();

    private static uint Crc32(uint crc, byte[] data)
    {
        foreach (var b in data)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc;
    }
}
