using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;
using UglyToad.PdfPig.DocumentLayoutAnalysis.ReadingOrderDetector;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;
using UglyToad.PdfPig.Exceptions;

namespace Eqlio.Core.Documents.AudioVersions;

/// <summary>
/// Takes the text of a document apart into sections by its headings, in reading order: a PDF with a text layer, an HTML
/// page or fragment, Markdown or plain text. In a PDF, running headers, footers and page numbers are left out and
/// headings are told by their size and weight. The result is a draft that a person checks and corrects.
/// </summary>
public static partial class DocumentText
{
    /// <summary>Pages are scanned images, not text, when a document has fewer letters than this.</summary>
    private const int MinLetters = 20;

    /// <summary>The top and bottom share of a page where running headers, footers and page numbers are looked for.</summary>
    private const double MarginShare = 0.1;

    public static DocumentExtraction FromPdf(byte[] bytes)
    {
        PdfDocument document;
        try
        {
            document = PdfDocument.Open(bytes);
        }
        catch (PdfDocumentEncryptedException)
        {
            return DocumentExtraction.Failed(ExtractionProblem.Encrypted);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return DocumentExtraction.Failed(ExtractionProblem.Unreadable);
        }

        using (document)
        {
            List<Chunk> chunks;
            List<int> imageOnlyPages = [];
            var letters = 0;
            try
            {
                chunks = [];
                foreach (var page in document.GetPages())
                {
                    var pageLetters = page.Letters.Count(l => !string.IsNullOrWhiteSpace(l.Value));
                    letters += pageLetters;
                    if (pageLetters == 0)
                    {
                        if (page.GetImages().Any())
                        {
                            imageOnlyPages.Add(page.Number);
                        }

                        continue;
                    }

                    chunks.AddRange(PageChunks(page));
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                return DocumentExtraction.Failed(ExtractionProblem.Unreadable);
            }

            if (letters < MinLetters)
            {
                return DocumentExtraction.Failed(imageOnlyPages.Count > 0 ? ExtractionProblem.Scanned : ExtractionProblem.NoText);
            }

            var body = RemoveRunningText(chunks, document.NumberOfPages);
            var sections = Sectioned(body);
            if (sections.Count == 0)
            {
                return DocumentExtraction.Failed(ExtractionProblem.NoText);
            }

            var title = Clean(document.Information.Title);
            return new DocumentExtraction(
                sections,
                string.IsNullOrEmpty(title) ? sections.FirstOrDefault(s => s.Heading is not null)?.Heading : title,
                PdfLanguage(document),
                imageOnlyPages,
                null);
        }
    }

    /// <summary>The document's language from its catalogue's <c>/Lang</c> entry, if it has one.</summary>
    private static string? PdfLanguage(PdfDocument document)
    {
        try
        {
            var catalog = document.Structure.Catalog.CatalogDictionary;
            if (catalog.TryGet(UglyToad.PdfPig.Tokens.NameToken.Lang, out var token) && token is UglyToad.PdfPig.Tokens.StringToken text)
            {
                return Languages.Normalize(text.Data);
            }
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // A broken entry is no language.
        }

        return null;
    }

    /// <summary>A line of the same size and weight, or several such lines one under the other (a paragraph or a heading).</summary>
    private sealed class Chunk
    {
        public required int Page { get; init; }
        public required double PageHeight { get; init; }
        public required double Size { get; init; }
        public required bool Bold { get; init; }
        public double Top { get; set; }
        public double Bottom { get; set; }
        public List<string> Lines { get; } = [];

        public string Text => JoinLines(Lines);

        public int Length => Lines.Sum(l => l.Length);

        /// <summary>Entirely in the page's top or bottom margin.</summary>
        public bool InMargin => Bottom >= PageHeight * (1 - MarginShare) || Top <= PageHeight * MarginShare;
    }

    private static IEnumerable<Chunk> PageChunks(Page page)
    {
        var words = NearestNeighbourWordExtractor.Instance.GetWords(page.Letters);
        var blocks = DocstrumBoundingBoxes.Instance.GetBlocks(words);
        var ordered = UnsupervisedReadingOrderDetector.Instance.Get(blocks).OrderBy(b => b.ReadingOrder);
        foreach (var block in ordered)
        {
            Chunk? current = null;
            foreach (var line in block.TextLines)
            {
                var lineLetters = line.Words.SelectMany(w => w.Letters).Where(l => !string.IsNullOrWhiteSpace(l.Value)).ToList();
                if (lineLetters.Count == 0)
                {
                    continue;
                }

                var size = Math.Round(Median(lineLetters.Select(l => l.PointSize)) * 2, MidpointRounding.AwayFromZero) / 2;
                var bold = lineLetters.Count(IsBold) * 2 > lineLetters.Count;
                // PDF coordinates grow upwards; the chunk's top and bottom are measured from the page's top.
                var top = page.Height - line.BoundingBox.Top;
                var bottom = page.Height - line.BoundingBox.Bottom;
                if (current is null || current.Size != size || current.Bold != bold)
                {
                    if (current is not null)
                    {
                        yield return current;
                    }

                    current = new Chunk { Page = page.Number, PageHeight = page.Height, Size = size, Bold = bold, Top = top, Bottom = bottom };
                }

                current.Lines.Add(line.Text);
                current.Top = Math.Min(current.Top, top);
                current.Bottom = Math.Max(current.Bottom, bottom);
            }

            if (current is not null)
            {
                yield return current;
            }
        }
    }

    private static bool IsBold(Letter letter) =>
        letter.FontDetails?.IsBold == true
        || letter.FontName?.Contains("bold", StringComparison.OrdinalIgnoreCase) == true
        || letter.FontName?.Contains("black", StringComparison.OrdinalIgnoreCase) == true
        || letter.FontName?.Contains("heavy", StringComparison.OrdinalIgnoreCase) == true;

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? 0 : sorted[sorted.Count / 2];
    }

