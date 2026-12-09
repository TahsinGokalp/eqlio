# Audits and page samples

The rule engine finds part of the problems a site can have. The rest needs a person, so a manual audit checks the site by hand against a WCAG version and level, against the clauses of EN 301 549 for web content ([en-301-549.md](en-301-549.md)) or against Türkiye's Level A checklist ([turkey-checklist.md](turkey-checklist.md)). A person cannot check every page of a large site; the audit is done on a sample of its pages instead. Eqlio keeps the audits of each project, helps put the sample together and records the result of every success criterion in a checklist.

## An audit

Open a project and choose **Audits** under **Manual audits**. An audit has:

| Field | Meaning |
|---|---|
| Name | Free text, up to 200 characters |
| Date | The day the audit is dated |
| WCAG version and level | 2.0, 2.1 or 2.2; A, AA or AAA. A new audit takes the project's version and level |
| Auditor | Who does the audit; free text, optional |
| Status | Draft, in progress or completed. Completed locks the audit (see [Locking](#locking-a-completed-audit)) |
| Standard | WCAG success criteria, EN 301 549, the test steps for Germany's BITV 2.0, France's RGAA or Türkiye's Level A checklist, chosen when the audit is started. EN 301 549 takes its version too (V3.2.1 or V4.1.1), which fixes the WCAG version and level, and lists its clauses in the standard's order, including those checked by hand only ([en-301-549.md](en-301-549.md#audits-against-en-301-549)). The BITV 2.0 test steps take a version of EN 301 549 the same way, split two of its clauses into parts and add the checks BITV 2.0 makes for websites of public bodies ([bitv.md](bitv.md#audits)). The RGAA lists its 106 criteria, follows WCAG 2.1 Levels A and AA and adds its conformance rates; its report is in French ([rgaa.md](rgaa.md#audits)). The checklist is answered against WCAG 2.2 Level A and adds the platform (website or mobile application) and the institution ([turkey-checklist.md](turkey-checklist.md)) |

## The sample

A sample has three parts:

1. **A page for each key page type**, where the site has one: the home page, sign-in, contact, search, sitemap, help, a legal page (privacy, terms, imprint), the accessibility statement, a page with a form and a document such as a PDF.
2. **One page of each section of the site**, the first segment of its address (`/products/…`, `/news/…`), up to ten sections. They stand for the kinds of service or content the site offers.
3. **Pages picked at random** from the rest, 5 unless another number from 0 to 50 is asked for.

**Suggest** builds the sample from the latest scan of the whole site that checked at least one page (or the latest scan of one page, when there is none). The key types are found from the words in each page's address and title, in every interface language: `contact`, `iletisim`, `kontakt`, `mentions-legales` and so on. An address match counts more than a title match. A page that answered with something other than HTML, such as a PDF, is a document; a page the scanner took for the sign-in page is the sign-in page. Types no page was found for are named, so they can be added by hand.

The suggestion is a starting point. Each page's type can be changed, pages can be removed and others added by hand with a note on why. Nothing is stored until **Save the sample**. Each page keeps its type and the reason it is there: suggested for its type, picked at random, or added by hand.

### Drawing the same random pages again

The random pages depend on a seed. Each page gets a number computed from the seed and its address (SHA-256), and the pages with the smallest numbers are picked. The seed is stored with the sample, together with the scan it was drawn from and the number of random pages, so the same seed on the same scan picks the same pages again, on any installation and in any order the pages are read. Leave the seed empty for a new draw. In the interface, suggesting again with the stored seed draws from the stored scan.

## Freezing the sample

Once the audit starts, its sample should not change without a trace. Freeze it with **Freeze the sample**, or set the audit to in progress or completed, which freezes it too. A frozen sample can still change, but every page added, removed or changed (its type, reason, title or note) is recorded with who made the change and when, and listed on the audit page. A sample cannot be unfrozen.

## The checklist

Choose **Open the checklist** on the audit. It lists every success criterion of the audit's WCAG version and level (WCAG 2.2 AA: 55 criteria; 4.1.1 Parsing only for 2.0 and 2.1), with progress: how many criteria have an overall result.

Each criterion takes a result: **passed**, **failed**, **not applicable** or **not checked**, with a note. A result can be given for the whole criterion and for each page of the sample. The overall result is derived:

1. a failure on any page, or for the whole criterion, fails the criterion;
2. otherwise the result given for the whole criterion counts;
3. otherwise, once every page has a result, the criterion passes if any page passed, and is not applicable if none did;
4. while a page is still open, the criterion is not checked.

Only the pages now in the sample count; the results of a page removed from the sample are kept but no longer count. Every change of a result or note is recorded with who made it and when, and listed on the criterion's page.

Each criterion's page has a short guide on how to check it, in the interface language, and a link to the W3C's explanation. For the keyboard, forms, images, headings and media, the [guided tests](guided-tests.md) go through the checks step by step and record their results here. The [workspace](audit-workspace.md) gives every A and AA criterion written test steps, findings, assignments, a second person's confirmation and retest rounds, and records its results here too.

### What the scan found

Beside each criterion the checklist shows what the rule engine found for it: issues failing a rule mapped to the criterion, and results it could not decide on, for the whole site and page by page. The findings come from the scan the sample was drawn from, or, for a sample entered by hand, from the project's latest scan of the whole site. Ignored issues, false positives and results a person decided are not a problem are left out. While a criterion has no result and the scan found failures, a failure is suggested; the suggestion is never stored as a result, a person decides.

### Evidence

A result can have up to 50 pieces of evidence: a screenshot (PNG, JPEG or WebP, up to 10 MB), an address (for example of a recording) or a CSS selector of an element, each with a note. The type of a screenshot is told from the file's first bytes, not from its name or the type the browser sends; other files are refused. Screenshots are kept in the storage volume under `audits/`, served only to a signed-in user, and removed with the audit.

### Issues from failed criteria

A failed criterion can be recorded as an issue of the project, with a description, a severity, optionally the page it failed on and an element selector, and a note. The issue's source is **manual**: it appears in the project's issue list marked as found by hand, takes statuses and notes like any issue, and is included in exports. It has no scan, so filters on screen sizes and on changes between scans leave it out, and scans never change its status. It is not part of the accessibility score, which counts scan findings only. Issues can still be recorded once the audit is locked.

## Locking a completed audit

Sessions in which experts using assistive technology, or users with disabilities, try tasks on the site are recorded with the audit too, and issues can be recorded from what they observed ([user-tests.md](user-tests.md)).

A completed and locked audit can be the basis of an [accessibility statement](statements.md) and, for an audit against WCAG or EN 301 549, of an [accessibility conformance report](conformance-reports.md).

**Lock as completed** on the checklist (or setting the status to completed through the API) completes the audit and locks it: its details, sample, results and evidence can no longer change, and requests that try answer `409` with the code `locked`. The sample is frozen too if it was not yet. Locking cannot be undone. A locked audit can still be deleted.

## Results by criterion

**Show results by criterion**, on the audit or the checklist, puts every success criterion of the audit's standard in one table, with what the scan found and what a person found side by side:

| Column | What it holds |
|---|---|
| Success criterion | Its number, name and level, linked to its page in the checklist |
| Automated result | What the rule engine found, from the same scan as the checklist ([What the scan found](#what-the-scan-found)): **failures found** with their number; **no failures found** by the rules that check it; **not covered**, when no rule checks it; or **no scan** to compare with. Results for a person to review are counted below it |
| Manual result | The overall result a person's results add up to ([The checklist](#the-checklist)), how many sample pages are checked and failed, and the note for the whole criterion |
| Status | Passed, failed, not applicable or not evaluated (see below) |
| Evidence | Each screenshot (a link to its file), address and element selector, with its page and note. Evidence of a page no longer in the sample is left out |

These are the results of this audit, on its sample of pages; the table, its downloads and the report say so, and none of them is a statement of conformance of the whole site.

### How the status is told

The status comes from a person's results only:

| Manual result | Status |
|---|---|
| Failed | Failed |
| Passed | Passed |
| Not applicable | Not applicable |
| Not checked | Not evaluated |

So, following the rules of [The checklist](#the-checklist):

1. a failure for the whole criterion or on any sample page makes it **failed**;
2. otherwise the result given for the whole criterion counts: **passed** or **not applicable**;
3. otherwise, once every sample page has a result, it is **passed** if it passed on a page and **not applicable** if it was not applicable on every page;
4. until then it is **not evaluated**.

The automated result never changes the status. A criterion the scan found no failure for is not evaluated until a person gives it a result: the rules check only part of a criterion, and *no failures found* is not *passed*. Failures the scan found are not a failure of the criterion either; the checklist suggests one, and a person decides.

### Summary

Above the table the criteria are counted by status: passed, failed, not applicable and not evaluated. The **share of criteria met** is the passed and not applicable criteria as a share of all criteria of the standard, rounded down to a whole percent. It is given only once no criterion is not evaluated; until then the summary says how many are not evaluated instead, because a share of the evaluated criteria alone would read as more than the audit has shown.

### Downloads

**Download CSV** and **Download JSON** give the whole table, with the criterion names in the interface language (`lang`). The file is named `eqlio-audit-<audit date>.csv` or `.json`, is not cached and carries `X-Content-Type-Options: nosniff`.

The CSV is written like the [issue export](export.md#csv): UTF-8 with a byte order mark, a comma for English and a semicolon for the other languages unless `delimiter=comma` or `semicolon` is given, a text that starts like a formula kept as text. Its columns:

| Column | Meaning |
|---|---|
| `criterion`, `name`, `level`, `version` | The criterion |
| `automation` | How much of it the rule engine can check: `automated`, `partial` or `manual` |
| `automated` | `violations`, `clean`, `notCovered` or `noScan` |
| `violations`, `needs_review` | Issues the scan found failing, and results it could not decide on that no one has decided yet |
| `manual` | The overall result of a person's results: `pass`, `fail`, `notApplicable` or `notChecked` |
| `own_result` | The result given for the whole criterion |
| `pages_checked`, `pages_failed`, `sample_pages` | Sample pages with a result, those it failed on, and all sample pages |
| `status` | `passed`, `failed`, `notApplicable` or `notEvaluated` |
| `note` | The note for the whole criterion |
| `evidence_count`, `evidence` | The evidence, one per line: `kind: value (page) – note` |
| `en301549_clause` | For an audit against EN 301 549 or under BITV 2.0, the clause the row stands for; empty otherwise |
| `bitv_step` | For an audit under BITV 2.0, the test step the row stands for, such as `9.1.1.1a` or `BITV-4.1`; empty otherwise |
| `rgaa_criterion` | For an audit under the RGAA, the criterion the row stands for, such as `1.1` ([rgaa.md](rgaa.md)); empty otherwise |
| `rgaa_wcag` | For an audit under the RGAA, the WCAG success criteria the criterion maps to, separated by spaces; empty otherwise |

The JSON holds the same table with the audit's details, the sample pages and the summary:

```json
{
  "format": "eqlio-audit-results",
  "version": 1,
  "exportedAt": "2026-12-04T12:00:00+00:00",
  "language": "en",
  "audit": {
    "auditId": "…", "projectId": "…", "projectName": "Example", "siteUrl": "https://example.com/",
    "auditName": "Spring audit", "date": "2026-12-04", "auditor": null, "auditStatus": "inProgress",
    "wcagVersion": "2.2", "wcagLevel": "AA", "lockedAt": null, "scanId": "…", "scanCreatedAt": "…",
    "pages": [{ "url": "https://example.com/", "title": "Home", "pageType": "home" }],
    "summary": { "total": 55, "passed": 1, "failed": 1, "notApplicable": 1, "notEvaluated": 52, "metPercent": null },
    "criteria": [
      {
        "number": "1.1.1", "name": "Non-text Content", "level": "A", "version": "2.0", "automation": "partial",
        "understandingUrl": "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content",
        "automated": "violations", "violations": 1, "needsReview": 0, "manual": "fail", "own": "notChecked", "note": null,
        "pagesChecked": 1, "pagesFailed": 1, "status": "failed",
        "evidence": [{ "id": 1, "kind": "url", "pageUrl": null, "value": "https://example.com/recording", "note": null, "filePath": null }]
      }
    ]
  }
}
```

`version` is raised when a field is removed or changes meaning; new fields keep it. A screenshot's `filePath` is its address in the API, relative to the installation.

### Audit report

The same results can be downloaded as an audit report: one self-contained HTML file and the same document printed to a tagged PDF, built by the worker like the [scan reports](reports.md) and checked against PDF/UA-1 in the tests. The report's language (`en`, `tr`, `de` or `fr`) is chosen when it is asked for, the project's report language by default. It has:

- a notice that it is the result of this audit, on a sample of pages, and not a statement of conformance of the whole site;
- a summary: the project, the audit, its date, auditor, standard and status, whether it is locked, the scan the automated results come from, and the criteria by status with the share of criteria met (or why it is not given);
- the table of every criterion, as above;
- the sample pages with their type;
- how the status is told, and the limits: the sample, the automated results, and, for an audit not yet locked, that its results may have changed since.

A report shows the audit as it is when the worker builds it. Screenshots are not part of the file; they are linked at the installation's address (the `PublicUrl` setting, or the address the request came to), and open after signing in. Reports are deleted with the audit.

## API

| Method | Path | What it does |
|---|---|---|
| `GET` | `/api/projects/{id}/audits` | The project's audits, newest first, with their number of sample pages |
| `POST` | `/api/projects/{id}/audits` | Start an audit (`201`). Body: `{ "name", "date", "wcagVersion", "wcagLevel", "auditor", "standard", "checklistVersion" }`; left out, the date is today and the version and level are the project's. `standard` is `wcag` (the default), `turkeyLevelA`, `en301549`, `bitv` or `rgaa`; for `en301549` and `bitv`, `checklistVersion` is the version of EN 301 549, `3.2.1` (the default) or `4.1.1`; `rgaa` is RGAA 4.1.2 against WCAG 2.1 AA |
| `GET` | `/api/projects/{id}/audits/{auditId}` | The audit with its sample: `scanId`, `seed`, `randomCount`, `frozenAt`, `frozenBy`, `pages` and the `changes` made since it was frozen (newest first, at most 200) |
| `PUT` | `/api/projects/{id}/audits/{auditId}` | Replace the details; add `"status": "draft"`, `"inProgress"` or `"completed"`. A status other than draft freezes the sample; `completed` locks the audit |
| `DELETE` | `/api/projects/{id}/audits/{auditId}` | Remove the audit with its sample |
| `POST` | `/api/projects/{id}/audits/{auditId}/sample/suggestion` | Suggest a sample; nothing is stored. Body: `{ "scanId", "seed", "randomCount" }`, all optional. The answer carries the scan, the seed used, the `pages` and the `missing` key types |
| `PUT` | `/api/projects/{id}/audits/{auditId}/sample` | Replace the sample. Body: `{ "pages": [{ "url", "title", "pageType", "reason", "note" }], "scanId", "seed", "randomCount" }`; at most 200 pages, each address once |
| `POST` | `/api/projects/{id}/audits/{auditId}/sample/freeze` | Freeze the sample; freezing it again changes nothing |

| `POST` | `/api/projects/{id}/audits/{auditId}/lock` | Lock the audit as completed; locking it again changes nothing |
| `GET` | `/api/projects/{id}/audits/{auditId}/checklist` | Every criterion of the audit's standard with its overall result, its own result, the suggestion, page counts, scan findings and evidence count; `?lang=` names the criteria |
| `GET` | `/api/projects/{id}/audits/{auditId}/criteria/{number}` | One criterion: its own result, the result of each sample page with the scan findings on it, up to 50 scan issues, the evidence, the latest 100 changes and the issues recorded from it |
| `PUT` | `/api/projects/{id}/audits/{auditId}/criteria/{number}/result` | Set a result. Body: `{ "pageUrl", "outcome", "note" }`; without `pageUrl` the result is for the whole criterion. `outcome` is `notChecked`, `pass`, `fail` or `notApplicable` |
| `POST` | `/api/projects/{id}/audits/{auditId}/criteria/{number}/evidence` | Add evidence (`201`), as `multipart/form-data`: `kind` (`screenshot`, `url`, `selector`), `file` or `value`, and optionally `pageUrl` and `note` |
| `GET` | `/api/projects/{id}/audits/{auditId}/evidence/{evidenceId}/file` | A screenshot's file |
| `DELETE` | `/api/projects/{id}/audits/{auditId}/evidence/{evidenceId}` | Remove evidence |
| `POST` | `/api/projects/{id}/audits/{auditId}/criteria/{number}/issues` | Record an issue from a failed criterion (`201`). Body: `{ "title", "pageUrl", "selector", "impact", "note" }`; a page must be one the criterion failed on, unless it failed as a whole |
| `GET` | `/api/projects/{id}/audits/{auditId}/table` | Every criterion with the automated result, the manual result, the status and the evidence, the sample pages and the summary; `?lang=` names the criteria |
| `GET` | `/api/projects/{id}/audits/{auditId}/table/export` | The table as a download: `?format=csv` or `json`, `lang`, and for CSV `delimiter` (`comma`, `semicolon`) |
| `GET` | `/api/projects/{id}/audits/{auditId}/reports` | The audit's latest 20 reports, newest first, and the project's report language (French for an audit under the RGAA) |
| `POST` | `/api/projects/{id}/audits/{auditId}/reports` | Queue an audit report (`202`). Body: `{ "lang" }` (for an audit under the RGAA only `fr`); while one in that language is waiting or being built, that one is answered |
| `GET` | `/api/audit-reports/{reportId}` | One audit report: `status` is `pending`, `running`, `ready` or `failed` |
| `GET` | `/api/audit-reports/{reportId}/html`, `/pdf` | Download a ready report |
| `DELETE` | `/api/audit-reports/{reportId}` | Delete a report and its files |

A criterion outside the audit's standard answers `404`. In the issue list, export and detail, an issue has `source` (`scan` or `manual`); a manual issue's `ruleId` is `manual`, its `help` is its description, its `scanId` is empty, and it carries `title`, `pageUrl`, `selector` and `auditId`.

`pageType` is one of `home`, `signIn`, `contact`, `search`, `sitemap`, `help`, `legal`, `accessibilityStatement`, `service`, `form`, `document` and `other`; `reason` is `suggested`, `random` or `manual`.
