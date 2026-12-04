using System.Buffers.Binary;
using System.IO.Compression;

namespace Eqlio.Scanner.Keyboard;

/// <summary>
/// Reads the pixels of the PNG screenshots the browser takes (8 bits per channel, RGB or RGBA, not interlaced), so two
/// screenshots of the same area can be compared without an image library.
/// </summary>
internal static class PngPixels
{
    private static ReadOnlySpan<byte> Signature => [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>The image as RGBA bytes, row by row.</summary>
    /// <exception cref="InvalidDataException">The file is not a PNG this reader understands.</exception>
    public static (int Width, int Height, byte[] Rgba) Decode(byte[] png)
    {
        if (png.Length < 8 || !png.AsSpan(0, 8).SequenceEqual(Signature))
        {
            throw new InvalidDataException("Not a PNG file.");
        }

        int width = 0, height = 0, channels = 0;
        using var data = new MemoryStream();
        var offset = 8;
        while (offset + 8 <= png.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset));
            var type = System.Text.Encoding.ASCII.GetString(png, offset + 4, 4);
            if (length < 0 || offset + 12 + length > png.Length)
            {
                throw new InvalidDataException("A PNG chunk runs past the end of the file.");
            }

            var body = png.AsSpan(offset + 8, length);
            switch (type)
            {
                case "IHDR":
                    width = BinaryPrimitives.ReadInt32BigEndian(body);
                    height = BinaryPrimitives.ReadInt32BigEndian(body[4..]);
                    var depth = body[8];
                    var colour = body[9];
                    var interlace = body[12];
                    channels = colour switch
                    {
                        2 => 3,
                        6 => 4,
                        _ => throw new InvalidDataException($"PNG colour type {colour} is not read."),
                    };
                    if (depth != 8 || interlace != 0)
                    {
                        throw new InvalidDataException("Only 8-bit, non-interlaced PNG files are read.");
                    }

                    break;
                case "IDAT":
                    data.Write(body);
                    break;
                case "IEND":
                    offset = png.Length;
                    continue;
            }

            offset += 12 + length;
        }

        if (width <= 0 || height <= 0 || channels == 0)
        {
            throw new InvalidDataException("The PNG file has no header.");
        }

        var stride = width * channels;
        var raw = new byte[(stride + 1) * height];
        data.Position = 0;
        using (var inflate = new ZLibStream(data, CompressionMode.Decompress))
        {
            inflate.ReadExactly(raw);
        }

        var pixels = new byte[stride * height];
        for (var y = 0; y < height; y++)
        {
            var filter = raw[y * (stride + 1)];
            var line = raw.AsSpan(y * (stride + 1) + 1, stride);
            var current = pixels.AsSpan(y * stride, stride);
            var previous = y > 0 ? pixels.AsSpan((y - 1) * stride, stride) : Span<byte>.Empty;
            for (var x = 0; x < stride; x++)
            {
                int left = x >= channels ? current[x - channels] : 0;
                int up = y > 0 ? previous[x] : 0;
                int upLeft = y > 0 && x >= channels ? previous[x - channels] : 0;
                current[x] = (byte)(line[x] + filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, upLeft),
                    _ => throw new InvalidDataException($"PNG filter {filter} is unknown."),
                });
            }
        }

        if (channels == 4)
        {
            return (width, height, pixels);
        }

        var rgba = new byte[width * height * 4];
        for (int i = 0, j = 0; i < pixels.Length; i += 3, j += 4)
        {
            rgba[j] = pixels[i];
            rgba[j + 1] = pixels[i + 1];
            rgba[j + 2] = pixels[i + 2];
            rgba[j + 3] = 255;
        }

        return (width, height, rgba);
    }

    /// <summary>
    /// How many pixels differ between two screenshots of the same area by more than <paramref name="tolerance"/> in a
    /// channel. Images of different sizes count every pixel of the larger one.
    /// </summary>
    public static int ChangedPixels(byte[] first, byte[] second, int tolerance = 8)
    {
        var a = Decode(first);
        var b = Decode(second);
        if (a.Width != b.Width || a.Height != b.Height)
        {
            return Math.Max(a.Width * a.Height, b.Width * b.Height);
        }

        var changed = 0;
        for (var i = 0; i < a.Rgba.Length; i += 4)
        {
            if (Math.Abs(a.Rgba[i] - b.Rgba[i]) > tolerance ||
                Math.Abs(a.Rgba[i + 1] - b.Rgba[i + 1]) > tolerance ||
                Math.Abs(a.Rgba[i + 2] - b.Rgba[i + 2]) > tolerance ||
                Math.Abs(a.Rgba[i + 3] - b.Rgba[i + 3]) > tolerance)
            {
                changed++;
            }
        }

        return changed;
    }

    private static int Paeth(int a, int b, int c)
    {
        var p = a + b - c;
        var pa = Math.Abs(p - a);
        var pb = Math.Abs(p - b);
        var pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }
}
