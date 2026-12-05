using System.Globalization;
using System.Text;
using Eqlio.Core.Data;
using Eqlio.Core.Documents;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api;

/// <summary>A page that links to a document, with the link's text there.</summary>
/// <param name="NamesType">Whether the link's text says the file's type.</param>
/// <param name="NamesSize">Whether the link's text says the file's size.</param>
public record ScanDocumentLinkDto(long PageId, string PageUrl, string? PageTitle, string? Text, bool NamesType, bool NamesSize);

/// <param name="Tagged">For a PDF: tagged or not; null when its first bytes did not tell, and for other types.</param>
/// <param name="HasTitle">For a PDF: whether it names a title; null when unknown.</param>
/// <param name="HasLanguage">For a PDF: whether it names its language; null when unknown.</param>
/// <param name="LinkTextSuggestion">
/// Whether some link to the document does not say its type and size; a suggestion, not a failure.
/// </param>
public record ScanDocumentDto(
    long Id,
    string Url,
    DocumentType Type,
    DocumentStatus Status,
    DocumentProblem? Problem,
    int? HttpStatus,
    string? ContentType,
    long? Size,
    bool? Tagged,
    bool? HasTitle,
    bool? HasLanguage,
    string? Language,
    bool LinkTextSuggestion,
    IReadOnlyList<ScanDocumentLinkDto> Links);

/// <param name="Counts">Documents of each type in the scan, before the type filter.</param>
/// <param name="Pending">Whether some documents have not been checked yet (the scan is still running).</param>
public record ScanDocumentListDto(
    IReadOnlyDictionary<DocumentType, int> Counts,
    bool Pending,
    IReadOnlyList<ScanDocumentDto> Documents);

/// <summary>
/// The PDF, Word, Excel and PowerPoint files a site scan found linked from its pages (DC-01). They are listed, not
/// checked: they do not count in the score and have to be checked on their own.
/// </summary>
public static class DocumentEndpoints
{
    public static readonly IReadOnlyList<string> CsvHeader =
    [
        "document", "type", "status", "problem", "http_status", "content_type", "size_bytes", "tagged", "title", "language",
        "page", "link_text", "link_names_type", "link_names_size",
    ];

    public static void MapDocumentEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/scans/{scanId:guid}/documents", List)
            .WithTags("Scans")
            .WithSummary("The documents linked from the scan's pages, with the pages that link to them; documents are not scored")
            .WithQuery(("type", "Only documents of this type: pdf, word, excel or powerPoint"))
            .Produces<ScanDocumentListDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        api.MapGet("/scans/{scanId:guid}/documents/export", Export)
            .WithTags("Scans")
            .WithSummary("The documents of the scan as CSV, one row per document and linking page")
            .WithQuery(
                ("type", "Only documents of this type: pdf, word, excel or powerPoint"),
                ("lang", "The interface language; decides the default separator"),
                ("delimiter", "comma or semicolon"))
            .Produces(StatusCodes.Status200OK, contentType: IssueCsv.ContentType)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static bool TryParseType(string? type, out DocumentType? parsed)
    {
        parsed = null;
        if (string.IsNullOrEmpty(type))
        {
            return true;
        }

        if (Enum.TryParse<DocumentType>(type, ignoreCase: true, out var value) && Enum.IsDefined(value) && !char.IsDigit(type[0]))
        {
            parsed = value;
            return true;
        }

        return false;
    }

    private static IResult InvalidType() => Results.ValidationProblem(new Dictionary<string, string[]>
    {
        ["type"] = ["Use pdf, word, excel or powerPoint."],
    });