    /// <summary>
    /// Leaves out page numbers and the running headers and footers: text in a page's top or bottom margin that repeats,
    /// numbers aside, on most pages.
    /// </summary>
    private static List<Chunk> RemoveRunningText(List<Chunk> chunks, int pages)
    {
        var repeated = chunks
            .Where(c => c.InMargin)
            .GroupBy(c => RunningKey(c.Text))
            .Where(g => g.Select(c => c.Page).Distinct().Count() is var count && count >= 2 && count * 10 >= pages * 4)
            .Select(g => g.Key)
            .ToHashSet(StringComparer.Ordinal);
        return [.. chunks.Where(c => !(c.InMargin && (repeated.Contains(RunningKey(c.Text)) || PageNumber().IsMatch(c.Text))))];
    }

    private static string RunningKey(string text) => Digits().Replace(text.ToLowerInvariant(), "#").Replace(" ", string.Empty, StringComparison.Ordinal);

    /// <summary>The body text's size (the size most letters have) and the chunks above it or in bold at it are headings.</summary>
    private static List<AudioSection> Sectioned(List<Chunk> chunks)
    {
        if (chunks.Count == 0)
        {
            return [];
        }

        var bodySize = chunks.GroupBy(c => c.Size).MaxBy(g => g.Sum(c => c.Length))!.Key;
        var bodyBold = chunks.Where(c => c.Size == bodySize).GroupBy(c => c.Bold).MaxBy(g => g.Sum(c => c.Length))!.Key;

        bool IsHeading(Chunk chunk) =>
            chunk.Lines.Count <= 3
            && chunk.Length <= 200
            && chunk.Text.Any(char.IsLetter)
            && (chunk.Size >= bodySize * 1.15 || (chunk.Size >= bodySize && chunk.Bold && !bodyBold));

        var headingSizes = chunks.Where(IsHeading).Select(c => c.Size).Distinct().OrderDescending().ToList();
        int LevelOf(Chunk chunk) => Math.Min(6, headingSizes.IndexOf(chunk.Size) + 1);

        var sections = new List<AudioSection>();
        string? heading = null;
        var level = 1;
        var paragraphs = new List<string>();
        Chunk? previous = null;

        void Flush()
        {
            if (heading is not null || paragraphs.Count > 0)
            {
                sections.Add(new AudioSection(heading, level, string.Join("\n\n", paragraphs)));
            }

            paragraphs = [];
        }

        foreach (var chunk in chunks)
        {
            var text = chunk.Text;
            if (IsHeading(chunk))
            {
                // A heading broken over two chunks (two lines of the same size) stays one heading.
                if (previous is not null && IsHeading(previous) && previous.Size == chunk.Size && paragraphs.Count == 0 && heading is not null && previous.Page == chunk.Page)
                {
                    heading = Limit(heading + " " + text, AudioVersion.HeadingMaxLength);
                }
                else
                {
                    Flush();
                    heading = Limit(text, AudioVersion.HeadingMaxLength);
                    level = LevelOf(chunk);
                }
            }
            else if (paragraphs.Count > 0 && previous is not null && previous.Page != chunk.Page && !IsHeading(previous)
                     && !EndsWithStop(paragraphs[^1]) && text.Length > 0 && char.IsLower(text[0]))
            {
                // A paragraph carried over to the next page.
                paragraphs[^1] = JoinLines([paragraphs[^1], text]);
            }
            else
            {
                paragraphs.Add(text);
            }

            previous = chunk;
        }

        Flush();
        return Limited(sections);
    }

