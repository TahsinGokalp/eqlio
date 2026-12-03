using System.Globalization;
using System.Text;
using Eqlio.Core.Issues;
using Eqlio.Core.Scans;

namespace Eqlio.Api;

/// <summary>
/// Issues as CSV (RFC 4180) that spreadsheets open safely: a text that starts like a formula is kept as text, and no
/// cell is longer than a spreadsheet cell can hold.
/// </summary>
public static class IssueCsv
{
    public const string ContentType = "text/csv; charset=utf-8";

    /// <summary>A spreadsheet cell holds at most 32,767 characters; longer texts are cut short of that.</summary>
    public const int MaxCellLength = 32_000;

    /// <summary>What ends a text that was cut.</summary>
    public const string Cut = " […]";

    public static readonly IReadOnlyList<string> Header =
    [
        "id", "kind", "rule", "impact", "help", "help_url", "best_practice", "criteria", "viewports", "occurrences",
        "page_count", "pages", "first_seen_utc", "last_seen_utc", "status", "reopened_utc", "review", "note",
        "example_page", "example_selector", "example_html", "scan_id",
    ];

    public static IReadOnlyList<string> Cells(IssueExportDto issue) =>
    [
        issue.Id.ToString(CultureInfo.InvariantCulture),
        issue.Kind == ScanIssueKind.Violation ? "violation" : "needsReview",
        issue.RuleId,
        issue.Impact,
        issue.Help,
        issue.HelpUrl ?? string.Empty,
        issue.BestPractice ? "yes" : "no",
        string.Join("; ", issue.Criteria.Select(c => $"{c.Number} {c.Name} ({c.Level})")),
        string.Join(", ", issue.Viewports),
        issue.OccurrenceCount.ToString(CultureInfo.InvariantCulture),
        issue.PageCount.ToString(CultureInfo.InvariantCulture),
        Pages(issue.Pages),
        Date(issue.FirstSeenAt),
        Date(issue.LastSeenAt),
        IssueQuery.StatusNames[(int)issue.Status],
        issue.ReopenedAt is { } reopened ? Date(reopened) : string.Empty,
        issue.Review is { } review ? IssueQuery.ReviewNames[(int)review] : string.Empty,
        issue.Note ?? string.Empty,
        issue.Example.PageUrl ?? string.Empty,
        issue.Example.Selector ?? string.Empty,
        issue.Example.Html ?? string.Empty,
        issue.ScanId.ToString(),
    ];

    /// <summary>One line, ending with CRLF.</summary>
    public static string Row(IReadOnlyList<string> cells, char delimiter)
    {
        var line = new StringBuilder();
        for (var index = 0; index < cells.Count; index++)
        {
            if (index > 0)
            {
                line.Append(delimiter);
            }

            line.Append(Cell(cells[index], delimiter));
        }

        return line.Append("\r\n").ToString();
    }

    /// <summary>
    /// One field: a text a spreadsheet would read as a formula (it starts with <c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>,
    /// a tab or a carriage return) gets a leading apostrophe, and a field with the delimiter, a quote or a line break
    /// is quoted.
    /// </summary>
    public static string Cell(string value, char delimiter)
    {
        if (value.Length > MaxCellLength)
        {
            value = value[..(MaxCellLength - Cut.Length)] + Cut;
        }

        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            value = "'" + value;
        }

        return value.AsSpan().IndexOfAny([delimiter, '"', '\r', '\n']) >= 0
            ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : value;
    }

    /// <summary>The page addresses one per line; when they do not fit in a cell, as many as fit and how many more.</summary>
    public static string Pages(IReadOnlyList<string> pages)
    {
        var text = new StringBuilder();
        for (var index = 0; index < pages.Count; index++)
        {
            var more = $"\n(+{pages.Count - index})";
            if (text.Length + pages[index].Length + 1 + more.Length > MaxCellLength)
            {
                return text.Append(more).ToString();
            }

            if (index > 0)
            {
                text.Append('\n');
            }

            text.Append(pages[index]);
        }

        return text.ToString();
    }

    private static string Date(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
