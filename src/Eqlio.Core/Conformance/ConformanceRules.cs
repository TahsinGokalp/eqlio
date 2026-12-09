using System.Net.Mail;
using Eqlio.Core.Audits;
using Eqlio.Core.Audits.Turkey;

namespace Eqlio.Core.Conformance;

/// <summary>
/// How a conformance report is drafted from an audit and checked (see <c>docs/conformance-reports.md</c>): the level
/// the audit points to for each criterion, and what a report must have before its files are built.
/// </summary>
public static class ConformanceRules
{
    /// <summary>The standards a report can be drafted from: WCAG and EN 301 549 audits.</summary>
    public static bool Supports(AuditStandard standard) => standard is AuditStandard.Wcag or AuditStandard.En301549;

    /// <summary>
    /// The level an audit's row points to. Passed is <see cref="ConformanceLevel.Supports"/>; a failure on fewer than
    /// half of the sample pages is <see cref="ConformanceLevel.PartiallySupports"/>, a failure for the whole criterion
    /// or on half of the pages or more <see cref="ConformanceLevel.DoesNotSupport"/>; a criterion no one evaluated is
    /// <see cref="ConformanceLevel.NotEvaluated"/>. A person chooses the level; this is only offered.
    /// </summary>
    public static ConformanceLevel Suggest(AuditTableRow row, int samplePages) => row.Status switch
    {
        CriterionStatus.Passed => ConformanceLevel.Supports,
        CriterionStatus.NotApplicable => ConformanceLevel.NotApplicable,
        CriterionStatus.Failed when row.Own != AuditOutcome.Fail && row.PagesFailed > 0 && row.PagesFailed * 2 < samplePages
            => ConformanceLevel.PartiallySupports,
        CriterionStatus.Failed => ConformanceLevel.DoesNotSupport,
        _ => ConformanceLevel.NotEvaluated,
    };

    /// <summary>
    /// The audit's row for a criterion of the report: a WCAG success criterion by its number (an audit against EN 301
    /// 549 lists them by their WCAG number too), and an EN 301 549 clause checked by hand by the clause.
    /// </summary>
    public static AuditTableRow? AuditRow(AuditTable table, ConformanceChapter chapter, string number) =>
        chapter.Standard switch
        {
            ConformanceStandard.Wcag => table.Criteria.FirstOrDefault(r => r.Number == number && r.Level.Length > 0),
            ConformanceStandard.En301549 when table.Standard == AuditStandard.En301549 =>
                table.Criteria.FirstOrDefault(r => r.Number == number && r.Level.Length == 0),
            _ => null,
        };

    /// <summary>A new draft: product details from the audit; no level is chosen and no remark written.</summary>
    public static ConformanceContent Draft(AuditTable table, Audit audit, DateOnly today) => new()
    {
        ProductName = table.ProjectName,
        ProductDescription = table.SiteUrl,
        ReportDate = today,
        VendorName = audit.Institution,
        AuthorName = audit.Auditor,
    };

