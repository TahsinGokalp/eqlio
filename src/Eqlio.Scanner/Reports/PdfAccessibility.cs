using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Eqlio.Core.Reports;

namespace Eqlio.Scanner.Reports;

/// <summary>
/// Adds what Chromium's tagged PDF leaves out for PDF/UA: an XMP metadata stream with the title, the language and the
/// PDF/UA identifier, and a description (<c>/Contents</c>) on every link annotation. Chromium already writes the
/// structure tree, the document language, the title and <c>DisplayDocTitle</c>.
/// </summary>
/// <remarks>
/// The changes are appended as an incremental update, so the browser's output stays as it was. Only the classic
/// cross-reference table Chromium writes is read; anything else is refused with <see cref="NotSupportedException"/>.
/// </remarks>
public static partial class PdfAccessibility
{
    private static readonly Encoding Latin1 = Encoding.Latin1;

    public static byte[] Complete(byte[] pdf, string title, string language, IReadOnlyList<ReportLink> links)
    {
        var text = Latin1.GetString(pdf);

        var startXref = StartXrefPattern().Matches(text) is { Count: > 0 } found
            ? int.Parse(found[^1].Groups[1].Value, CultureInfo.InvariantCulture)
            : throw new NotSupportedException("The PDF has no startxref.");
        if (string.CompareOrdinal(text, startXref, "xref", 0, 4) != 0)
        {
            throw new NotSupportedException("The PDF uses a cross-reference stream.");
        }

        var trailerAt = text.IndexOf("trailer", startXref, StringComparison.Ordinal);
        var trailer = trailerAt < 0 ? throw new NotSupportedException("The PDF has no trailer.") : text[trailerAt..];
        if (trailer.Contains("/Prev", StringComparison.Ordinal) || trailer.Contains("/Encrypt", StringComparison.Ordinal))
        {
            throw new NotSupportedException("The PDF was updated before or is encrypted.");
        }

        var size = int.Parse(Required(SizePattern().Match(trailer)), CultureInfo.InvariantCulture);
        var root = int.Parse(Required(RootPattern().Match(trailer)), CultureInfo.InvariantCulture);
        var info = InfoPattern().Match(trailer) is { Success: true } infoMatch ? infoMatch.Groups[1].Value : null;
        var offsets = ReadXref(text[startXref..trailerAt]);

        var descriptions = Descriptions(links);
        var changed = new SortedDictionary<int, string>();
        var bodies = new Dictionary<int, string>();
        foreach (var (number, offset) in offsets)
        {
            if (ObjectBody(text, number, offset) is not { } body || body.Contains("stream", StringComparison.Ordinal))
            {
                continue;
            }

            bodies[number] = body;
            if (body.Contains("/Subtype /Link", StringComparison.Ordinal) && !body.Contains("/Contents", StringComparison.Ordinal))
            {
                changed[number] = InsertBeforeEnd(body, $"\n/Contents {HexString(Describe(body, descriptions))}");
            }
        }

        var next = size;
        var added = new SortedDictionary<int, string>();
        WrapListBodies(bodies, changed, added, ref next);

        var catalog = bodies.GetValueOrDefault(root) ?? throw new NotSupportedException("The catalog could not be read.");
        var metadataNumber = -1;
        if (!catalog.Contains("/Metadata", StringComparison.Ordinal))
        {
            metadataNumber = next++;
            changed[root] = InsertBeforeEnd(catalog, $"\n/Metadata {metadataNumber} 0 R");
        }

        var update = new StringBuilder();
        update.Append('\n');
        var positions = new SortedDictionary<int, long>();
        // Every character written here is a single byte: object bodies were read as Latin-1, strings are hexadecimal.
        long Position() => pdf.LongLength + update.Length;
        foreach (var (number, body) in changed.Concat(added))
        {
            positions[number] = Position();
            update.Append(CultureInfo.InvariantCulture, $"{number} 0 obj\n{body}\nendobj\n");
        }

        var newSize = next;
        byte[]? xmp = null;
        if (metadataNumber > 0)
        {
            xmp = Encoding.UTF8.GetBytes(Xmp(title, language));
            positions[metadataNumber] = Position();
        }

        // The metadata stream is UTF-8, so it is written as bytes after the text before it.
        using var output = new MemoryStream(pdf.Length + 8192);
        output.Write(pdf);
        output.Write(Latin1.GetBytes(update.ToString()));
        if (xmp is not null)
        {
            output.Write(Latin1.GetBytes(string.Create(CultureInfo.InvariantCulture,
                $"{metadataNumber} 0 obj\n<</Type /Metadata\n/Subtype /XML\n/Length {xmp.Length}>>\nstream\n")));
            output.Write(xmp);
            output.Write(Latin1.GetBytes("\nendstream\nendobj\n"));
        }

        var xrefAt = output.Position;
        var xref = new StringBuilder("xref\n");
        foreach (var run in Runs(positions.Keys))
        {
            xref.Append(CultureInfo.InvariantCulture, $"{run[0]} {run.Count}\n");
            foreach (var number in run)
            {
                xref.Append(CultureInfo.InvariantCulture, $"{positions[number]:D10} 00000 n \n");
            }
        }

        xref.Append(CultureInfo.InvariantCulture, $"trailer\n<</Size {newSize}\n/Root {root} 0 R\n");
        if (info is not null)
        {
            xref.Append(CultureInfo.InvariantCulture, $"/Info {info} 0 R\n");
        }

        xref.Append(CultureInfo.InvariantCulture, $"/Prev {startXref}>>\nstartxref\n{xrefAt}\n%%EOF\n");
        output.Write(Latin1.GetBytes(xref.ToString()));
        return output.ToArray();
    }

