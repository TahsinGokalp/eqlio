using System.Text.RegularExpressions;

namespace Eqlio.Core.Documents;

/// <summary>The kinds of document a crawl lists.</summary>
public enum DocumentType
{
    Pdf,
    Word,
    Excel,
    PowerPoint,
}

/// <summary>How far a listed document was looked at.</summary>
public enum DocumentStatus
{
    /// <summary>Found on a page; its headers have not been asked for yet.</summary>
    Pending,

    /// <summary>The server answered; size and type come from its headers.</summary>
    Checked,

    /// <summary>The server answered with an error, or could not be reached.</summary>
    Failed,

    /// <summary>Not requested at all: on another site, refused by robots.txt or by the scan target checks.</summary>
    Skipped,
}

/// <summary>Why a document was not checked, or why its check failed.</summary>
public enum DocumentProblem
{
    /// <summary>The document is on another site; only sites the scan covers are asked.</summary>
    OffSite,

    /// <summary>The site's robots.txt does not allow it.</summary>
    Robots,

    /// <summary>The scan target checks refused the address (for example an internal address).</summary>
    Blocked,

    /// <summary>The server answered with an error status.</summary>
    HttpError,

    /// <summary>The server could not be reached or did not answer in time.</summary>
    Unreachable,
}

/// <summary>
/// A PDF, Word, Excel or PowerPoint file linked from the pages of a scan. Documents are only listed, never scored:
/// the file is not downloaded, only its headers are asked for, and for a PDF its first bytes.
/// </summary>
public class ScanDocument
{
    public const int ContentTypeMaxLength = 200;
    public const int LanguageMaxLength = 35;

    public long Id { get; set; }

    public Guid ScanId { get; set; }

    /// <summary>The normalised address; unique within a scan.</summary>
    public required string Url { get; set; }

    /// <summary>The type judged from the address's extension.</summary>
    public DocumentType Type { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;

    public DocumentProblem? Problem { get; set; }

    public int? HttpStatus { get; set; }

    /// <summary>The <c>Content-Type</c> the server named, without parameters.</summary>
    public string? ContentType { get; set; }

    /// <summary>The size in bytes, from <c>Content-Length</c> or <c>Content-Range</c>; null when the server did not say.</summary>
    public long? Size { get; set; }

    /// <summary>For a PDF: whether it is tagged; null when the first bytes did not tell.</summary>
    public bool? Tagged { get; set; }

    /// <summary>For a PDF: whether it names a title; null when the first bytes did not tell.</summary>
    public bool? HasTitle { get; set; }

    /// <summary>For a PDF: whether it names its language; null when the first bytes did not tell.</summary>
    public bool? HasLanguage { get; set; }

    /// <summary>For a PDF: the language it names, for example <c>en-GB</c>.</summary>
    public string? Language { get; set; }

    /// <summary>When the document was first found.</summary>
    public DateTimeOffset FoundAt { get; set; }

    public DateTimeOffset? CheckedAt { get; set; }

    public List<ScanDocumentLink> Links { get; set; } = [];

    /// <summary>The document type of an address, judged by its extension; null for anything else.</summary>
    public static DocumentType? TypeOf(Uri uri)
    {
        var path = uri.AbsolutePath;
        var slash = path.LastIndexOf('/');
        var dot = path.LastIndexOf('.');
        if (dot <= slash)
        {
            return null;
        }

        return path[(dot + 1)..].ToLowerInvariant() switch
        {
            "pdf" => DocumentType.Pdf,
            "doc" or "docx" or "docm" or "dot" or "dotx" or "rtf" or "odt" => DocumentType.Word,
            "xls" or "xlsx" or "xlsm" or "xlsb" or "ods" => DocumentType.Excel,
            "ppt" or "pptx" or "pptm" or "pps" or "ppsx" or "odp" => DocumentType.PowerPoint,
            _ => null,
        };
    }
}

/// <summary>A page of the scan that links to a document, with the link's text there.</summary>
public class ScanDocumentLink
{
    public const int TextMaxLength = 300;

    public long Id { get; set; }

    public long DocumentId { get; set; }

    public long PageId { get; set; }

    /// <summary>The link's text (or its label), shortened; null when the link has none.</summary>
    public string? Text { get; set; }
}

/// <summary>
/// Whether a link's text tells the reader what they are about to open. A link to a document should say the file's
/// type and size, so nobody downloads a large file by surprise; when it does not, the list suggests it (not a failure).
/// </summary>
public static partial class DocumentLinkText
{
    public static bool NamesType(string? text, DocumentType type)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return type switch
        {
            DocumentType.Pdf => PdfName().IsMatch(text),
            DocumentType.Word => WordName().IsMatch(text),
            DocumentType.Excel => ExcelName().IsMatch(text),
            DocumentType.PowerPoint => PowerPointName().IsMatch(text),
            _ => false,
        };
    }

    public static bool NamesSize(string? text) => !string.IsNullOrWhiteSpace(text) && SizeName().IsMatch(text);

    [GeneratedRegex(@"\bpdf\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PdfName();

    [GeneratedRegex(@"\b(word|docx?|docm|rtf|odt)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WordName();

    [GeneratedRegex(@"\b(excel|xlsx?|xlsm|xlsb|ods|csv)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExcelName();

    [GeneratedRegex(@"\b(power\s?point|pptx?|pptm|ppsx?|odp)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PowerPointName();

    // 1.2 MB, 340 KB, 2,5 Mo, 12 kB, 800 bytes, 3 MiB, 1 GB …
    [GeneratedRegex(@"\d+([.,]\d+)?\s*(bytes?|bayt|octets?|[kmg]i?b|[kmg]o|kilobytes?|megabytes?|gigabytes?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SizeName();
}
