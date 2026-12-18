# Accessibility conformance reports

Buyers of software, public bodies in the United States in particular, often ask a vendor for an accessibility conformance report: a document that names the product, says how it was evaluated and gives, for every criterion of the standards it covers, a conformance level with remarks. Eqlio drafts one from a completed audit ([audits.md](audits.md)), lets a person choose every level and write every remark, and builds it as an accessible HTML page, a tagged PDF, an editable word-processing document and a machine-readable OpenACR file.

**The company that publishes the report is responsible for it.** Eqlio prepares a draft from the audit; it does not choose a level for anyone and makes no statement of conformance. The interface says so on every report page, and every report ends with a sentence naming the company as responsible for its content and accuracy.

## Sources and naming

Read on 9 December 2026.

| Source | What Eqlio takes from it |
|---|---|
| The Information Technology Industry Council's template for these reports, version 2.5Rev (April 2025), in four editions: [WCAG](https://www.itic.org/report/vpat-2-5rev-wcag-april-2025/), [508](https://www.itic.org/report/vpat-2-5rev-508-april-2025/), [EU](https://www.itic.org/report/vpat-2-5rev-eu-april-2025/) and [INT](https://www.itic.org/report/vpat-2-5rev-int-april-2025/) ([overview](https://www.itic.org/voluntary-product-accessibility-template-vpat/)) | The common structure only: product details, evaluation methods, applicable standards, terms, one table per chapter with the columns criterion, conformance level and remarks, and the five level names, which are the terms such reports generally use |
| GSA OpenACR, [github.com/GSA/openacr](https://github.com/GSA/openacr), schema [`openacr-0.1.0.json`](https://github.com/GSA/openacr/blob/main/schema/openacr-0.1.0.json) and catalog data [`508.yaml`](https://github.com/GSA/openacr/blob/main/catalog/data/508.yaml) and [`en-301-549.yaml`](https://github.com/GSA/openacr/blob/main/catalog/data/en-301-549.yaml) | The format of the machine-readable file, the chapter keys, the criterion numbers and the English titles of the Section 508 chapters and the EN 301 549 clauses |
| [Revised Section 508 standards](https://www.access-board.gov/ict/) (published 18 January 2017, corrected 22 January 2018) | Chapters 3 to 6, through the OpenACR catalog |
| [EN 301 549 V3.2.1 (2021-03)](https://www.etsi.org/deliver/etsi_en/301500_301599/301549/03.02.01_60/en_301549v030201p.pdf) | Clauses 4 to 13, through the OpenACR catalog; clause numbers and short titles only, as in [en-301-549.md](en-301-549.md) |

### The template's name

"VPAT" and "Voluntary Product Accessibility Template" are registered service marks of the Information Technology Industry Council (ITI). The template's own text allows its use without ITI membership and in other formats such as HTML or PDF, but only with the mark written as "VPAT®" and only for a report that keeps to its "Essential Requirements for Authors"; deviating from them "precludes vendors from referencing the template by name". Among those requirements, every criterion of a level must be answered, and "Not Evaluated" may be used for Level AAA criteria only. The template file has no licence that allows its instruction text to be copied into other software.

An Eqlio report can be drafted from an audit that left criteria not evaluated, and says so instead of hiding it (see [Not complete](#not-complete)), so it cannot promise to keep to those requirements. Eqlio therefore **does not use the template's name or text**: the report is called an "Accessibility Conformance Report", is laid out by Eqlio, and its editions are called WCAG, Section 508, EU and International. The definitions of the five levels are Eqlio's own wording. A company that wants to publish its report under the template's name can take the editable document, check it against the template's requirements and add the name and the service mark notice itself.

### OpenACR

OpenACR is a work of the United States government, in the public domain in the United States, and dedicated worldwide to the public domain under CC0 1.0 ([LICENSE.md](https://github.com/GSA/openacr/blob/main/LICENSE.md)); the project's WCAG data files are under the W3C licence, and Eqlio does not use them (the WCAG names come from its own catalog). The schema version is 0.1.0, the repository's last change was on 12 March 2024. The schema and the two catalog files are copied unchanged into `tests/Eqlio.Tests/Conformance/OpenAcr` with a note on their source; the tests check every OpenACR file Eqlio writes against the schema and compare Eqlio's criteria with the catalog files.

## Editions

| Edition | Tables |
|---|---|
| WCAG | The WCAG success criteria of the audit's WCAG version: Level A and Level AA, and Level AAA when the audit is at Level AAA |
| Section 508 | The WCAG tables and the Revised Section 508 report: chapter 3, functional performance criteria (302.1 to 302.9); chapter 4, hardware; chapter 5, software (502 to 504); chapter 6, support documentation and services (602, 603) |
| EU | The WCAG tables and the EN 301 549 report: clause 4.2, functional performance statements; clauses 5, 6, 7, 8, 10, 11, 12 and 13. Clause 9 (Web) is the WCAG success criteria of Levels A and AA and points to the WCAG tables |
| International | The WCAG tables, the Revised Section 508 report and the EN 301 549 report |

The WCAG tables follow the audit's WCAG version in every edition; the Section 508 standards incorporate WCAG 2.0 Level AA, which is part of every later version. The EN 301 549 clauses follow V3.2.1, the version cited in the Official Journal. Each criterion has the one component `web` in OpenACR for the WCAG tables (Eqlio audits websites) and `none` in the other chapters, as in the OpenACR catalog.

## Drafting from an audit

A report can be drafted only from an audit against WCAG or EN 301 549 that is completed and locked, so its results no longer change. Audits under BITV 2.0 and against Türkiye's checklist list other items and are not offered. The draft takes the product's name (the project's name), the site's address as the description, today's date as the report date, the audit's institution as the company and its auditor as the person who prepared it. **No level is chosen and no remark is written.**

### Suggested levels

Each criterion shows the audit's result and the level it points to:

| Audit status ([Results by criterion](audits.md#results-by-criterion)) | Suggested level |
|---|---|
| Passed | Supports |
| Failed on fewer than half of the sample pages | Partially supports |
| Failed for the whole criterion, or on half of the sample pages or more | Does not support |
| Not applicable | Not applicable |
| Not evaluated | Not evaluated |

For an audit against EN 301 549, the clauses checked by hand there (5.2, 7.1.1 and so on) suggest a level for the same clause of the EN 301 549 report. Other criteria of the Section 508 and EN 301 549 chapters have no audit result and suggest nothing. The hardware chapters (Section 508 chapter 4, EN 301 549 clause 8) and the clauses on two-way voice communication (6) and relay and emergency services (13) are marked as usually left out for a website.

A person takes the suggestions with **Use the audit's suggestions**, which fills in only the criteria that have no level yet and leaves out the usually left-out chapters that nobody has touched, or chooses each level by hand. Nothing is stored until the report is saved. A remark is always written by a person.

### Chapters left out

A chapter of the Section 508 or EN 301 549 report that does not apply to the product can be left out as a whole, with a note. Its criteria then need no level; the report shows the chapter's heading with "This chapter does not apply to the product." and the note, and OpenACR marks it `disabled: true`. A WCAG table cannot be left out.

### Not complete

A criterion can be marked **not evaluated** in any table. While one is, the report says it is not complete: the HTML page, the PDF and the editable document start with "This report is not complete: N criteria were not evaluated.", the OpenACR file starts its `notes` with the same sentence, and the report list in the interface shows "Not complete". The report never calls itself complete.

### Before the files

The files are built, and the editable document and OpenACR file downloaded, only when these are there; until then the requests answer `409` with the code `incomplete`, the `missing` fields and the number of criteria still `undecided`:

| Field | What |
|---|---|
| `productName` | The product's name |
| `reportDate` | The report date |
| `vendorName` | The company; the title reads "[company] Accessibility Conformance Report" |
| `contactEmail` | An e-mail address to contact; OpenACR requires one |
| `evaluationMethods` | How the product was evaluated |
| `levels` | A level for every criterion of every chapter not left out |

## Files

| File | How it is made |
|---|---|
| HTML | Built by the worker like the [audit report](audits.md#audit-report): one self-contained page (no script, no external style sheet or image) with the title, edition, the notice when not complete, the product details, the basis (the audit's name, date, standard and number of sample pages), the applicable standards, the terms, one section per standard with a table per chapter, the legal disclaimer, and the company's responsibility. Everything entered is written as text, never as markup. Criterion titles without a translation are marked `lang="en"` |
| PDF | The same page printed to a tagged PDF |
| Editable document (`.docx`) | Written when downloaded: an Office Open XML document with the same content, the built-in heading and title styles, tables with a header row that repeats on every page and a caption, the document's language and title set, and English titles marked as English |
| OpenACR (`.yaml`) | Written when downloaded: `title`, `product`, `author` (the person who prepared it, or the company's contact), `vendor`, `report_date`, `last_modified_date`, `notes` (the notice when not complete, the basis and the notes), `evaluation_methods_used`, `legal_disclaimer` and `chapters` with each criterion's `num` and its component's `adherence` (`level`: `supports`, `partially-supports`, `does-not-support`, `not-applicable` or `not-evaluated`; `notes`: the remarks). Every text is a double-quoted YAML scalar, so nothing entered can change the file's structure. `catalog` is left out: the OpenACR catalogs are named after the template editions and fix a WCAG version, while an Eqlio report follows the audit's |

A report is written in English, Turkish or German, whatever the interface language; the WCAG criterion names, the chapter titles and the EN 301 549 clauses checked by hand in audits are translated, the other Section 508 and EN 301 549 titles stay in English. The tests build the report in all three languages and check the HTML page with axe-core (WCAG 2.0 to 2.2 A and AA rules and best practices: no violations) and at 320 CSS pixels, and the PDF against PDF/UA-1 with veraPDF. An empty remark is written as "No remarks", because the browser leaves an empty table cell out of the PDF's tags and the row would then have a column less. The files are named `eqlio-conformance-report-<host>-<audit date>-<language>` with `.html`, `.pdf`, `.docx` or `.yaml`, and are deleted with the report or the audit.

## API

| Method | Path | What it does |
|---|---|---|
| `GET` | `/api/projects/{id}/audits/{auditId}/conformance-reports` | The audit's reports, newest first: `edition`, `language`, `productName`, how many mandatory items are `missing`, how many criteria are `undecided` and `notEvaluated` |
| `POST` | `/api/projects/{id}/audits/{auditId}/conformance-reports` | Draft a report (`201`). Body: `{ "edition": "wcag" \| "section508" \| "eu" \| "international", "language": "en" \| "tr" \| "de" }` (`en` by default). `409` with the code `notCompleted` while the audit is not locked, `unsupportedStandard` for an audit under BITV 2.0 or the Turkish checklist. At most 20 per audit |
| `GET` | `/api/projects/{id}/audits/{auditId}/conformance-reports/{reportId}` | The report: its `content`, the audit's details and `summary`, the `chapters` with each criterion's audit status, note, `suggested` level, chosen `level` and `remarks`, the `missing` fields, `undecided` and `notEvaluated` |
| `PUT` | `/api/projects/{id}/audits/{auditId}/conformance-reports/{reportId}` | Replace the content. Body: `{ "content": { … } }` |
| `DELETE` | `/api/projects/{id}/audits/{auditId}/conformance-reports/{reportId}` | Remove the report with its files |
| `GET` | `/api/projects/{id}/audits/{auditId}/conformance-reports/{reportId}/openacr` | The OpenACR file (`application/yaml`); `409` `incomplete` while content is missing |
| `GET` | `/api/projects/{id}/audits/{auditId}/conformance-reports/{reportId}/document` | The editable document (`.docx`); `409` `incomplete` while content is missing |
| `POST` | `/api/projects/{id}/audits/{auditId}/reports` | With `{ "kind": "conformance", "conformanceReportId" }`, build the HTML and PDF (`202`) in the report's language |
| `GET` | `/api/projects/{id}/audits/{auditId}/reports?conformanceReportId=` | The report's HTML and PDF files |

The content's fields: `productName`, `productVersion`, `productDescription`, `reportDate`, `vendorName`, `contactName`, `contactEmail`, `contactPhone`, `contactUrl`, `authorName`, `authorCompany`, `authorEmail`, `notes`, `evaluationMethods`, `legalDisclaimer`, `chapters` (`[{ "chapter", "notApplicable", "notes" }]`, not for the WCAG tables) and `entries` (`[{ "chapter", "number", "level", "remarks" }]`, one per criterion of the report's chapters; `level` is `supports`, `partiallySupports`, `doesNotSupport`, `notApplicable`, `notEvaluated` or null). The contact address must start with `https://` or `http://`; e-mail addresses must be valid; short texts take up to 300 characters, longer ones up to 4000, remarks up to 2000. Chapter ids are OpenACR's: `success_criteria_level_a`, `success_criteria_level_aa`, `success_criteria_level_aaa`, `functional_performance_criteria`, `hardware`, `software`, `support_documentation_and_services` and the `en_301_549_…` chapters.

## Not done

- An AI draft of the remarks; every remark is written by a person.
- Components other than web (electronic documents, software, authoring tool) for one criterion.
- Translations of the Section 508 titles and of the EN 301 549 clauses that audits do not list.
