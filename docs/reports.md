# Scan reports

A finished scan can be downloaded as a report: one self-contained HTML file and the same document printed to a tagged PDF. Reports are asked for on the scan page (or with `POST /api/scans/{id}/reports`) and built by the worker, which has the browser for the PDF. Every PDF is checked against PDF/UA-1 with veraPDF in the tests ([decisions.md](decisions.md), decision 24).

## Language

The report's language (`lang`: `en`, `tr` or `de`) is chosen when it is asked for; it does not have to be the interface language. Everything in the report is in that language:

- the report's own text (`src/Eqlio.Core/Reports/ReportText.cs`);
- why a page failed or was skipped, and at which screen sizes a checked page could not be checked and why: the same texts as the web interface's scan page (`results.problem` in `web/src/locales`), kept in `ReportText.cs` and checked against those files in the tests;
- success criterion names (`src/Eqlio.Core/Wcag`);
- rule names and descriptions. Scans store the rule engine's English texts; the report looks the translation up by rule id in the same files the web interface uses, `web/src/rules/locales` ([rule-help.md](rule-help.md#rule-names-and-descriptions)). These files are built into `Eqlio.Core` as resources, so a change to a translation reaches the interface and the reports together. A text without a translation is shown in English and marked `lang="en"`.

Element markup, addresses and page titles are shown as the site gave them.

## Help links

Each issue links to the help page of its rule in the installation, `<address>/rules/<rule id>/help`, when the rule has one (every WCAG A and AA rule does). The page opens after signing in. The address is taken when the report is asked for: the `PublicUrl` setting (`EQLIO_PUBLIC_URL` in Compose, see [install.md](install.md#settings)), or else the address the request came to. Set `PublicUrl` when Eqlio is reached through a reverse proxy, so reports do not carry an internal address. Rules without a help page, such as best practices, link the rule engine's own page, which is in English.

## Full report and summary

`detail` chooses how much of each issue the report shows:

| `detail` | Shows for each issue |
|---|---|
| `full` (default) | Its name, description, severity, success criteria, counts and screen sizes, the help link, up to 20 affected pages and up to 3 example elements with their selector and HTML |
| `summary` | One table row: its name and rule, severity, how many pages and elements it was found on, and the help link |

Both list every issue under its success criterion, the score, the severity counts, every scanned page and the limits of the check; the summary says in its limits that it is one. Choose the summary for scans with many issues. Measured in the tests for a scan of 100 pages with 500 issues (5,250 elements):

| Report | HTML | PDF |
|---|---|---|
| Full | 1.7 MiB | 12.5 MiB, 964 pages |
| Summary | 155 KiB | 1.9 MiB, 47 pages |

The issue list in Eqlio, and its CSV and JSON export ([export.md](export.md)), always have every page and element.

```sh
curl -X POST -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"lang":"de","detail":"summary"}' https://eqlio.example.org/api/scans/<scan id>/reports
```

While a report of a scan in the same language and detail is being built, asking again answers that one.

## Deleting a report

A ready or failed report can be deleted with its files from the scan results, after a confirmation, or with `DELETE /api/reports/{id}`; the scan and its results stay. A report still being prepared offers no delete button.
