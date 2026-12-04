# Changelog

All notable changes to Eqlio are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html). Before version 1.0, a minor version may contain changes that are not backwards compatible; they are listed under **Changed** or **Removed** with what to do.

Each release names the database migrations that rewrite existing data (see the [migration notes](docs/install.md#migration-notes)). Security fixes are listed under **Security** and announced in a GitHub security advisory.

## [Unreleased]

### Added

- Site scanning in a real browser with axe-core, crawling from a sitemap or by following links, at desktop and mobile sizes.
- Issue lists grouped across pages, with filters, status, review decisions, screenshots and CSV or JSON export.
- An accessibility score, with a note that it is not a statement of conformance.
- Rule help pages and rule texts in English, Turkish and German.
- Explanations and suggested fixes from AI providers set up by the operator, each fix checked against the rule before it is shown.
- HTML and tagged PDF reports, with rule names and descriptions in the report's language, links to the rules' help pages in the installation, and a summary report without element examples for large scans.
- Personal API tokens and an OpenAPI description of the API. A token can be given a lifetime (7, 30, 90 or 365 days, or none) and be limited to reading.
- A theme colour for the panel, chosen from palettes checked for contrast or entered as the organisation's own colour.
- A visitor toolbar with display settings and reading aloud, served by the installation or hosted by the site itself.
- A production Docker Compose stack with backup and restore scripts. It pulls the API and worker images, which each release publishes to the GitHub Container Registry; building them from source stays possible with `compose.build.yml`.
- Contribution guide, code of conduct, security policy, and issue and pull request templates.
- An end-to-end test of the whole scenario in English, Turkish and German against a clean installation.
- Why a scan or a page failed, and why a page could not be checked at a screen size, is stored as a code with values and shown in English, Turkish and German.
- The scan page reads its page table, its issues and each rule's elements a page at a time from the API (`/api/scans/{id}/pages`, `/rule-groups` and `/findings`), so a scan of thousands of pages opens quickly.
- A status or review decision can be given to every issue that matches the list's filters at once, after confirming how many will change (`POST /api/scans/{id}/issue-groups/status`, `/api/projects/{id}/issues/status`).
- Each completed scan is compared with the project's completed scan before it: new, fixed, recurring and reopened issues, on the pages both scans checked at the same screen sizes, so an issue on a page that could not be loaded is not counted as fixed. The scan page shows what changed, a scan's issue list filters by it (`change=new|reopened|recurring`), reports summarise it, and `GET /api/scans/{id}/comparison` compares any two scans of a project (`ScanComparison` migration adds tables and columns only).
- Issue lists can be filtered to issues of shared elements found on several pages, or to issues on one page only (`shared`), and by part of an element's selector or HTML (`element`); exports and changes to every matching issue take the same filters.
- Scheduled scans: a project can be scanned daily, weekly on chosen days or monthly, at a time in a time zone. A run is skipped and recorded while a scan of the project is still waiting or running, a run missed while no worker ran is made up once, and scheduled scans have their own limit on how many run at once (`Scanner:ScheduledConcurrency`). The project page shows the next and last run, and each scan says whether someone or the schedule started it (`ScanSchedules` migration adds columns only).
- Alerts by e-mail when a scan finds new critical (or critical and serious) issues, fails, or lowers the score by a chosen number of points, in the project's language with a plain-text and an accessible HTML part, through a mail server set under **Settings → E-mail** ([alerts.md](docs/alerts.md)). Outgoing webhooks for `scan.completed`, `scan.failed`, `issues.new` and `issues.fixed`, signed with HMAC-SHA256, tried again on failure and recorded, with a versioned JSON schema ([webhooks.md](docs/webhooks.md)). Webhook addresses pass the same internal-network check as scanned sites, so the API now reads `EQLIO_ALLOWED_PRIVATE_TARGETS` too. The mail password and webhook secrets are encrypted with the secrets key ring and never sent back (`Alerts` migration adds tables and columns only).
- Scans of sites that need signing in: a project can hold HTTP basic authentication, request headers and cookies, sent only to its own site and never to other sites its pages load from or redirect to. They are encrypted with a new key ring of their own, the `site-keys` volume, which the API and the worker share (the worker still has no access to the other secrets), and never sent back. A page answering `401` or `403` or ending on the sign-in page makes the scanner check the start page again; if the session ended, the scan stops as interrupted and says why, and if the site did not accept the details, it fails on its start page. The project page suggests exclude patterns for sign-out links ([site-authentication.md](docs/site-authentication.md); `SiteAuthentication` migration adds a column only).
- Manual audits of a project with a page sample: a page for each key page type (home, sign-in, contact, search, sitemap, help, legal page, accessibility statement, a form, a document), one page of each section of the site and pages picked at random, suggested from the latest scan and changed by hand. The seed of the random pages is stored, so the same pages can be drawn again; once the audit starts, the sample is frozen and every change to it is recorded ([audits.md](docs/audits.md); `Audits` migration adds tables only).
- An audit checklist with every success criterion of the audit's standard: passed, failed, not applicable or not checked, for the whole criterion and page by page, with notes, evidence (screenshots, addresses, element selectors) and a record of who set what and when. A failure on any page fails the criterion. What the latest scan found is shown beside each criterion, and a failure it found is suggested; a person decides. A failed criterion can be recorded as an issue, which the project's issue list shows as found by hand. A completed audit is locked and cannot change ([audits.md](docs/audits.md#the-checklist); `AuditChecklist` migration adds tables and columns only).
- Results of an audit by criterion: what the scan found and a person's result side by side, the status, the evidence, and a summary by status. The status comes from a person's results only, so a criterion the scan found clean stays not evaluated until someone checks it, and the share of criteria met is given only once every criterion is evaluated. The table downloads as CSV or JSON, and as an audit report in HTML and tagged PDF in English, Turkish or German ([audits.md](docs/audits.md#results-by-criterion); `AuditReports` migration adds a table only).
- Audits against Türkiye's Level A checklist for websites and mobile applications (V2.2.30.01): the list's 126 questions with its branching, answered yes, no or not applicable with an explanation and evidence, beside what the scan found for each criterion; the review commission and the automated, manual and user tests; and a review report in Turkish as HTML and tagged PDF. Questions are shown as short summaries with a link to the ministry's document ([turkey-checklist.md](docs/turkey-checklist.md); `TurkeyChecklist` migration adds tables and columns only).
- Guided tests for an audit: keyboard, forms, images, headings and page structure, and media, step by step with what to do and what to expect, answered yes, no or not applicable on a sample page and resumable at any step. Each scan now keeps every page's images, headings, form fields, media, landmarks and skip links, so the tests list them to judge one by one. The answers are recorded as checklist results on request; content is in plain files in English, Turkish and German ([guided-tests.md](docs/guided-tests.md); `GuidedTests` migration adds tables only).
- Trend charts on the project page: the score, the counted issues by severity, and the new, back again and fixed issues of each scan over a chosen period, each with a table of the same data, reachable with the keyboard and told apart by marker shape, line style or fill as well as colour (`GET /api/projects/{id}/trend`).

### Changed

- Reports give the full reason a page failed or was skipped, and why a checked page could not be checked at a screen size, in the report's language, as the scan page does.
- Issue lists in the interface show open issues by default; other statuses, or all of them (`status=all` in the address), can be chosen in the status filter.
- The `level` filter of the issue lists, exports and changes to every matching issue is cumulative as in WCAG: `AA` means levels A and AA, `AAA` all three. Before, `AA` kept only level AA criteria.
- Without `kind`, the issue lists, exports and changes to every matching issue of the API take failures only (`violation`), as the interface does. Before, they took undecided results too; send `kind=violation,needsReview` for both.
- An element the rule engine could not decide on and later finds failing (or the other way round) stays the same issue, which takes the new finding type; before, it became a new issue. The `IssueFingerprintWithoutKind` migration computes stored issue fingerprints again and merges an element stored as two issues into one, keeping the status of the one found last.
- The side menu remembers whether it is open in the browser's local storage instead of a cookie, so the state is not sent to the server.
- Project names are unique regardless of case in the database too, so two projects with one name can no longer be created at the same time. The `ProjectNameUnique` migration renames projects whose names already clash by adding ` (2)`, ` (3)` and so on.

### Security

- A stored AI provider key is only sent to the address and type it was entered for; moving a provider needs the key again. Provider redirects are not followed.
- The web interface is sent with a content security policy, may not be framed, and sends no referrer to other sites.
- The session and secrets key rings can be encrypted with a certificate (`compose.key-certificate.yml`); backups then cannot be read without it.
- With `EQLIO_TRUSTED_PROXIES=*`, only the nearest proxy's entry in `X-Forwarded-For` is used, so the sign-in limits per address cannot be avoided with a forged header. The nginx example no longer passes on a client's header.
- Wrong passwords lock out only the client address they came from (5 tries); the account itself is locked after 50 wrong passwords from any addresses, so knowing an e-mail address is no longer enough to keep its owner out.
- Invalid API tokens are limited per client address (20 a minute), after which the address gets `429` without the tokens being looked up.
- Signing out ends every session of the user within a minute, so a copied session cookie stops working too.
- IPv4-translated IPv6 addresses (`::ffff:0:0:0/96`) are refused as scan targets.
- The documentation explains that an allowed internal host name is trusted for every address it resolves to, and that an outgoing proxy which can reach internal networks must refuse them itself.

[Unreleased]: https://github.com/TahsinGokalp/eqlio/commits/develop
