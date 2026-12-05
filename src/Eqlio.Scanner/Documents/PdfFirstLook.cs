using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Eqlio.Core.Documents;

namespace Eqlio.Scanner.Documents;

/// <summary>What the first bytes of a PDF tell; null means they did not tell.</summary>
public sealed record PdfFacts(bool? Tagged, bool? HasTitle, bool? HasLanguage, string? Language)
{
    public static readonly PdfFacts Unknown = new(null, null, null, null);
}

/// <summary>
/// A light first look at a PDF from its first bytes only: is it tagged, does it name a title and a language. The
/// document catalog says the first and the last; a linearised file ("fast web view") keeps it at the start, other
/// files often at the end, beyond the bytes read. Whatever is not seen stays unknown, unless the whole file was read.
/// </summary>
/// <remarks>
/// Object streams (PDF 1.5) inside the bytes are inflated, as the catalog is often compressed in one. Nothing else is
/// parsed: this is a hint for the document list, not a check of the file.
/// </remarks>
public static partial class PdfFirstLook
{
    /// <summary>Most bytes inflated from compressed object streams, in total.</summary>
    private const int MaxInflated = 1024 * 1024;

    /// <param name="bytes">The first bytes of the file.</param>
    /// <param name="complete">Whether <paramref name="bytes"/> is the whole file, so that what is missing is missing.</param>
    public static PdfFacts Read(ReadOnlySpan<byte> bytes, bool complete)
    {
        var raw = Encoding.Latin1.GetString(bytes);
        var header = raw.IndexOf("%PDF-", StringComparison.Ordinal);
        if (header < 0 || header > 1024)
        {
            return PdfFacts.Unknown;
        }

        var text = raw + "\n" + InflateObjectStreams(raw, bytes);
        var encrypted = EncryptEntry().IsMatch(text);

        bool? tagged = null;
        bool? hasLanguage = null;
        string? language = null;
        var catalog = FindCatalog(text);
        if (catalog is not null)
        {
            tagged = catalog.Contains("/StructTreeRoot", StringComparison.Ordinal);
            var lang = LangEntry().Match(catalog);
            hasLanguage = lang.Success && !IsEmptyString(lang.Groups["value"].Value);
            if (hasLanguage == true && !encrypted)
            {
                language = DecodeString(lang.Groups["value"].Value);
            }
        }
        else if (text.Contains("/StructTreeRoot", StringComparison.Ordinal))
        {
            // The catalog is not in the bytes read, but the structure tree's root is.
            tagged = true;
        }
        else if (complete)
        {
            tagged = false;
            hasLanguage = false;
        }

        bool? hasTitle = null;
        var title = TitleEntry().Match(text);
        var xmpTitle = XmpTitle().Match(text);
        if ((title.Success && !IsEmptyString(title.Groups["value"].Value)) ||
            (xmpTitle.Success && XmlTags().Replace(xmpTitle.Groups["value"].Value, string.Empty).Trim().Length > 0))
        {
            hasTitle = true;
        }
        else if (complete || title.Success)
        {
            // An empty title is as good as none.
            hasTitle = false;
        }

        if (complete)
        {
            tagged ??= false;
            hasLanguage ??= false;
        }

        if (language is { Length: > ScanDocument.LanguageMaxLength })
        {
            language = language[..ScanDocument.LanguageMaxLength];
        }

        return new PdfFacts(tagged, hasTitle, hasLanguage, string.IsNullOrWhiteSpace(language) ? null : language.Trim());
    }

    /// <summary>The dictionary of the document catalog, or null when it is not in the text.</summary>
    private static string? FindCatalog(string text)
    {
        foreach (Match match in CatalogType().Matches(text))
        {
            var start = OpeningOf(text, match.Index);
            if (start < 0)
            {
                continue;
            }

            var end = ClosingOf(text, start);
            if (end > start)
            {
                return text[start..end];
            }
        }

        return null;
    }

    /// <summary>The <c>&lt;&lt;</c> that opens the dictionary around <paramref name="index"/>.</summary>
    private static int OpeningOf(string text, int index)
    {
        var depth = 0;
        for (var i = index - 1; i > 0 && index - i < 64 * 1024; i--)
        {
            if (text[i] == '>' && text[i - 1] == '>')
            {
                depth++;
                i--;
            }
            else if (text[i] == '<' && text[i - 1] == '<')
            {
                if (depth == 0)
                {
                    return i - 1;
                }

                depth--;
                i--;
            }
        }

        return -1;
    }

