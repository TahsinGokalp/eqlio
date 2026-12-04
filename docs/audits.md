# Audits and page samples

The rule engine finds part of the problems a site can have. The rest needs a person, so a manual audit checks the site by hand against a WCAG version and level. A person cannot check every page of a large site; the audit is done on a sample of its pages instead. Eqlio keeps the audits of each project, helps put the sample together and records the result of every success criterion in a checklist.

## An audit

Open a project and choose **Audits** under **Manual audits**. An audit has:

| Field | Meaning |
|---|---|
| Name | Free text, up to 200 characters |
| Date | The day the audit is dated |
| WCAG version and level | 2.0, 2.1 or 2.2; A, AA or AAA. A new audit takes the project's version and level |
| Auditor | Who does the audit; free text, optional |
| Status | Draft, in progress or completed. Completed locks the audit (see [Locking](#locking-a-completed-audit)) |

## The sample

A sample has three parts:

1. **A page for each key page type**, where the site has one: the home page, sign-in, contact, search, sitemap, help, a legal page (privacy, terms, imprint), the accessibility statement, a page with a form and a document such as a PDF.
2. **One page of each section of the site**, the first segment of its address (`/products/…`, `/news/…`), up to ten sections. They stand for the kinds of service or content the site offers.
3. **Pages picked at random** from the rest, 5 unless another number from 0 to 50 is asked for.

**Suggest** builds the sample from the latest scan of the whole site that checked at least one page (or the latest scan of one page, when there is none). The key types are found from the words in each page's address and title, in English, Turkish and German: `contact`, `iletisim`, `kontakt` and so on. An address match counts more than a title match. A page that answered with something other than HTML, such as a PDF, is a document; a page the scanner took for the sign-in page is the sign-in page. Types no page was found for are named, so they can be added by hand.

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

Each criterion's page has a short guide on how to check it, in the interface language, and a link to the W3C's explanation. More detailed guided tests are planned separately.

### What the scan found

Beside each criterion the checklist shows what the rule engine found for it: issues failing a rule mapped to the criterion, and results it could not decide on, for the whole site and page by page. The findings come from the scan the sample was drawn from, or, for a sample entered by hand, from the project's latest scan of the whole site. Ignored issues, false positives and results a person decided are not a problem are left out. While a criterion has no result and the scan found failures, a failure is suggested; the suggestion is never stored as a result, a person decides.

### Evidence

A result can have up to 50 pieces of evidence: a screenshot (PNG, JPEG or WebP, up to 10 MB), an address (for example of a recording) or a CSS selector of an element, each with a note. The type of a screenshot is told from the file's first bytes, not from its name or the type the browser sends; other files are refused. Screenshots are kept in the storage volume under `audits/`, served only to a signed-in user, and removed with the audit.

### Issues from failed criteria

A failed criterion can be recorded as an issue of the project, with a description, a severity, optionally the page it failed on and an element selector, and a note. The issue's source is **manual**: it appears in the project's issue list marked as found by hand, takes statuses and notes like any issue, and is included in exports. It has no scan, so filters on screen sizes and on changes between scans leave it out, and scans never change its status. It is not part of the accessibility score, which counts scan findings only. Issues can still be recorded once the audit is locked.

## Locking a completed audit

**Lock as completed** on the checklist (or setting the status to completed through the API) completes the audit and locks it: its details, sample, results and evidence can no longer change, and requests that try answer `409` with the code `locked`. The sample is frozen too if it was not yet. Locking cannot be undone. A locked audit can still be deleted.

## API

| Method | Path | What it does |
|---|---|---|
| `GET` | `/api/projects/{id}/audits` | The project's audits, newest first, with their number of sample pages |
| `POST` | `/api/projects/{id}/audits` | Start an audit (`201`). Body: `{ "name", "date", "wcagVersion", "wcagLevel", "auditor" }`; left out, the date is today and the version and level are the project's |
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

A criterion outside the audit's standard answers `404`. In the issue list, export and detail, an issue has `source` (`scan` or `manual`); a manual issue's `ruleId` is `manual`, its `help` is its description, its `scanId` is empty, and it carries `title`, `pageUrl`, `selector` and `auditId`.

`pageType` is one of `home`, `signIn`, `contact`, `search`, `sitemap`, `help`, `legal`, `accessibilityStatement`, `service`, `form`, `document` and `other`; `reason` is `suggested`, `random` or `manual`.
