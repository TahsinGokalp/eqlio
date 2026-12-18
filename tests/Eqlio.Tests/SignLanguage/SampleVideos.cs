using System.Buffers.Binary;
using System.Text;

namespace Eqlio.Tests.SignLanguage;

/// <summary>The smallest MP4 and WebM headers that say what the file is and how long it lasts; no frames.</summary>
internal static class SampleVideos
{
    public static byte[] Mp4(double seconds, string brand = "isom", int version = 0)
    {
        const uint timescale = 1000;
        var duration = (ulong)(seconds * timescale);
        var body = new List<byte> { (byte)version, 0, 0, 0 };
        if (version == 1)
        {
            body.AddRange(new byte[16]);
            body.AddRange(BigEndian(timescale));
            body.AddRange(BigEndian(duration));
        }
        else
        {
            body.AddRange(new byte[8]);
            body.AddRange(BigEndian(timescale));
            body.AddRange(BigEndian((uint)duration));
        }

        body.AddRange(new byte[80]);
        var ftyp = Box("ftyp", [.. Encoding.ASCII.GetBytes(brand), 0, 0, 2, 0, .. Encoding.ASCII.GetBytes("isommp41")]);
        var mdat = Box("mdat", new byte[64]);
        var moov = Box("moov", Box("mvhd", [.. body]));
        return [.. ftyp, .. mdat, .. moov];
    }

    public static byte[] Webm(double? seconds)
    {
        byte[] header = [0x42, 0x82, 0x84, .. "webm"u8];
        List<byte> info = [0x2A, 0xD7, 0xB1, 0x83, 0x0F, 0x42, 0x40];
        if (seconds is { } s)
        {
            var value = new byte[8];
            BinaryPrimitives.WriteDoubleBigEndian(value, s * 1000);
            info.AddRange([0x44, 0x89, 0x88, .. value]);
        }

        byte[] infoElement = [0x15, 0x49, 0xA9, 0x66, (byte)(0x80 | info.Count), .. info];
        byte[] cluster = [0x1F, 0x43, 0xB6, 0x75, 0x84, 0, 0, 0, 0];
        return
        [
            0x1A, 0x45, 0xDF, 0xA3, (byte)(0x80 | header.Length), .. header,
            // A segment of unknown size, as recorders write it.
            0x18, 0x53, 0x80, 0x67, 0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF,
            .. infoElement, .. cluster,
        ];
    }

    private static byte[] Box(string type, byte[] content) =>
        [.. BigEndian((uint)(content.Length + 8)), .. Encoding.ASCII.GetBytes(type), .. content];

    private static byte[] BigEndian(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    private static byte[] BigEndian(ulong value)
    {
        var bytes = new byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
        return bytes;
    }
}
