using System.Security.Cryptography;

namespace Eqlio.Core.Documents.ContentPages;

/// <summary>
/// An accessible content page: the page a QR code on printed material (a brochure, poster, form or contract) opens,
/// offering that content's digital alternatives: an audio version, a sign-language video, an easy-to-read text, the
/// full text and a large-print view (see <c>docs/content-pages.md</c>). Its short address is permanent; what it
/// offers can change without the printed code changing.
/// </summary>
public class ContentPage
{
    public const int TitleMaxLength = 200;
    public const int EasyReadMaxLength = 50_000;
    public const int FullTextMaxLength = 200_000;
    public const int MaxPerProject = 500;

    /// <summary>The characters of a short name: lower-case letters and digits without the ones read alike (0 o 1 l i).</summary>
    public const string SlugAlphabet = "23456789abcdefghjkmnpqrstuvwxyz";

    /// <summary>A short name of 8 characters, about 40 bits: short to type from print, hard to come across.</summary>
    public const int ShortSlugLength = 8;

    /// <summary>A long name of 26 characters, about 128 bits: not guessable, for content not meant to be found.</summary>
    public const int LongSlugLength = 26;

    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    /// <summary>The page's name in its short address <c>/c/&lt;slug&gt;</c>; set once and never changed.</summary>
    public required string Slug { get; set; }

    public required string Title { get; set; }

    /// <summary>The content's language as a BCP 47 tag; the page's texts are in it when the interface has it.</summary>
    public required string Language { get; set; }

    /// <summary>The audio version offered; only a confirmed one is shown.</summary>
    public Guid? AudioVersionId { get; set; }

    public Guid? SignLanguageVideoId { get; set; }

    /// <summary>The easy-to-read text, in the Markdown the audio versions read (headings, paragraphs, lists).</summary>
    public string? EasyReadText { get; set; }

    /// <summary>The full text, in the same Markdown.</summary>
    public string? FullText { get; set; }

    /// <summary>Whether a large-print view of the full text (or the easy-to-read text, without one) is offered.</summary>
    public bool LargePrint { get; set; }

    /// <summary>Whether search engines may index the page; by default they are asked not to.</summary>
    public bool Indexable { get; set; }

    /// <summary>How many times the page was opened, as a total only: nothing about the visitors is kept.</summary>
    public long OpenCount { get; set; }

    public Guid? CreatedById { get; set; }

    public string? CreatedByEmail { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>A new random short name of <paramref name="length"/> characters.</summary>
    public static string NewSlug(int length) =>
        string.Create(length, 0, (chars, _) =>
        {
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = SlugAlphabet[RandomNumberGenerator.GetInt32(SlugAlphabet.Length)];
            }
        });

    /// <summary>Whether <paramref name="slug"/> could be a short name, before it is looked up.</summary>
    public static bool IsWellFormed(string? slug) =>
        slug is { Length: ShortSlugLength or LongSlugLength } && slug.All(c => SlugAlphabet.Contains(c));
}