    /// <summary>
    /// Mandatory content still to be given, by field name, before the files are built: the product's name, the report
    /// date, the company the report is for, an e-mail address to contact, the evaluation methods, and a level for every criterion of a chapter that
    /// is not left out as not applicable (<c>levels</c>).
    /// </summary>
    public static IReadOnlyList<string> Missing(ConformanceContent content, IReadOnlyList<ConformanceChapter> chapters)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(content.ProductName))
        {
            missing.Add("productName");
        }

        if (content.ReportDate is null)
        {
            missing.Add("reportDate");
        }

        if (string.IsNullOrWhiteSpace(content.VendorName))
        {
            missing.Add("vendorName");
        }

        if (string.IsNullOrWhiteSpace(content.ContactEmail))
        {
            missing.Add("contactEmail");
        }

        if (string.IsNullOrWhiteSpace(content.EvaluationMethods))
        {
            missing.Add("evaluationMethods");
        }

        if (Undecided(content, chapters) > 0)
        {
            missing.Add("levels");
        }

        return missing;
    }

    /// <summary>How many criteria of applicable chapters have no level yet.</summary>
    public static int Undecided(ConformanceContent content, IReadOnlyList<ConformanceChapter> chapters)
    {
        var levels = Levels(content);
        var notApplicable = NotApplicableChapters(content);
        return chapters
            .Where(c => !notApplicable.Contains(c.Id))
            .Sum(c => c.Criteria.Count(r => !levels.ContainsKey((c.Id, r.Number))));
    }

    /// <summary>
    /// How many criteria of applicable chapters are marked not evaluated. While any is, the report says it is not
    /// complete, wherever it is shown.
    /// </summary>
    public static int NotEvaluated(ConformanceContent content, IReadOnlyList<ConformanceChapter> chapters)
    {
        var levels = Levels(content);
        var notApplicable = NotApplicableChapters(content);
        return chapters
            .Where(c => !notApplicable.Contains(c.Id))
            .Sum(c => c.Criteria.Count(r => levels.GetValueOrDefault((c.Id, r.Number)) == ConformanceLevel.NotEvaluated));
    }

    public static Dictionary<(string Chapter, string Number), ConformanceLevel> Levels(ConformanceContent content) =>
        content.Entries
            .Where(e => e.Level is not null)
            .GroupBy(e => (e.Chapter, e.Number))
            .ToDictionary(g => g.Key, g => g.Last().Level!.Value);

    public static HashSet<string> NotApplicableChapters(ConformanceContent content) =>
        [.. content.Chapters.Where(c => c.NotApplicable).Select(c => c.Chapter)];

    /// <summary>
    /// Checks and tidies what a person sent: trimmed texts within their lengths, addresses that start with
    /// <c>https://</c> or <c>http://</c>, a valid e-mail address, and levels and chapter notes only for the report's
    /// own chapters and criteria. Empty remarks without a level are dropped.
    /// </summary>
    public static bool TryValidate(
        ConformanceContent? input,
        IReadOnlyList<ConformanceChapter> chapters,
        out ConformanceContent content,
        out Dictionary<string, string[]> errors)
    {
        errors = [];
        content = new ConformanceContent();
        if (input is null)
        {
            errors["content"] = ["Send the report's content."];
            return false;
        }

        var problems = errors;
        string? Short(string? value, string field) => Clean(value, ConformanceContent.ShortMaxLength, field, problems);
        string? Long(string? value, string field) => Clean(value, ConformanceContent.TextMaxLength, field, problems);

        var keys = ConformanceCatalog.Keys(chapters).ToHashSet();
        var chapterIds = chapters.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        var entries = new List<ConformanceEntry>();
        var seen = new HashSet<(string, string)>();
        foreach (var (entry, index) in input.Entries.Select((e, i) => (e, i)))
        {
            var key = (entry.Chapter ?? string.Empty, entry.Number ?? string.Empty);
            if (!keys.Contains(key))
            {
                problems[$"entries[{index}]"] = ["Not a criterion of this report."];
                continue;
            }

            if (!seen.Add(key))
            {
                problems[$"entries[{index}]"] = ["The criterion is listed twice."];
                continue;
            }

            if (entry.Level is { } level && !Enum.IsDefined(level))
            {
                problems[$"entries[{index}].level"] = ["Choose supports, partiallySupports, doesNotSupport, notApplicable or notEvaluated."];
                continue;
            }

            var remarks = Clean(entry.Remarks, ConformanceContent.RemarksMaxLength, $"entries[{index}].remarks", problems);
            if (entry.Level is null && remarks is null)
            {
                continue;
            }

            entries.Add(new ConformanceEntry(key.Item1, key.Item2, entry.Level, remarks));
        }

        var chapterEntries = new List<ConformanceChapterEntry>();
        foreach (var (chapter, index) in input.Chapters.Select((c, i) => (c, i)))
        {
            if (chapter.Chapter is null || !chapterIds.Contains(chapter.Chapter))
            {
                problems[$"chapters[{index}]"] = ["Not a chapter of this report."];
                continue;
            }

            if (chapterEntries.Any(c => c.Chapter == chapter.Chapter))
            {
                problems[$"chapters[{index}]"] = ["The chapter is listed twice."];
                continue;
            }

            if (chapter.NotApplicable && chapter.Chapter.StartsWith("success_criteria", StringComparison.Ordinal))
            {
                problems[$"chapters[{index}].notApplicable"] = ["A table of WCAG success criteria cannot be left out as a whole."];
                continue;
            }

            var notes = Clean(chapter.Notes, ConformanceContent.TextMaxLength, $"chapters[{index}].notes", problems);
            if (chapter.NotApplicable || notes is not null)
            {
                chapterEntries.Add(new ConformanceChapterEntry(chapter.Chapter, chapter.NotApplicable, notes));
            }
        }

        var email = Short(input.ContactEmail, "contactEmail");
        if (email is not null && !IsEmail(email))
        {
            problems["contactEmail"] = ["Enter a valid e-mail address."];
        }

        var authorEmail = Short(input.AuthorEmail, "authorEmail");
        if (authorEmail is not null && !IsEmail(authorEmail))
        {
            problems["authorEmail"] = ["Enter a valid e-mail address."];
        }

        content = new ConformanceContent
        {
            ProductName = Short(input.ProductName, "productName"),
            ProductVersion = Short(input.ProductVersion, "productVersion"),
            ProductDescription = Long(input.ProductDescription, "productDescription"),
            ReportDate = input.ReportDate,
            VendorName = Short(input.VendorName, "vendorName"),
            ContactName = Short(input.ContactName, "contactName"),
            ContactEmail = email,
            ContactPhone = Short(input.ContactPhone, "contactPhone"),
            ContactUrl = Url(input.ContactUrl, "contactUrl", problems),
            AuthorName = Short(input.AuthorName, "authorName"),
            AuthorCompany = Short(input.AuthorCompany, "authorCompany"),
            AuthorEmail = authorEmail,
            Notes = Long(input.Notes, "notes"),
            EvaluationMethods = Long(input.EvaluationMethods, "evaluationMethods"),
            LegalDisclaimer = Long(input.LegalDisclaimer, "legalDisclaimer"),
            Chapters = chapterEntries,
            Entries = entries,
        };
        return problems.Count == 0;
    }

    private static string? Clean(string? value, int maxLength, string field, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            errors[field] = [$"Use at most {maxLength} characters."];
        }

        return trimmed;
    }

    private static string? Url(string? value, string field, Dictionary<string, string[]> errors)
    {
        var url = Clean(value, ConformanceContent.UrlMaxLength, field, errors);
        if (url is not null &&
            !(Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
        {
            errors[field] = ["Enter an address that starts with https:// or http://."];
        }

        return url;
    }

    private static bool IsEmail(string value) =>
        MailAddress.TryCreate(value, out var address) && address.Address == value && value.Contains('.', StringComparison.Ordinal);
}
