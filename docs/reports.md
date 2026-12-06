# Scan reports

A finished scan can be downloaded as a report: one self-contained HTML file and the same document printed to a tagged PDF. Reports are asked for on the scan page (or with `POST /api/scans/{id}/reports`) and built by the worker, which has the browser for the PDF. Every PDF is checked against PDF/UA-1 with veraPDF in the tests ([decisions.md](decisions.md), decision 24).

## Language

The report's language (`lang`: `en`, `tr`, `de` or `fr`) is chosen when it is asked for; it does not have to be the interface language. Everything in the report is in that language:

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

## Branding

Administrators set the organisation's name and a logo under **Settings → Appearance → Reports** (`PUT /api/report-branding` and `PUT /api/report-branding/logo`). A project can have its own logo on its settings page (`PUT /api/projects/{id}/report-logo`), which its reports show instead of the installation's.

- **What is shown.** Scan reports, audit reports and accessibility statements start with a banner: the logo as an image with its text alternative, then the organisation's name as text. Without a name or a logo there is no banner. The note that a report was made with Eqlio stays in the footer. The Turkish review report keeps its own layout without a logo ([decisions.md](decisions.md), decision 48).
- **Colour.** Headings and the rules above them take the panel's theme colour. Reports are printed on white, so a colour with less than 4.5:1 against white is replaced by the default colour; every ready palette has enough.
- **The logo.** PNG or SVG, at most 256 KiB, with a text alternative of up to 200 characters, which is required. An SVG is cleaned when it is uploaded: only drawing elements and attributes are kept, and scripts, event handlers, embedded HTML, animations, style sheets and references to anything outside the file are removed; a file with a document type declaration is refused. The logo is written into the report as a `data:` image, so the HTML file still loads nothing and the report's content security policy allows only that.
- **PDF.** The logo becomes a `Figure` in the PDF's structure with the text alternative as its `/Alt`, and is no taller than 4rem, so it prints legibly without pushing the content down.
- Changes apply to reports built afterwards; reports already built keep what they showed.

## Sharing by link

A ready report can be shared with someone who has no account, such as a contractor or a manager: **Share** next to a ready scan report, audit report or statement file (`POST /api/reports/{id}/shares`, `POST /api/audit-reports/{id}/shares`).

- **What it opens.** The link, `<address>/shared/<secret>`, shows that report's HTML file in the browser and nothing else: no other page, file or API endpoint of Eqlio accepts the secret, and it is no API token. A report never changes once built, so the link shows the report as it was; reports carry no screenshots. The PDF is not offered through the link.
- **Lifetime.** 1 to 365 days, 30 by default. An expired or revoked link, a link to a deleted report (also one removed by the [retention rules](retention.md)) and an unknown link all answer the same `404` page.
- **Password.** Optional, 8 to 200 characters, stored as a salted hash. The page asks for it in the report's language before showing the report; send it separately from the link.
- **The secret.** 256 random bits, shown once, when the link is created; only its SHA-256 hash is stored. The secret is taken out of the request's path before routing, and the host's request lines are not logged, so it does not reach Eqlio's log. A reverse proxy in front of Eqlio may log paths of its own; turn that off for `/shared/` if its logs are kept.
- **Headers.** `X-Robots-Tag: noindex, nofollow, noarchive`, `Referrer-Policy: no-referrer` (the sites the report links to do not learn the link), `Cache-Control: no-store`, and a content security policy that allows only the report's inline styles and its logo, in a sandbox.
- **Rate limits.** After 20 unknown, expired or revoked links in a minute from one client address, that address gets `429` for the rest of the minute, before anything is looked up. After 5 wrong passwords for a link from one address, that address is blocked from the link for 15 minutes; after 50 from any addresses, the link itself is. The counts are kept in memory (`ReportSharing__InvalidLinkLimit`, `…InvalidLinkWindow`, `…PasswordAttemptLimit`, `…LinkPasswordAttemptLimit`, `…PasswordLockout`).
- **The project's links.** The project page lists the links that still work: the report, who created the link and when, when it expires, when it was last opened (to the minute) and how many times, and whether it asks for a password. Members revoke them there (`DELETE /api/report-shares/{id}`). Creating and revoking a link are written to the audit log ([audit-log.md](audit-log.md)).
- **Turning it off.** `EQLIO_REPORT_SHARING=false` ([install.md](install.md#settings); `ReportSharing__Enabled` outside Compose) stops new links and makes every existing link answer `404`; the links are kept and work again when it is turned back on.

## Deleting a report

A ready or failed report can be deleted with its files from the scan results, after a confirmation, or with `DELETE /api/reports/{id}`; the scan and its results stay. A report still being prepared offers no delete button.