    /// <summary>
    /// Puts the content of each list item in a list body. Chromium tags an item with a label and, unless the item holds
    /// only text, its content directly (a link, a paragraph), where PDF/UA allows only <c>Lbl</c> and <c>LBody</c>
    /// inside <c>LI</c>. The content elements are moved into a new <c>LBody</c> element, and their parent is updated.
    /// Items whose content is not made of structure elements are left as they are.
    /// </summary>
    private static void WrapListBodies(
        Dictionary<int, string> bodies, SortedDictionary<int, string> changed, SortedDictionary<int, string> added, ref int next)
    {
        foreach (var (number, body) in bodies.OrderBy(pair => pair.Key).ToList())
        {
            if (!ListItemPattern().IsMatch(body) || KidsPattern().Match(body) is not { Success: true } kidsMatch)
            {
                continue;
            }

            var kids = ReferencePattern().Matches(kidsMatch.Groups[1].Value).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).ToList();
            if (kids.Count == 0 || ReferencePattern().Replace(kidsMatch.Groups[1].Value, string.Empty).Trim().Length > 0 ||
                kids.Any(kid => !bodies.ContainsKey(kid)))
            {
                continue;
            }

            var content = kids.Where(kid => StructTypePattern().Match(bodies[kid]).Groups[1].Value is not ("Lbl" or "LBody")).ToList();
            if (content.Count == 0)
            {
                continue;
            }

            var listBody = next++;
            // The label stays where it is; the content takes the place of its first element.
            var order = new List<int>();
            foreach (var kid in kids)
            {
                if (!content.Contains(kid))
                {
                    order.Add(kid);
                }
                else if (kid == content[0])
                {
                    order.Add(listBody);
                }
            }

            changed[number] = body.Replace(kidsMatch.Value, $"/K [{References(order)}]", StringComparison.Ordinal);
            added[listBody] = $"<</Type /StructElem\n/S /LBody\n/P {number} 0 R\n/K [{References(content)}]>>";
            foreach (var kid in content)
            {
                changed[kid] = ParentPattern().Replace(bodies[kid], $"/P {listBody} 0 R", 1);
            }
        }
    }

    private static string References(IEnumerable<int> numbers) =>
        string.Join(' ', numbers.Select(n => n.ToString(CultureInfo.InvariantCulture) + " 0 R"));

    private static string Required(Match match) =>
        match.Success ? match.Groups[1].Value : throw new NotSupportedException("The PDF trailer is incomplete.");

    /// <summary>Object number → byte offset of the objects in use.</summary>
    private static Dictionary<int, int> ReadXref(string table)
    {
        var offsets = new Dictionary<int, int>();
        var lines = table.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var number = 0;
        foreach (var line in lines.Skip(1))
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2)
            {
                number = int.Parse(parts[0], CultureInfo.InvariantCulture);
            }
            else if (parts.Length == 3)
            {
                if (parts[2] == "n")
                {
                    offsets[number] = int.Parse(parts[0], CultureInfo.InvariantCulture);
                }

                number++;
            }
        }

        return offsets;
    }

    /// <summary>The dictionary of object <paramref name="number"/>: what is between <c>obj</c> and <c>endobj</c>.</summary>
    private static string? ObjectBody(string text, int number, int offset)
    {
        if (offset < 0 || offset >= text.Length)
        {
            return null;
        }

        var header = number.ToString(CultureInfo.InvariantCulture) + " 0 obj";
        if (string.CompareOrdinal(text, offset, header, 0, header.Length) != 0)
        {
            return null;
        }

        var end = text.IndexOf("endobj", offset, StringComparison.Ordinal);
        return end < 0 ? null : text[(offset + header.Length)..end].Trim();
    }

    private static string InsertBeforeEnd(string dictionary, string entry)
    {
        var end = dictionary.LastIndexOf(">>", StringComparison.Ordinal);
        return end < 0 ? throw new NotSupportedException("Not a dictionary.") : dictionary[..end] + entry + dictionary[end..];
    }

    private static Dictionary<string, string> Descriptions(IReadOnlyList<ReportLink> links)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var link in links)
        {
            map.TryAdd(link.Href, link.Text);
            if (Uri.TryCreate(link.Href, UriKind.Absolute, out var uri))
            {
                map.TryAdd(uri.AbsoluteUri, link.Text);
            }
        }

        return map;
    }

    /// <summary>The text of the report link an annotation belongs to, or where it goes if no link matches.</summary>
    private static string Describe(string annotation, Dictionary<string, string> descriptions)
    {
        if (UriPattern().Match(annotation) is { Success: true } uriMatch)
        {
            var uri = UnescapeLiteral(uriMatch.Groups[1].Value);
            if (descriptions.TryGetValue(uri, out var text) ||
                (Uri.TryCreate(uri, UriKind.Absolute, out var parsed) && descriptions.TryGetValue(parsed.AbsoluteUri, out text)))
            {
                return text;
            }

            return uri;
        }

        if (DestPattern().Match(annotation) is { Success: true } destMatch)
        {
            var name = WebUtility.UrlDecode(destMatch.Groups[1].Value.Replace('#', '%'));
            return descriptions.TryGetValue("#" + name, out var text) ? text : name;
        }

        return "Link";
    }

    private static string UnescapeLiteral(string value) =>
        LiteralEscapePattern().Replace(value, match => match.Groups[1].Value switch
        {
            "n" => "\n",
            "r" => "\r",
            "t" => "\t",
            var other => other,
        });

    /// <summary>A PDF text string: UTF-16BE with a byte order mark, written in hexadecimal.</summary>
    private static string HexString(string value) =>
        "<FEFF" + Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(value)) + ">";

    private static string Xmp(string title, string language)
    {
        static string Escape(string value) => WebUtility.HtmlEncode(value);
        return $"""
            <?xpacket begin="{'﻿'}" id="W5M0MpCehiHzreSzNTczkc9d"?>
            <x:xmpmeta xmlns:x="adobe:ns:meta/">
            <rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#">
            <rdf:Description rdf:about="" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:pdfuaid="http://www.aiim.org/pdfua/ns/id/">
            <dc:format>application/pdf</dc:format>
            <dc:title><rdf:Alt><rdf:li xml:lang="x-default">{Escape(title)}</rdf:li></rdf:Alt></dc:title>
            <dc:language><rdf:Bag><rdf:li>{Escape(language)}</rdf:li></rdf:Bag></dc:language>
            <pdfuaid:part>1</pdfuaid:part>
            </rdf:Description>
            </rdf:RDF>
            </x:xmpmeta>
            <?xpacket end="w"?>
            """;
    }

    /// <summary>Consecutive numbers grouped, for the subsections of the cross-reference table.</summary>
    private static IEnumerable<List<int>> Runs(IEnumerable<int> numbers)
    {
        List<int>? run = null;
        foreach (var number in numbers)
        {
            if (run is not null && number == run[^1] + 1)
            {
                run.Add(number);
                continue;
            }

            if (run is not null)
            {
                yield return run;
            }

            run = [number];
        }

        if (run is not null)
        {
            yield return run;
        }
    }

    [GeneratedRegex(@"startxref\s+(\d+)")]
    private static partial Regex StartXrefPattern();

    [GeneratedRegex(@"/Size\s+(\d+)")]
    private static partial Regex SizePattern();

    [GeneratedRegex(@"/Root\s+(\d+)\s+0\s+R")]
    private static partial Regex RootPattern();

    [GeneratedRegex(@"/Info\s+(\d+)\s+0\s+R")]
    private static partial Regex InfoPattern();

    [GeneratedRegex(@"/URI\s*\(((?:\\.|[^\\)])*)\)")]
    private static partial Regex UriPattern();

    [GeneratedRegex(@"/Dest\s*/([^\s/<>\[\]()]+)")]
    private static partial Regex DestPattern();

    [GeneratedRegex(@"/S\s*/LI\b")]
    private static partial Regex ListItemPattern();

    [GeneratedRegex(@"/K\s*\[([^\]]*)\]")]
    private static partial Regex KidsPattern();

    [GeneratedRegex(@"(\d+)\s+0\s+R")]
    private static partial Regex ReferencePattern();

    [GeneratedRegex(@"/S\s*/(\w+)")]
    private static partial Regex StructTypePattern();

    [GeneratedRegex(@"/P\s+\d+\s+0\s+R")]
    private static partial Regex ParentPattern();

    [GeneratedRegex(@"\\(.)")]
    private static partial Regex LiteralEscapePattern();
}