    private static async Task<List<ScanDocumentDto>?> LoadAsync(
        EqlioDbContext db, Guid scanId, DocumentType? type, CancellationToken cancellationToken)
    {
        if (!await db.Scans.AnyAsync(s => s.Id == scanId, cancellationToken))
        {
            return null;
        }

        var query = db.ScanDocuments.AsNoTracking().Where(d => d.ScanId == scanId);
        if (type is { } only)
        {
            query = query.Where(d => d.Type == only);
        }

        var documents = await query.Include(d => d.Links).OrderBy(d => d.Url).ToListAsync(cancellationToken);
        var pageIds = documents.SelectMany(d => d.Links).Select(l => l.PageId).Distinct().ToList();
        var pages = await db.ScanPages.AsNoTracking()
            .Where(p => pageIds.Contains(p.Id))
            .Select(p => new { p.Id, Url = p.FinalUrl ?? p.Url, p.Title, p.Sequence })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return documents.Select(d =>
            {
                var links = d.Links
                    .Where(l => pages.ContainsKey(l.PageId))
                    .OrderBy(l => pages[l.PageId].Sequence)
                    .Select(l => new ScanDocumentLinkDto(
                        l.PageId,
                        pages[l.PageId].Url,
                        pages[l.PageId].Title,
                        l.Text,
                        DocumentLinkText.NamesType(l.Text, d.Type),
                        DocumentLinkText.NamesSize(l.Text)))
                    .ToList();
                return new ScanDocumentDto(
                    d.Id, d.Url, d.Type, d.Status, d.Problem, d.HttpStatus, d.ContentType, d.Size, d.Tagged, d.HasTitle,
                    d.HasLanguage, d.Language, links.Any(l => !l.NamesType || !l.NamesSize), links);
            })
            .ToList();
    }

    private static async Task<IResult> List(Guid scanId, string? type, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!TryParseType(type, out var only))
        {
            return InvalidType();
        }

        var documents = await LoadAsync(db, scanId, only, cancellationToken);
        if (documents is null)
        {
            return Results.NotFound();
        }

        var counts = await db.ScanDocuments.AsNoTracking()
            .Where(d => d.ScanId == scanId)
            .GroupBy(d => d.Type)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var pending = await db.ScanDocuments.AnyAsync(d => d.ScanId == scanId && d.Status == DocumentStatus.Pending, cancellationToken);

        return Results.Ok(new ScanDocumentListDto(
            Enum.GetValues<DocumentType>().ToDictionary(t => t, t => counts.GetValueOrDefault(t)),
            pending,
            documents));
    }

    private static async Task<IResult> Export(
        Guid scanId, string? type, string? lang, string? delimiter, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (!TryParseType(type, out var only))
        {
            return InvalidType();
        }

        var documents = await LoadAsync(db, scanId, only, cancellationToken);
        if (documents is null)
        {
            return Results.NotFound();
        }

        var separator = delimiter switch
        {
            "comma" => ',',
            "semicolon" => ';',
            _ => lang is null or "en" ? ',' : ';',
        };
        var csv = new StringBuilder(IssueCsv.Row(CsvHeader, separator));
        foreach (var d in documents)
        {
            // A document without a page (its pages were removed) still gets its row.
            IEnumerable<ScanDocumentLinkDto?> links = d.Links.Count > 0 ? d.Links : [null];
            foreach (var link in links)
            {
                csv.Append(IssueCsv.Row(
                    [
                        d.Url,
                        Camel(d.Type.ToString()),
                        Camel(d.Status.ToString()),
                        d.Problem is { } problem ? Camel(problem.ToString()) : string.Empty,
                        d.HttpStatus?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                        d.ContentType ?? string.Empty,
                        d.Size?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                        // Only PDFs get a first look.
                        d.Type == DocumentType.Pdf ? Answer(d.Tagged) : string.Empty,
                        d.Type == DocumentType.Pdf ? Answer(d.HasTitle) : string.Empty,
                        d.Type == DocumentType.Pdf ? d.Language ?? Answer(d.HasLanguage) : string.Empty,
                        link?.PageUrl ?? string.Empty,
                        link?.Text ?? string.Empty,
                        link is null ? string.Empty : Answer(link.NamesType),
                        link is null ? string.Empty : Answer(link.NamesSize),
                    ],
                    separator));
            }
        }

        // The byte order mark tells spreadsheets the file is UTF-8.
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();
        return Results.File(bytes, IssueCsv.ContentType, $"documents-{scanId:N}.csv");

        static string Answer(bool? value) => value switch
        {
            true => "yes",
            false => "no",
            null => "unknown",
        };

        static string Camel(string value) => char.ToLowerInvariant(value[0]) + value[1..];
    }
}
