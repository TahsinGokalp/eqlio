namespace Eqlio.Core.Documents.AudioVersions;

/// <summary>
/// A listenable version of a document: its text, split into sections by its headings, read aloud on a page that shows
/// the whole text with section navigation (see <c>docs/audio-versions.md</c>). It accompanies the document; it does not
/// make the document itself accessible and is no substitute for tagging it.
/// </summary>
public class AudioVersion
{
    public const int TitleMaxLength = 300;
    public const int HeadingMaxLength = 500;
    public const int SectionTextMaxLength = 100_000;
    public const int MaxSections = 500;
    public const int MaxCharacters = 1_000_000;
    public const int MaxPerProject = 500;
    public const int FileNameMaxLength = 255;

    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public required string Title { get; set; }

    /// <summary>The document's language as a BCP 47 tag ("tr", "de-CH"); it is the listening page's language and the voice's.</summary>
    public required string Language { get; set; }

    public AudioVersionSource Source { get; set; }

    /// <summary>The uploaded file's name, without a path; null for pasted text.</summary>
    public string? FileName { get; set; }

    /// <summary>The sections in reading order; text before the first heading is a section without a heading.</summary>
    public List<AudioSection> Sections { get; set; } = [];

    /// <summary>
    /// Whether someone confirmed the extracted order and sections. Only a confirmed version can be shared by link; the
    /// listening page of an unconfirmed one says so.
    /// </summary>
    public bool Confirmed { get; set; }

    public AudioStatus AudioStatus { get; set; }

    /// <summary>The voice the server-made audio was made with, for the page to name it.</summary>
    public string? AudioVoice { get; set; }

    /// <summary>The media type of the audio files: <c>audio/wav</c>, <c>audio/mpeg</c> or <c>audio/ogg</c>.</summary>
    public string? AudioContentType { get; set; }

    /// <summary>How many sentence files were made; the page plays them in order.</summary>
    public int AudioSentences { get; set; }

    /// <summary>All audio files' bytes.</summary>
    public long AudioBytes { get; set; }

    /// <summary>Why making the audio failed, in English, for the people of the project.</summary>
    public string? AudioError { get; set; }

    public Guid? CreatedById { get; set; }

    public string? CreatedByEmail { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>One section: a heading (none for text before the first heading) and its paragraphs, separated by blank lines.</summary>
/// <param name="Level">The heading's level, 1 to 6; the listening page shows level 1 as its second-level heading.</param>
public sealed record AudioSection(string? Heading, int Level, string Text);

public enum AudioVersionSource
{
    Pdf,
    Html,
    Markdown,
    Text,
}

public enum AudioStatus
{
    /// <summary>The page reads with the browser's own voices.</summary>
    None,
    Pending,
    Done,
    Failed,
}
