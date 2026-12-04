# Audits and page samples

The rule engine finds part of the problems a site can have. The rest needs a person, so a manual audit checks the site by hand against a WCAG version and level. A person cannot check every page of a large site; the audit is done on a sample of its pages instead. Eqlio keeps the audits of each project and helps put the sample together. The checks themselves are not recorded yet.

## An audit

Open a project and choose **Audits** under **Manual audits**. An audit has:

| Field | Meaning |
|---|---|
| Name | Free text, up to 200 characters |
| Date | The day the audit is dated |
| WCAG version and level | 2.0, 2.1 or 2.2; A, AA or AAA. A new audit takes the project's version and level |
| Auditor | Who does the audit; free text, optional |
| Status | Draft, in progress or completed |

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

## API

| Method | Path | What it does |
|---|---|---|
| `GET` | `/api/projects/{id}/audits` | The project's audits, newest first, with their number of sample pages |
| `POST` | `/api/projects/{id}/audits` | Start an audit (`201`). Body: `{ "name", "date", "wcagVersion", "wcagLevel", "auditor" }`; left out, the date is today and the version and level are the project's |
| `GET` | `/api/projects/{id}/audits/{auditId}` | The audit with its sample: `scanId`, `seed`, `randomCount`, `frozenAt`, `frozenBy`, `pages` and the `changes` made since it was frozen (newest first, at most 200) |
| `PUT` | `/api/projects/{id}/audits/{auditId}` | Replace the details; add `"status": "draft"`, `"inProgress"` or `"completed"`. A status other than draft freezes the sample |
| `DELETE` | `/api/projects/{id}/audits/{auditId}` | Remove the audit with its sample |
| `POST` | `/api/projects/{id}/audits/{auditId}/sample/suggestion` | Suggest a sample; nothing is stored. Body: `{ "scanId", "seed", "randomCount" }`, all optional. The answer carries the scan, the seed used, the `pages` and the `missing` key types |
| `PUT` | `/api/projects/{id}/audits/{auditId}/sample` | Replace the sample. Body: `{ "pages": [{ "url", "title", "pageType", "reason", "note" }], "scanId", "seed", "randomCount" }`; at most 200 pages, each address once |
| `POST` | `/api/projects/{id}/audits/{auditId}/sample/freeze` | Freeze the sample; freezing it again changes nothing |

`pageType` is one of `home`, `signIn`, `contact`, `search`, `sitemap`, `help`, `legal`, `accessibilityStatement`, `service`, `form`, `document` and `other`; `reason` is `suggested`, `random` or `manual`.
