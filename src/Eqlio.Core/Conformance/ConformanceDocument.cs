using Eqlio.Core.Audits.Turkey;

namespace Eqlio.Core.Conformance;

/// <summary>A labelled value at the top of a report; <see cref="Url"/> is set for a link.</summary>
public sealed record ConformanceFact(string Label, string Value, string? Url = null);

/// <summary>A row of a report's table: the criterion and the level and remarks a person gave it.</summary>
/// <param name="NameLanguage">The language of the criterion's name when it is not the report's.</param>
public sealed record ConformanceDocumentRow(string Criterion, string Name, string? NameLanguage, string Level, string? Remarks);

/// <param name="Note">A note for the whole chapter: that it does not apply, or what a person wrote.</param>
public sealed record ConformanceDocumentChapter(string Id, string Title, IReadOnlyList<string> Notes, IReadOnlyList<ConformanceDocumentRow> Rows);

public sealed record ConformanceDocumentSection(string Heading, IReadOnlyList<ConformanceDocumentChapter> Chapters);

/// <summary>
/// A conformance report laid out once for every format (HTML, PDF, the editable document): its title, the facts at
/// the top, the standards it covers, the terms, and one section per standard with a table per chapter.
/// </summary>
public sealed record ConformanceDocument(
    string Language,
    string Title,
    string Edition,
    string? Incomplete,
    IReadOnlyList<ConformanceFact> Facts,
    string BasisHeading,
    string Basis,
    string StandardsHeading,
    (string Standard, string Included) StandardsColumns,
    IReadOnlyList<(string Standard, string Included)> Standards,
    string TermsHeading,
    IReadOnlyList<(string Term, string Meaning)> Terms,
    (string Criterion, string Level, string Remarks) Columns,
    IReadOnlyList<ConformanceDocumentSection> Sections,
    string? LegalHeading,
    string? Legal,
    string Responsibility)
{
    public static ConformanceDocument From(ConformanceView view)
    {
        var text = ConformanceText.For(view.Language);
        var c = view.Content;
        var title = string.IsNullOrWhiteSpace(c.VendorName) ? text.Title : text.VendorTitle(c.VendorName);

        var facts = new List<ConformanceFact>
        {
            new(text.ProductName, string.Join(" ", new[] { c.ProductName, c.ProductVersion }.Where(v => !string.IsNullOrWhiteSpace(v)))),
        };
        if (c.ReportDate is { } date)
        {
            facts.Add(new ConformanceFact(text.ReportDate, text.Day(date)));
        }

        if (c.ProductDescription is { } description)
        {
            facts.Add(new ConformanceFact(text.ProductDescription, description));
        }

        var contact = string.Join(", ", new[] { c.VendorName, c.ContactName, c.ContactEmail, c.ContactPhone }.Where(v => !string.IsNullOrWhiteSpace(v)));
        if (contact.Length > 0)
        {
            facts.Add(new ConformanceFact(text.Contact, contact));
        }

        if (c.ContactUrl is { } url)
        {
            facts.Add(new ConformanceFact(text.Contact, url, url));
        }

        var author = string.Join(", ", new[] { c.AuthorName, c.AuthorCompany, c.AuthorEmail }.Where(v => !string.IsNullOrWhiteSpace(v)));
        if (author.Length > 0)
        {
            facts.Add(new ConformanceFact(text.PreparedBy, author));
        }

        if (c.Notes is { } notes)
        {
            facts.Add(new ConformanceFact(text.Notes, notes));
        }

        if (c.EvaluationMethods is { } methods)
        {
            facts.Add(new ConformanceFact(text.EvaluationMethods, methods));
        }

        var audit = view.Audit;
        var en = audit.Standard == AuditStandard.En301549;
        var basis = text.BasisText(
            audit.AuditName,
            text.Day(audit.Date),
            en ? $"EN 301 549 V{audit.StandardVersion}" : $"WCAG {audit.WcagVersion}",
            en ? string.Empty : $", {text.LevelName(audit.WcagLevel)}",
            audit.SamplePages);

        var wcagLevels = view.Chapters.Where(ch => ch.Standard == ConformanceStandard.Wcag).Select(ch => ch.Id).ToHashSet();
        var standards = new List<(string, string)>
        {
            ($"Web Content Accessibility Guidelines {audit.WcagVersion}", string.Join(", ",
                ConformanceCatalog.WcagChapters.Zip(new[] { "A", "AA", "AAA" })
                    .Select(p => $"{text.LevelName(p.Second)}: {(wcagLevels.Contains(p.First) ? text.Yes : text.No)}"))),
            (text.Section508Name, ConformanceCatalog.Includes(view.Edition, ConformanceStandard.Section508) ? text.Yes : text.No),
            (text.En301549Name(ConformanceCatalog.En301549Version), ConformanceCatalog.Includes(view.Edition, ConformanceStandard.En301549) ? text.Yes : text.No),
        };

        var sections = new List<ConformanceDocumentSection>();
        foreach (var (standard, heading) in new[]
                 {
                     (ConformanceStandard.Wcag, text.WcagReport(audit.WcagVersion)),
                     (ConformanceStandard.Section508, text.Section508Report),
                     (ConformanceStandard.En301549, text.En301549Report),
                 })
        {
            var chapters = view.Chapters.Where(ch => ch.Standard == standard).ToList();
            if (chapters.Count == 0)
            {
                continue;
            }

            sections.Add(new ConformanceDocumentSection(heading, [.. chapters.Select(ch => Chapter(ch, text))]));
        }

        return new ConformanceDocument(
            view.Language,
            title,
            text.Edition(view.Edition),
            view.NotEvaluated > 0 ? text.Incomplete(view.NotEvaluated) : null,
            facts,
            text.Basis,
            basis,
            text.ApplicableStandards,
            (text.StandardColumn, text.IncludedColumn),
            standards,
            text.Terms,
            [.. text.Levels.Values],
            (text.CriterionColumn, text.LevelColumn, text.RemarksColumn),
            sections,
            c.LegalDisclaimer is null ? null : text.LegalDisclaimer,
            c.LegalDisclaimer,
            text.Responsibility(c.VendorName ?? string.Empty));
    }

    private static ConformanceDocumentChapter Chapter(ConformanceChapterView chapter, ConformanceText text)
    {
        var notes = new List<string>();
        if (chapter.SeeWcag)
        {
            notes.Add(text.SeeWcag);
        }

        if (chapter.NotApplicable)
        {
            notes.Add(text.ChapterNotApplicable);
        }

        if (chapter.Notes is { } note)
        {
            notes.Add(note);
        }

        return new ConformanceDocumentChapter(
            chapter.Id,
            text.Chapter(chapter.Id),
            notes,
            chapter.NotApplicable
                ? []
                : [
                    .. chapter.Rows.Select(r => new ConformanceDocumentRow(
                        r.Number,
                        r.Name,
                        r.NameLanguage,
                        r.Level is { } level ? text.Levels[level].Label : text.NotChosen,
                        // An empty cell would be left out of the PDF's tags, and the row would have a column less.
                        r.Remarks ?? text.NoRemarks)),
                ]);
    }
}