    private static bool EndsWithStop(string text) => text.Length > 0 && text[^1] is '.' or '!' or '?' or ':' or '…' or ';';

    /// <summary>Joins the lines of a paragraph, taking out the hyphen of a word broken at the end of a line.</summary>
    private static string JoinLines(IEnumerable<string> lines)
    {
        var builder = new StringBuilder();
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                var last = builder[^1];
                if (last is '-' or '­' && builder.Length > 1 && char.IsLetter(builder[^2]) && char.IsLower(line[0]))
                {
                    builder.Length--;
                }
                else
                {
                    builder.Append(' ');
                }
            }

            builder.Append(line);
        }

        return Clean(builder.ToString()) ?? string.Empty;
    }

    // HTML

    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "style", "noscript", "template", "head", "nav", "header", "footer", "aside", "svg", "math", "button", "select", "form", "iframe", "object",
    };

    private static readonly HashSet<string> Blocks = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "div", "li", "ul", "ol", "dl", "dt", "dd", "blockquote", "pre", "section", "article", "main", "figure", "figcaption",
        "table", "tr", "td", "th", "caption", "br", "hr", "address", "details", "summary", "body", "html",
    };

    /// <summary>
    /// The text of an HTML page or fragment: <c>h1</c> to <c>h6</c> start sections, other block elements paragraphs;
    /// scripts, styles, navigation, headers, footers, asides and form controls are left out. Image alternative texts are
    /// not read: the text is what the page says.
    /// </summary>
    public static DocumentExtraction FromHtml(string html)
    {
        html = Comments().Replace(html, " ");
        var language = HtmlLanguage().Match(html) is { Success: true } lang ? Languages.Normalize(WebUtility.HtmlDecode(lang.Groups["lang"].Value)) : null;
        var title = HtmlTitle().Match(html) is { Success: true } t ? Clean(WebUtility.HtmlDecode(Tags().Replace(t.Groups["title"].Value, " "))) : null;

        var sections = new List<AudioSection>();
        string? heading = null;
        var level = 1;
        var paragraphs = new List<string>();
        var text = new StringBuilder();
        int? headingLevel = null;
        var skipDepth = 0;
        string? skipping = null;

        void EndParagraph()
        {
            var value = Clean(WebUtility.HtmlDecode(text.ToString()));
            text.Clear();
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            if (headingLevel is { } h)
            {
                if (heading is not null || paragraphs.Count > 0)
                {
                    sections.Add(new AudioSection(heading, level, string.Join("\n\n", paragraphs)));
                }

                heading = Limit(value, AudioVersion.HeadingMaxLength);
                level = h;
                paragraphs = [];
            }
            else
            {
                paragraphs.Add(value);
            }
        }

        var position = 0;
        foreach (Match tag in Tags().Matches(html))
        {
            if (skipping is null)
            {
                text.Append(html, position, tag.Index - position);
            }

            position = tag.Index + tag.Length;
            var name = tag.Groups["name"].Value;
            var closing = tag.Groups["close"].Success;
            if (skipping is not null)
            {
                if (name.Equals(skipping, StringComparison.OrdinalIgnoreCase))
                {
                    skipDepth += closing ? -1 : tag.Value.EndsWith("/>", StringComparison.Ordinal) ? 0 : 1;
                    if (skipDepth == 0)
                    {
                        skipping = null;
                    }
                }

                continue;
            }

            if (!closing && Skipped.Contains(name) && !tag.Value.EndsWith("/>", StringComparison.Ordinal))
            {
                EndParagraph();
                skipping = name;
                skipDepth = 1;
                continue;
            }

            if (name.Length == 2 && name[0] is 'h' or 'H' && name[1] is >= '1' and <= '6')
            {
                EndParagraph();
                headingLevel = closing ? null : name[1] - '0';
            }
            else if (Blocks.Contains(name))
            {
                EndParagraph();
            }
            else
            {
                text.Append(' ');
            }
        }

        if (skipping is null)
        {
            text.Append(html, position, html.Length - position);
        }

        EndParagraph();
        if (heading is not null || paragraphs.Count > 0)
        {
            sections.Add(new AudioSection(heading, level, string.Join("\n\n", paragraphs)));
        }

        sections = Limited(sections);
        return sections.Count == 0
            ? DocumentExtraction.Failed(ExtractionProblem.NoText)
            : new DocumentExtraction(sections, title ?? sections.FirstOrDefault(s => s.Heading is not null)?.Heading, language, [], null);
    }

    // Markdown and plain text

    /// <summary>
    /// Markdown: ATX headings (<c># Heading</c>) and setext headings (a line underlined with <c>=</c> or <c>-</c>) start
    /// sections; emphasis, code marks, links' addresses, images and list markers are taken out of the text.
    /// </summary>
    public static DocumentExtraction FromMarkdown(string markdown)
    {
        var lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var sections = new List<AudioSection>();
        string? heading = null;
        var level = 1;
        var paragraphs = new List<string>();
        var current = new List<string>();
        var fenced = false;

        void EndParagraph()
        {
            if (current.Count > 0)
            {
                var value = Clean(string.Join(' ', current));
                if (!string.IsNullOrEmpty(value))
                {
                    paragraphs.Add(value);
                }

                current.Clear();
            }
        }

        void StartSection(string text, int headingLevel)
        {
            EndParagraph();
            if (heading is not null || paragraphs.Count > 0)
            {
                sections.Add(new AudioSection(heading, level, string.Join("\n\n", paragraphs)));
            }

            heading = Limit(Inline(text), AudioVersion.HeadingMaxLength);
            level = headingLevel;
            paragraphs = [];
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal) || line.TrimStart().StartsWith("~~~", StringComparison.Ordinal))
            {
                EndParagraph();
                fenced = !fenced;
                continue;
            }

            if (fenced)
            {
                current.Add(line);
                continue;
            }

            if (AtxHeading().Match(line) is { Success: true } atx)
            {
                StartSection(atx.Groups["text"].Value, atx.Groups["marks"].Length);
                continue;
            }

            if (i + 1 < lines.Length && line.Trim().Length > 0 && current.Count == 0 && SetextUnderline().Match(lines[i + 1]) is { Success: true } underline)
            {
                StartSection(line, underline.Value.Trim()[0] == '=' ? 1 : 2);
                i++;
                continue;
            }

            if (line.Trim().Length == 0 || HorizontalRule().IsMatch(line))
            {
                EndParagraph();
                continue;
            }

            // A list item or a quoted line is a paragraph of its own.
            if (ListMarker().IsMatch(line))
            {
                EndParagraph();
            }

            current.Add(Inline(ListMarker().Replace(line, string.Empty)));
        }

        EndParagraph();
        if (heading is not null || paragraphs.Count > 0)
        {
            sections.Add(new AudioSection(heading, level, string.Join("\n\n", paragraphs)));
        }

        sections = Limited(sections);
        return sections.Count == 0
            ? DocumentExtraction.Failed(ExtractionProblem.NoText)
            : new DocumentExtraction(sections, sections.FirstOrDefault(s => s.Heading is not null)?.Heading, null, [], null);
    }

    /// <summary>Plain text: one section, its paragraphs separated by blank lines. Headings are added when the text is checked.</summary>
    public static DocumentExtraction FromText(string text)
    {
        var paragraphs = Sentences.Paragraphs(text);
        if (paragraphs.Count == 0)
        {
            return DocumentExtraction.Failed(ExtractionProblem.NoText);
        }

        return new DocumentExtraction(Limited([new AudioSection(null, 1, string.Join("\n\n", paragraphs))]), null, null, [], null);
    }

    private static string Inline(string text)
    {
        text = MarkdownImage().Replace(text, string.Empty);
        text = MarkdownLink().Replace(text, "${text}");
        text = Tags().Replace(text, " ");
        text = EmphasisMarks().Replace(text, string.Empty);
        text = text.TrimStart('>', ' ');
        return WebUtility.HtmlDecode(text).Trim();
    }

    /// <summary>Keeps a version within the limits: sections, heading length and text length.</summary>
    private static List<AudioSection> Limited(List<AudioSection> sections)
    {
        var total = 0;
        var kept = new List<AudioSection>();
        foreach (var section in sections.Take(AudioVersion.MaxSections))
        {
            var text = Limit(section.Text, Math.Min(AudioVersion.SectionTextMaxLength, AudioVersion.MaxCharacters - total));
            total += text.Length;
            kept.Add(section with { Text = text, Level = Math.Clamp(section.Level, 1, 6) });
            if (total >= AudioVersion.MaxCharacters)
            {
                break;
            }
        }

        return kept;
    }

    private static string Limit(string text, int length) => text.Length <= length ? text : text[..Math.Max(0, length)];

    /// <summary>The text with its spaces collapsed and control characters taken out; null for nothing but space.</summary>
    private static string? Clean(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var builder = new StringBuilder(text.Length);
        var space = false;
        foreach (var c in Unligated(text).Normalize(NormalizationForm.FormC))
        {
            if (char.IsWhiteSpace(c) || char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format)
            {
                space = c is not ('­' or '​' or '‍' or '﻿') && (space || builder.Length > 0);
                continue;
            }

            if (space)
            {
                builder.Append(' ');
                space = false;
            }

            builder.Append(c);
        }

        var value = builder.ToString().Trim();
        return value.Length == 0 ? null : value;
    }

    /// <summary>
    /// Typographic ligatures (ﬀ, ﬁ, ﬂ …) as their letters: PDF text often keeps them, and speech engines and searches
    /// do not read them as the letters they stand for.
    /// </summary>
    private static string Unligated(string text)
    {
        if (!text.Any(c => c is >= '\ufb00' and <= '\ufb06'))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length + 8);
        foreach (var c in text)
        {
            builder.Append(c switch
            {
                '\ufb00' => "ff",
                '\ufb01' => "fi",
                '\ufb02' => "fl",
                '\ufb03' => "ffi",
                '\ufb04' => "ffl",
                '\ufb05' or '\ufb06' => "st",
                _ => c.ToString(),
            });
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex Digits();

    /// <summary>A page number on its own: "3", "- 3 -", "Page 3", "Sayfa 3 / 10", "Seite 3 von 10", "3 of 10".</summary>
    [GeneratedRegex(@"^[\s\-–—|]*((page|p\.|sayfa|seite|s\.|página|pagina|pagine|strona|str\.|blz\.)\s*)?\d{1,4}(\s*(/|of|von|de|di|van|z|\|)\s*\d{1,4})?[\s\-–—|]*$", RegexOptions.IgnoreCase)]
    private static partial Regex PageNumber();

    [GeneratedRegex(@"<!--.*?-->|<![^>]*>|<\?[^>]*>", RegexOptions.Singleline)]
    private static partial Regex Comments();

    [GeneratedRegex(@"<(?<close>/)?(?<name>[a-zA-Z][a-zA-Z0-9-]*)\b[^>]*>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"<html\b[^>]*\blang\s*=\s*[""']?(?<lang>[^""'\s>]+)", RegexOptions.IgnoreCase)]
    private static partial Regex HtmlLanguage();

    [GeneratedRegex(@"<title\b[^>]*>(?<title>.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex HtmlTitle();

    [GeneratedRegex(@"^ {0,3}(?<marks>#{1,6})\s+(?<text>.*?)\s*#*\s*$")]
    private static partial Regex AtxHeading();

    [GeneratedRegex(@"^ {0,3}(=+|-+)\s*$")]
    private static partial Regex SetextUnderline();

    [GeneratedRegex(@"^ {0,3}([-*_]\s*){3,}$")]
    private static partial Regex HorizontalRule();

    [GeneratedRegex(@"^\s*([-*+]|\d{1,3}[.)]|>)\s+")]
    private static partial Regex ListMarker();

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)")]
    private static partial Regex MarkdownImage();

    [GeneratedRegex(@"\[(?<text>[^\]]*)\]\([^)]*\)")]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"(\*\*|__|\*|`|~~)")]
    private static partial Regex EmphasisMarks();
}

