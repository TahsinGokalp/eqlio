using System.Text;

namespace Eqlio.Core.Documents.AudioVersions;

/// <summary>
/// Splits an audio version into the units it is read in: each heading, then each sentence of its section. The listening
/// page highlights one unit at a time and the server makes one audio file per unit, so both use this one split.
/// </summary>
public static class Sentences
{
    /// <summary>Words that end with a full stop without ending the sentence, in the interface languages, lower case.</summary>
    private static readonly HashSet<string> Abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        // English
        "mr", "mrs", "ms", "dr", "prof", "st", "vs", "e.g", "i.e", "no", "fig", "approx", "dept", "inc", "ltd", "jr", "sr",
        // Turkish
        "doç", "vb", "örn", "bkz", "sn", "av", "yrd", "mah", "cad", "sok", "apt", "çev", "haz", "yy",
        // German
        "bzw", "ca", "nr", "vgl", "hr", "fr", "evtl", "ggf", "inkl", "zzgl", "abs", "str", "z.b", "d.h", "u.a", "s.o", "s.u",
        // French, Spanish, Italian, Dutch, Portuguese, Polish
        "mme", "mlle", "env", "sra", "dra", "pág", "sig", "dott", "ecc", "blz", "bijv", "dhr", "mevr", "np", "tzw", "ul", "godz",
    };

    /// <summary>The reading units of a version in order: a section's heading, then its sentences, then the next section.</summary>
    public static IReadOnlyList<ReadingUnit> Of(IReadOnlyList<AudioSection> sections)
    {
        var units = new List<ReadingUnit>();
        for (var s = 0; s < sections.Count; s++)
        {
            var section = sections[s];
            if (!string.IsNullOrWhiteSpace(section.Heading))
            {
                units.Add(new ReadingUnit(units.Count, s, IsHeading: true, Paragraph: -1, section.Heading.Trim()));
            }

            var paragraphs = Paragraphs(section.Text);
            for (var p = 0; p < paragraphs.Count; p++)
            {
                foreach (var sentence in Split(paragraphs[p]))
                {
                    units.Add(new ReadingUnit(units.Count, s, IsHeading: false, p, sentence));
                }
            }
        }

        return units;
    }

    /// <summary>A section's paragraphs: its text split at blank lines, each paragraph's lines joined with spaces.</summary>
    public static IReadOnlyList<string> Paragraphs(string text) =>
        [.. text.Replace("\r\n", "\n", StringComparison.Ordinal).Split("\n\n")
            .Select(p => string.Join(' ', p.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)))
            .Select(Collapse)
            .Where(p => p.Length > 0)];

    /// <summary>Splits a paragraph into sentences at a full stop, question mark, exclamation mark or ellipsis followed by a new sentence.</summary>
    public static IReadOnlyList<string> Split(string paragraph)
    {
        var text = Collapse(paragraph);
        var sentences = new List<string>();
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c is not ('.' or '!' or '?' or '…'))
            {
                continue;
            }

            // Closing quotes and brackets belong to the sentence they end.
            var end = i + 1;
            while (end < text.Length && text[end] is '.' or '!' or '?' or '…' or '"' or '\'' or ')' or ']' or '»' or '“' or '”' or '’')
            {
                end++;
            }

            if (end >= text.Length || text[end] != ' ' || end + 1 >= text.Length || !StartsSentence(text[end + 1]))
            {
                i = end - 1;
                continue;
            }

            if (c == '.' && !EndsSentence(text, start, i))
            {
                i = end - 1;
                continue;
            }

            sentences.Add(text[start..end]);
            start = end + 1;
            i = end;
        }

        if (start < text.Length)
        {
            sentences.Add(text[start..]);
        }

        return sentences;
    }

    private static bool StartsSentence(char c) =>
        char.IsUpper(c) || char.IsDigit(c) || c is '"' or '\'' or '(' or '«' or '„' or '“' or '‘' or '¿' or '¡' or '[';

    /// <summary>Whether the full stop at <paramref name="dot"/> ends a sentence rather than an abbreviation, initial or ordinal.</summary>
    private static bool EndsSentence(string text, int start, int dot)
    {
        var wordStart = dot;
        while (wordStart > start && text[wordStart - 1] != ' ')
        {
            wordStart--;
        }

        var word = text[wordStart..dot].TrimStart('(', '"', '\'', '«', '„', '“');
        if (word.Length == 0)
        {
            return true;
        }

        // An initial ("J. Smith", "z. B."), an ordinal or a numbered item ("3. Mai", "1. Einleitung").
        if (word.Length == 1 && char.IsLetter(word[0]))
        {
            return false;
        }

        if (word.Length <= 3 && word.All(char.IsDigit))
        {
            return false;
        }

        return !Abbreviations.Contains(word);
    }

    private static string Collapse(string text)
    {
        var builder = new StringBuilder(text.Length);
        var space = false;
        foreach (var c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                space = builder.Length > 0;
                continue;
            }

            if (space)
            {
                builder.Append(' ');
                space = false;
            }

            builder.Append(c);
        }

        return builder.ToString();
    }
}

/// <summary>One thing read aloud: a section's heading or a sentence of one of its paragraphs.</summary>
/// <param name="Index">The unit's place in the whole version, from 0; the audio file of the unit has this number.</param>
/// <param name="Section">The section's place, from 0.</param>
/// <param name="Paragraph">The paragraph's place in its section, from 0; -1 for the heading.</param>
public sealed record ReadingUnit(int Index, int Section, bool IsHeading, int Paragraph, string Text);
