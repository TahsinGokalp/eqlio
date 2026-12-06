# Issue export

An issue list can be downloaded as CSV or JSON, with the filters and sort order it is shown with. The download holds the whole filtered list, not one page of it: it has as many issues as the list's count says, in the same order.

| Method | Path |
|---|---|
| `GET` | `/api/scans/{id}/issue-groups/export?format=csv` or `?format=json` |
| `GET` | `/api/projects/{id}/issues/export?format=csv` or `?format=json` |

Both take the filters and sort order of the [issue lists](development.md#issue-lists) (`impact`, `criterion`, `clause`, `level`, `url`, `viewport`, `kind`, `status`, `review`, `shared`, `element`, `sort`, `dir`); `page` and `pageSize` are ignored. `lang` (`en`, `tr`, `de`, `fr`) names the success criteria and, for CSV, chooses the field separator. Without `kind`, only failures are exported, as in the lists; the interface sends `kind=violation` from the issue list and `kind=needsReview` from the review list. Unknown values are refused with `400`, an unknown scan or project with `404`. The response is a download (`Content-Disposition: attachment`, file name `eqlio-issues-<date>.csv` or `.json`), is not cached and carries `X-Content-Type-Options: nosniff`.

The interface offers both downloads above the issue list and the review list, for the filters in use.

## What an issue holds

Each issue is counted as the list counts it: in the list's scan (a scan's list) or in the latest scan that found it (a project's list), limited to the occurrences the `url`, `viewport` and `element` filters keep.

| JSON field | CSV column | Meaning |
|---|---|---|
| `id` | `id` | The project's issue, as in `GET /api/issues/{id}` |
| `scanId` | `scan_id` | The scan the counts, pages and example come from |
| `kind` | `kind` | `violation` or `needsReview` |
| `ruleId` | `rule` | The rule engine's rule, such as `image-alt` |
| `impact` | `impact` | The most severe occurrence: `critical`, `serious`, `moderate` or `minor` |
| `help` | `help` | The rule's short help, as the engine gives it (English) |
| `helpUrl` | `help_url` | The rule's page; empty when there is none |
| `bestPractice` | `best_practice` | `true` / `yes` when the rule is a best practice rather than a WCAG check |
| `criteria` | `criteria` | The success criteria the rule checks: in JSON objects with `number`, `name`, `level` and `version`; in CSV `1.1.1 Non-text Content (A)`, separated by `; ` |
| `viewports` | `viewports` | Screen sizes it was found at: `desktop`, `mobile` |
| `occurrenceCount` | `occurrences` | Elements found, one per page and element |
| `pageCount` | `page_count` | Pages it was found on |
| `pages` | `pages` | Those pages' addresses, A to Z; in CSV one per line (see [Cell length](#cell-length)) |
| `firstSeenAt` | `first_seen_utc` | When a scan of the project found it first |
| `lastSeenAt` | `last_seen_utc` | When a scan of the project found it last |
| `status` | `status` | `open`, `fixed`, `ignored` or `falsePositive` |
| `reopenedAt` | `reopened_utc` | When a scan found it again after it had been fixed; empty otherwise |
| `review` | `review` | `problem`, `notProblem` or `later` for an undecided result a person has decided on; empty otherwise |
| `note` | `note` | The issue's note; empty when there is none |
| `example` | `example_page`, `example_selector`, `example_html` | The first element found: its page address, CSS selector and HTML |
| `fingerprint` | | JSON only: what tells the issue from others across scans ([issue-grouping.md](issue-grouping.md)); the command-line tool's [baseline](cli.md#baseline-fail-only-on-new-issues) matches issues by it |

Times are UTC: ISO 8601 with offset in JSON (`2026-12-03T06:28:57.804+00:00`), `2026-12-03 06:28:57` in CSV, which spreadsheets read as a date and time.

## JSON

```json
{
  "format": "eqlio-issues",
  "version": 1,
  "exportedAt": "2026-12-03T06:28:57.804+00:00",
  "language": "en",
  "scope": { "type": "project", "id": "0193b0e0-…" },
  "filters": { "impact": "critical", "kind": "violation", "sort": "rule" },
  "total": 1,
  "issues": [
    {
      "id": 101,
      "scanId": "0193b0e1-…",
      "kind": "violation",
      "ruleId": "image-alt",
      "impact": "critical",
      "help": "Images must have alternative text",
      "helpUrl": "https://example.org/rules/image-alt",
      "bestPractice": false,
      "criteria": [{ "number": "1.1.1", "name": "Non-text Content", "level": "A", "version": "2.0" }],
      "viewports": ["desktop", "mobile"],
      "occurrenceCount": 3,
      "pages": ["https://example.com/", "https://example.com/blog/"],
      "firstSeenAt": "2026-11-28T10:00:00+00:00",
      "lastSeenAt": "2026-12-03T06:20:00+00:00",
      "status": "open",
      "reopenedAt": null,
      "review": null,
      "note": null,
      "example": { "pageUrl": "https://example.com/", "selector": "#hero > img", "html": "<img src=\"hero.png\">" },
      "pageCount": 2
    }
  ]
}
```

| Field | Meaning |
|---|---|
| `format` | Always `eqlio-issues`, so a reader can tell the file from other JSON |
| `version` | The version of this layout, now `1`. It goes up when a field is removed or changes meaning; new fields may be added without a new version, so readers should ignore fields they do not know |
| `exportedAt` | When the file was made |
| `language` | The language of the criterion names |
| `scope` | The list: `type` `scan` or `project`, and its `id` |
| `filters` | The filters and sort order the file was made with, as given in the query string |
| `total` | The number of issues in `issues` |
| `issues` | The issues, in the list's order, as described above. Values that are missing are `null` |

## CSV

The file is UTF-8 with a byte order mark, which tells spreadsheets that look for it (Excel does) to read letters such as ş, ğ, İ and ü as UTF-8; in LibreOffice's text import dialog, choose the character set *Unicode (UTF-8)* if it is not already chosen. It follows RFC 4180: the first row names the columns (the CSV column names above, in English whatever the language), rows end with CRLF, and a field holding the separator, a quote or a line break is quoted, with quotes doubled.

**Separator.** Spreadsheets set up for a language that writes decimals with a comma (Turkish, German) expect fields separated by semicolons, and a comma file opens in a single column there. The separator therefore follows `lang`: a comma for `en`, a semicolon for `tr` and `de`. `delimiter=comma` or `delimiter=semicolon` chooses it explicitly.

**Formulas.** A field that starts with `=`, `+`, `-`, `@`, a tab or a carriage return would be read as a formula by a spreadsheet; scanned pages decide the help texts, addresses and HTML, so such a field gets a leading apostrophe (`'=HYPERLINK(…)`) and stays text. Excel takes the apostrophe as its mark for text and hides it; LibreOffice and other readers show it as part of the value. The JSON file holds the values unchanged.

### Cell length

A spreadsheet cell holds at most 32,767 characters. A field longer than 32,000 characters is cut there and ends with ` […]`. The `pages` column lists as many whole addresses as fit and ends with `(+N)` for the `N` left out; `page_count` always has the full number, and the JSON file always has every address.

## Large lists

The issues are sorted in the database, then read and written 100 at a time straight to the response, so the API does not hold the whole file in memory and the download starts at once. With 1,000 issues and 14,000 occurrences on 200 pages, the CSV (830 KiB) takes about 0.3 s and the JSON (1.2 MB) about 0.3 s (in-memory API against PostgreSQL in a container; `IssueFilterApiTests` prints the times).

## Tests

Checked by hand with LibreOffice Calc 7.4 (converting the downloads without its interface): with the character set UTF-8 and the separator the file was made with, the Turkish letters, the criterion names and the quoted note with a semicolon read correctly, and the escaped HTML stays text even with *Evaluate formulas* switched on, while the same HTML without the apostrophe becomes a `HYPERLINK` formula. Left to its defaults without the dialog, LibreOffice 7.4 read the file in the system's character set and the letters came out wrong, so the dialog's character set matters there. Excel was not available for testing.

`IssueExportApiTests` checks that both formats hold the filtered list in the list's order and number (also across several batches), the byte order mark and Turkish letters, the separator per language, the escaping of a field that starts like a formula (`=HYPERLINK(…)` in an element's HTML) and the cell length limit, and that unknown formats and filters, unknown lists and signed-out requests are refused.