    /// <summary>The index just after the <c>&gt;&gt;</c> that closes the dictionary opened at <paramref name="start"/>.</summary>
    private static int ClosingOf(string text, int start)
    {
        var depth = 0;
        for (var i = start; i < text.Length - 1 && i - start < 64 * 1024; i++)
        {
            if (text[i] == '<' && text[i + 1] == '<')
            {
                depth++;
                i++;
            }
            else if (text[i] == '>' && text[i + 1] == '>')
            {
                depth--;
                i++;
                if (depth == 0)
                {
                    return i + 1;
                }
            }
        }

        return -1;
    }

    /// <summary>Inflates the object streams (and metadata streams) that lie wholly inside the bytes read.</summary>
    private static string InflateObjectStreams(string raw, ReadOnlySpan<byte> bytes)
    {
        var result = new StringBuilder();
        var budget = MaxInflated;
        foreach (Match match in StreamStart().Matches(raw))
        {
            var dictionary = match.Groups["dict"].Value;
            if (!ObjectStreamType().IsMatch(dictionary) || !dictionary.Contains("/FlateDecode", StringComparison.Ordinal))
            {
                continue;
            }

            var dataStart = match.Index + match.Length;
            var dataEnd = raw.IndexOf("endstream", dataStart, StringComparison.Ordinal);
            if (dataEnd < 0 || budget <= 0)
            {
                // The rest of the stream is beyond the bytes read.
                continue;
            }

            try
            {
                using var input = new MemoryStream(bytes[dataStart..dataEnd].ToArray());
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                var buffer = new byte[Math.Min(budget, 256 * 1024)];
                var length = 0;
                int read;
                while (length < buffer.Length && (read = zlib.Read(buffer, length, buffer.Length - length)) > 0)
                {
                    length += read;
                }

                budget -= length;
                result.Append(Encoding.Latin1.GetString(buffer, 0, length)).Append('\n');
            }
            catch (InvalidDataException)
            {
                // A cut or damaged stream tells nothing.
            }
        }

        return result.ToString();
    }

    private static bool IsEmptyString(string value)
    {
        var inner = value.Length >= 2 ? value[1..^1] : string.Empty;
        return value.StartsWith('<')
            ? inner.Trim().Length == 0 || inner.Trim().Equals("FEFF", StringComparison.OrdinalIgnoreCase)
            : inner.Trim().Length == 0;
    }

    /// <summary>A PDF literal <c>(…)</c> or hexadecimal <c>&lt;…&gt;</c> string as text; UTF-16 when it starts with a byte order mark.</summary>
    private static string DecodeString(string value)
    {
        byte[] data;
        if (value.StartsWith('<'))
        {
            var hex = new string(value[1..^1].Where(Uri.IsHexDigit).ToArray());
            if (hex.Length % 2 == 1)
            {
                hex += "0";
            }

            data = Convert.FromHexString(hex);
        }
        else
        {
            data = Encoding.Latin1.GetBytes(value[1..^1].Replace("\\(", "(").Replace("\\)", ")").Replace("\\\\", "\\"));
        }

        return data is [0xFE, 0xFF, ..] ? Encoding.BigEndianUnicode.GetString(data, 2, data.Length - 2) : Encoding.Latin1.GetString(data);
    }

    [GeneratedRegex(@"/Type\s*/Catalog\b")]
    private static partial Regex CatalogType();

    [GeneratedRegex(@"/Lang\s*(?<value>\((?:\\.|[^\\)])*\)|<[0-9A-Fa-f\s]*>)")]
    private static partial Regex LangEntry();

    [GeneratedRegex(@"/Title\s*(?<value>\((?:\\.|[^\\)])*\)|<[0-9A-Fa-f\s]*>)")]
    private static partial Regex TitleEntry();

    [GeneratedRegex(@"<dc:title\b[^>]*>(?<value>.*?)</dc:title>", RegexOptions.Singleline)]
    private static partial Regex XmpTitle();

    [GeneratedRegex(@"<[^>]*>")]
    private static partial Regex XmlTags();

    [GeneratedRegex(@"/Encrypt\s+\d+\s+\d+\s+R")]
    private static partial Regex EncryptEntry();

    [GeneratedRegex(@"<<(?<dict>(?:(?!stream\b).){0,2000}?)>>\s*stream\r?\n", RegexOptions.Singleline)]
    private static partial Regex StreamStart();

    [GeneratedRegex(@"/Type\s*/ObjStm\b")]
    private static partial Regex ObjectStreamType();
}
