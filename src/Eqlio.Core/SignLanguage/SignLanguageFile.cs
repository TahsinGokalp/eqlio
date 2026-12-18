using System.Buffers.Binary;
using System.Text;

namespace Eqlio.Core.SignLanguage;

/// <summary>What a stored video file is, read from its own bytes rather than its name or the type the browser sends.</summary>
/// <param name="ContentType"><c>video/mp4</c> or <c>video/webm</c>.</param>
/// <param name="Extension"><c>mp4</c> or <c>webm</c>.</param>
/// <param name="DurationSeconds">The length the file's header gives; null when it gives none (a WebM file a browser recorded, for example).</param>
public sealed record VideoFileInfo(string ContentType, string Extension, double? DurationSeconds);

/// <summary>
/// Tells MP4 and WebM video files apart from everything else, and reads their length from the header: the
/// <c>mvhd</c> box of an MP4 file, the <c>Info</c> element of a WebM file. No decoder is involved and nothing of the
/// file is played.
/// </summary>
public static class SignLanguageFile
{
    /// <summary>The bytes of a WebM file searched for its <c>Info</c> element.</summary>
    private const int WebmHeadBytes = 1024 * 1024;

    // ISO base media brands of video files browsers play. QuickTime ("qt  ") and image formats in the same container
    // (AVIF, HEIF) are left out.
    private static readonly HashSet<string> Mp4Brands =
    [
        "isom", "iso2", "iso3", "iso4", "iso5", "iso6", "iso7", "iso8", "iso9", "mp41", "mp42", "avc1", "dash", "M4V ", "M4VH",
        "M4VP", "mmp4", "f4v ", "cmfc", "cmf2",
    ];

    /// <summary>The file's type and length, or null when it is neither an MP4 nor a WebM video.</summary>
    public static VideoFileInfo? Read(Stream stream)
    {
        stream.Position = 0;
        Span<byte> head = stackalloc byte[12];
        if (stream.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) < head.Length)
        {
            return null;
        }

        if (head[4..8].SequenceEqual("ftyp"u8))
        {
            return ReadMp4(stream);
        }

        if (head[..4].SequenceEqual((ReadOnlySpan<byte>)[0x1A, 0x45, 0xDF, 0xA3]))
        {
            return ReadWebm(stream);
        }

