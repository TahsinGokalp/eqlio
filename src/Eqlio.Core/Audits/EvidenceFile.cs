namespace Eqlio.Core.Audits;

/// <summary>
/// The image types an audit accepts as evidence, told by the file's first bytes rather than by its name or the type
/// the browser sends.
/// </summary>
public static class EvidenceFile
{
    /// <summary>The largest file accepted: 10 MB.</summary>
    public const long MaxBytes = 10 * 1024 * 1024;

    public const int NameMaxLength = 255;

    /// <summary>The content type and file extension of a PNG, JPEG or WebP image; null for anything else.</summary>
    public static (string ContentType, string Extension)? Detect(ReadOnlySpan<byte> head)
    {
        if (head.Length >= 8 && head[..8].SequenceEqual((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return ("image/png", "png");
        }

        if (head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF)
        {
            return ("image/jpeg", "jpg");
        }

        if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8))
        {
            return ("image/webp", "webp");
        }

        return null;
    }

    /// <summary>A file name fit to store and show: no path, no control characters, at most 255 characters.</summary>
    public static string SafeName(string? name)
    {
        var bare = Path.GetFileName((name ?? string.Empty).Replace('\\', '/'));
        var clean = new string([.. bare.Where(c => !char.IsControl(c))]).Trim();
        if (clean.Length == 0)
        {
            return "screenshot";
        }

        return clean.Length > NameMaxLength ? clean[..NameMaxLength] : clean;
    }
}