public enum ExtractionProblem
{
    /// <summary>Every page is an image without a text layer: a scanned document that needs text recognition first.</summary>
    Scanned,

    /// <summary>The PDF needs a password to open.</summary>
    Encrypted,

    /// <summary>The file is not a PDF that can be read.</summary>
    Unreadable,

    /// <summary>No text was found.</summary>
    NoText,
}

/// <param name="Title">A title found in the document (its metadata, its title element or its first heading).</param>
/// <param name="Language">The language the document declares, if any.</param>
/// <param name="ImageOnlyPages">Pages of a PDF that are images without text; their content is missing from the sections.</param>
public sealed record DocumentExtraction(
    IReadOnlyList<AudioSection> Sections,
    string? Title,
    string? Language,
    IReadOnlyList<int> ImageOnlyPages,
    ExtractionProblem? Problem)
{
    public static DocumentExtraction Failed(ExtractionProblem problem) => new([], null, null, [], problem);
}

/// <summary>Language tags of audio versions.</summary>
public static partial class Languages
{
    /// <summary>A well-formed BCP 47 tag in its usual case ("tr", "de-CH", "pt-BR"), or null.</summary>
    public static string? Normalize(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag) || !Tag().IsMatch(tag.Trim()))
        {
            return null;
        }

        var parts = tag.Trim().Replace('_', '-').Split('-');
        return string.Join('-', parts.Select((p, i) => i == 0 ? p.ToLowerInvariant() : p.Length == 2 ? p.ToUpperInvariant() : p.Length == 4 ? char.ToUpperInvariant(p[0]) + p[1..].ToLowerInvariant() : p.ToLowerInvariant()));
    }

    /// <summary>The primary language ("de" of "de-CH").</summary>
    public static string Primary(string tag) => tag.Split('-')[0];

    [GeneratedRegex(@"^[a-zA-Z]{2,3}([-_][a-zA-Z0-9]{2,8}){0,3}$")]
    private static partial Regex Tag();
}