        return null;
    }

    private static VideoFileInfo? ReadMp4(Stream stream)
    {
        var length = stream.Length;
        long position = 0;
        var first = true;
        while (position + 8 <= length)
        {
            if (Box(stream, position, length) is not var (type, start, end))
            {
                return null;
            }

            if (first)
            {
                if (type != "ftyp" || end - start < 4)
                {
                    return null;
                }

                stream.Position = start;
                Span<byte> brand = stackalloc byte[4];
                stream.ReadExactly(brand);
                if (!Mp4Brands.Contains(Encoding.ASCII.GetString(brand)))
                {
                    return null;
                }

                first = false;
            }
            else if (type == "moov")
            {
                return ReadMovieHeader(stream, start, end) is { } duration
                    ? new VideoFileInfo("video/mp4", "mp4", duration)
                    : null;
            }

            position = end;
        }

        // A file without a movie header cannot be played.
        return null;
    }

    /// <summary>The box at <paramref name="position"/>: its type and where its content starts and ends.</summary>
    private static (string Type, long Start, long End)? Box(Stream stream, long position, long limit)
    {
        Span<byte> header = stackalloc byte[16];
        stream.Position = position;
        if (stream.ReadAtLeast(header[..8], 8, throwOnEndOfStream: false) < 8)
        {
            return null;
        }

        long size = BinaryPrimitives.ReadUInt32BigEndian(header);
        var type = Encoding.ASCII.GetString(header[4..8]);
        var start = position + 8;
        if (size == 1)
        {
            if (stream.ReadAtLeast(header[8..16], 8, throwOnEndOfStream: false) < 8)
            {
                return null;
            }

            size = (long)Math.Min(BinaryPrimitives.ReadUInt64BigEndian(header[8..16]), long.MaxValue);
            start += 8;
        }
        else if (size == 0)
        {
            size = limit - position;
        }

        var end = position + size;
        return size < start - position || end > limit ? null : (type, start, end);
    }

    private static double? ReadMovieHeader(Stream stream, long start, long end)
    {
        var position = start;
        while (position + 8 <= end)
        {
            if (Box(stream, position, end) is not var (type, content, next))
            {
                return null;
            }

            if (type == "mvhd")
            {
                Span<byte> body = stackalloc byte[32];
                stream.Position = content;
                var read = stream.ReadAtLeast(body, body.Length, throwOnEndOfStream: false);
                if (read < 20)
                {
                    return null;
                }

                var version = body[0];
                uint timescale;
                ulong duration;
                if (version == 1)
                {
                    if (read < 32)
                    {
                        return null;
                    }

                    timescale = BinaryPrimitives.ReadUInt32BigEndian(body[20..24]);
                    duration = BinaryPrimitives.ReadUInt64BigEndian(body[24..32]);
                }
                else
                {
                    timescale = BinaryPrimitives.ReadUInt32BigEndian(body[12..16]);
                    duration = BinaryPrimitives.ReadUInt32BigEndian(body[16..20]);
                }

                // All ones means the length is not known.
                return timescale == 0 || duration == uint.MaxValue || duration == ulong.MaxValue ? null : (double)duration / timescale;
            }

            position = next;
        }

        return null;
    }

    private static VideoFileInfo? ReadWebm(Stream stream)
    {
        stream.Position = 0;
        var buffer = new byte[(int)Math.Min(stream.Length, WebmHeadBytes)];
        stream.ReadExactly(buffer);
        var data = (ReadOnlySpan<byte>)buffer;

        var position = 0;
        if (Element(data, ref position) is not var (id, size) || id != 0x1A45DFA3)
        {
            return null;
        }

        var headerEnd = (int)Math.Min(data.Length, position + size);
        string? docType = null;
        while (position < headerEnd && Element(data, ref position) is var (childId, childSize))
        {
            var childEnd = (int)Math.Min(headerEnd, position + childSize);
            if (childId == 0x4282)
            {
                docType = Encoding.ASCII.GetString(data[position..childEnd]).TrimEnd('\0');
            }

            position = childEnd;
        }

        if (docType != "webm")
        {
            return null;
        }

        position = headerEnd;
        if (Element(data, ref position) is not var (segmentId, segmentSize) || segmentId != 0x18538067)
        {
            return null;
        }

        var segmentEnd = (int)Math.Min(data.Length, position + segmentSize);
        while (position < segmentEnd && Element(data, ref position) is var (childId, childSize))
        {
            if (childId == 0x1549A966)
            {
                var infoEnd = (int)Math.Min(segmentEnd, position + childSize);
                return new VideoFileInfo("video/webm", "webm", ReadWebmInfo(data[position..infoEnd]));
            }

            // Clusters hold the frames; the header elements come before them.
            if (childId == 0x1F43B675)
            {
                break;
            }

            position = (int)Math.Min(segmentEnd, position + childSize);
        }

        return new VideoFileInfo("video/webm", "webm", null);
    }

    private static double? ReadWebmInfo(ReadOnlySpan<byte> info)
    {
        ulong scale = 1_000_000;
        double? duration = null;
        var position = 0;
        while (position < info.Length && Element(info, ref position) is var (id, size))
        {
            var end = (int)Math.Min(info.Length, position + size);
            var value = info[position..end];
            if (id == 0x2AD7B1 && value.Length is > 0 and <= 8)
            {
                scale = 0;
                foreach (var b in value)
                {
                    scale = (scale << 8) | b;
                }
            }
            else if (id == 0x4489)
            {
                duration = value.Length switch
                {
                    4 => BinaryPrimitives.ReadSingleBigEndian(value),
                    8 => BinaryPrimitives.ReadDoubleBigEndian(value),
                    _ => null,
                };
            }

            position = end;
        }

        return duration is { } units && double.IsFinite(units) && units >= 0 ? units * scale / 1e9 : null;
    }

    /// <summary>Reads an element's id (with its length marker, as the specification writes ids) and size.</summary>
    private static (long Id, long Size)? Element(ReadOnlySpan<byte> data, ref int position)
    {
        if (VarInt(data, ref position, keepMarker: true) is not { } id || VarInt(data, ref position, keepMarker: false) is not { } size)
        {
            return null;
        }

        return (id, size);
    }

    private static long? VarInt(ReadOnlySpan<byte> data, ref int position, bool keepMarker)
    {
        if (position >= data.Length || data[position] == 0)
        {
            return null;
        }

        var first = data[position];
        var length = System.Numerics.BitOperations.LeadingZeroCount((uint)first) - 23;
        if (position + length > data.Length)
        {
            return null;
        }

        long value = keepMarker ? first : first & (0xFF >> length);
        var unknown = !keepMarker && value == (0xFF >> length);
        for (var i = 1; i < length; i++)
        {
            var b = data[position + i];
            value = (value << 8) | b;
            unknown &= b == 0xFF;
        }

        position += length;

        // An unknown size runs to the end of what was read.
        return unknown ? long.MaxValue / 2 : value;
    }
}
