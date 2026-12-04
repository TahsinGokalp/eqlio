# Türkiye: Level A checklist and review report

Presidential Circular 2025/10 on the accessibility of websites and mobile applications (Official Gazette of 21 June 2025, issue 32933) asks public institutions, universities, municipalities and other bodies to bring their websites and mobile applications in line with the ministry's Level A checklist and WCAG 2.2. Under the ministry's directive on applying the circular, each institution forms a review commission, reviews its sites and applications in three stages and sends a review report.

An audit in Eqlio can follow that checklist instead of the WCAG criteria. The checklist, its questions and the review report are in Turkish only; the rest of the interface stays in the user's language.

The review is the institution's own. Eqlio does not issue or promise the ministry's accessibility logo, and nothing it shows or writes is a statement of conformance.

## Sources

| Document | Where | Version and date |
|---|---|---|
| Web Siteleri ve Mobil Uygulamaların Erişilebilirliği Kontrol Listesi – A Seviyesi | [aile.gov.tr/media/325317](https://www.aile.gov.tr/media/325317/kontrol_listesi_a_seviyesi_web_siteleri_ve_mobil_uygulamalar.pdf) | V2.2.30.01, Ankara 2026; PDF dated 3 June 2026 |
| Web Siteleri ve Mobil Uygulamaların Erişilebilirliği Genelgesi Uygulama Usul ve Esasları Hakkında Yönerge | [aile.tr/media/257570](https://www.aile.tr/media/257570/web_siteleri_ve_mobil_uygulamalarin_erisilebilirligi_genelgesi_uygulama_usul_ve_esaslari_hakkinda_yonerge.pdf) | as published by the ministry |
| Presidential Circular 2025/10 | [aile.tr/media/268283](https://www.aile.tr/media/268283/web_siteleri_ve_mobil_uygulamalarin_erisilebilirligi_genelgesinin_alternatif_metin_versiyonu.pdf) | Official Gazette 21 June 2025, 32933 |

All three were read on 4 December 2026. An earlier version of the checklist (November 2025) exists; only V2.2.30.01 is kept.

### Copyright

The checklist says its publishing rights belong to the ministry and that it may not be copied or sold, in whole or in part, for commercial purposes. Eqlio is AGPL-3.0, which allows commercial use, so the official text is not in the repository (decision 47). What is kept:

- the number of each question, its criterion, its kind and its branching, taken from the document and checked against it question by question;
- a short summary of each question in Eqlio's own Turkish words, not the official sentence.

The interface and the report link to the ministry's document for the official wording.

## The checklist as data

`src/Eqlio.Core/Audits/Turkey/tr-level-a-v2.2.30.01.json`, one file per version, built into `Eqlio.Core`:

| Field | Meaning |
|---|---|
| `version`, `title`, `publisher`, `sourceUrl`, `documentDate`, `accessedOn` | Where the list comes from |
| `criteria` | The list's 31 success criteria: their number (1 to 31), principle (1 to 4) and the WCAG 2.2 Level A criterion each stands for (1.1.1 to 4.1.2; the list has every Level A criterion of WCAG 2.2) |
| `questions` | 126 questions: `number`, `criterion`, `kind`, `summary`, and where the list says so, `branch` and `exception` |

Question kinds, as the list marks them:

| Kind | Mark | Yes means | No means |
|---|---|---|---|
| `required` | ★ | the condition is met | the condition is not met |
| `unwanted` | ★★ (questions 52, 81 and 106) | the situation occurs: not met | met |
| `precondition` | none | whether some content is there; it only decides which questions follow | |

`branch` is the list's instruction "if the answer is no (or yes), go to question N": `{ "on": "no", "to": 17 }`. A `to` one past the last question ends the list (question 123). `exception` marks the four questions where the list also skips when one of the exceptions it names applies (questions 73, 97, 101 and 121). In a summary, `{Yer}` stands for the platform: "Web sayfasında" or "Mobil uygulamada".

The list asks the same questions of websites and mobile applications. An audit chooses its platform (`web` or `mobile`), and the questions name it.

A new version of the list is added as a new file. An audit keeps the version it was started with (`checklistVersion`), so later versions do not change it.

## Answers and what they come to

Each question takes yes, no or not applicable, an explanation and evidence (addresses, element selectors, screen or file names, as text). The answer is stored as given; what it means follows from the question's kind.

1. Questions are read in order. An answer that matches a question's branch skips the questions up to the branch's target.
2. A precondition answered not applicable skips like its "no" branch. This is how an exception the list names is recorded: not applicable, with the exception as the reason.
3. Not applicable needs an explanation.
4. A skipped question is **not applicable (skipped)**. An answer given to it before is kept but not counted, and its own branch does not count; changing the earlier answer brings the question back with its answer.

| Answer | Required (★) | Unwanted (★★) | Precondition |
|---|---|---|---|
| Yes | met | not met | answered |
| No | not met | met | answered |
| Not applicable | not applicable | not applicable | not applicable |
| none | no answer yet | no answer yet | no answer yet |

A criterion of the list is **not met** if any of its questions is not met; otherwise **open** while a question still waits for an answer; otherwise **met** if a condition is met; otherwise **not applicable**.

Beside each criterion, the interface and the report show what the scan found for its WCAG criterion, from the same scan as the [audit checklist](audits.md#what-the-scan-found). It never changes an answer.

The audit is against WCAG 2.2 Level A, so its [WCAG checklist](audits.md#the-checklist), sample, screenshots and results by criterion stay available too.

## Commission and tests

From the directive:

- **Review commission**: at least three members, at least one from the unit responsible for the websites and mobile applications (article 13). Each member has a name, title, unit and whether they work in that unit. Fewer than three members, or none from that unit, is shown as a warning.
- **Three stages** (article 14): automated test, manual test, and test with users with disabilities. Each test has a date, who did it, the tools used and the result; a user test also has the participant's disability group and the assistive technology used.
- **Disability groups**: visual, hearing and physical are required; cognitive, autism spectrum, specific learning difficulty and colour blindness are recommended. A required group without a user test, and a stage without any test, are named in the interface and in the report.

Locking the audit locks its answers, commission and tests.

## Review report

The directive asks for the report "in the format of that year's monitoring plan". The ministry has not yet published the monitoring plan or the report format, so the layout is Eqlio's own, kept in one class (`TurkeyReviewReportHtml`) so it can be replaced in one place. The report says so: "Bakanlığın İzleme Planı'ndaki inceleme raporu biçimi henüz yayımlanmamıştır; bu düzen, biçim yayımlandığında güncellenecektir."

It is written in Turkish, as a self-contained HTML file and the same document printed to a tagged PDF, built by the worker like the [audit report](audits.md#audit-report) and checked against PDF/UA-1 and with axe-core in the tests. It has:

1. Institution and review: institution, website or mobile application, address, review name and date, who prepared it, status, whether it is locked, the checklist with its version and a link to the official text.
2. The review commission, with the warnings above.
3. Scope and sample: the sample pages.
4. The three stages with their tests, and what is missing.
5. A summary of the criteria by status and of the questions.
6. Each criterion with its status, the scan's finding and its questions: summary, kind, answer, result, explanation and evidence.
7. The conditions not met.
8. Method and limits.

It says it is the institution's own review, not the ministry's assessment, a result of a logo application or a statement of conformance, and carries no logo.

## API

| Method | Path | What it does |
|---|---|---|
| `POST` | `/api/projects/{id}/audits` | With `"standard": "turkeyLevelA"`, `"platform": "web"` or `"mobile"` and `"institution"`, starts an audit against the checklist; its WCAG version and level are 2.2 and A. The standard cannot change later |
| `GET` | `/api/projects/{id}/audits/{auditId}/review` | The checklist's criteria and questions with the answers and what they come to, the scan's findings, the commission, the tests, the sample pages and `checks` (`commissionWarnings`, `missingGroups`, `missingStages`). `404` for an audit against WCAG |
| `PUT` | `/api/projects/{id}/audits/{auditId}/review/questions/{number}` | Answer a question. Body: `{ "answer": "yes" \| "no" \| "notApplicable" \| null, "note", "evidence" }`; all empty removes the answer |
| `PUT` | `/api/projects/{id}/audits/{auditId}/review/commission` | Replace the commission. Body: `{ "members": [{ "name", "title", "unit", "webMobileUnit" }] }`, at most 20 |
| `POST` | `/api/projects/{id}/audits/{auditId}/review/tests` | Record a test (`201`). Body: `{ "stage": "automated" \| "manual" \| "user", "date", "performedBy", "disabilityGroup", "assistiveTechnology", "tools", "result" }`; a user test needs `disabilityGroup` (`visual`, `hearing`, `physical`, `cognitive`, `autism`, `specificLearning`, `colourBlindness`), other stages may not have one |
| `PUT`, `DELETE` | `/api/projects/{id}/audits/{auditId}/review/tests/{testId}` | Change or remove a test |
| `POST` | `/api/projects/{id}/audits/{auditId}/reports` | With `"kind": "review"`, queues the review report, always in Turkish; `400` for an audit against WCAG or another language |

Every change answers the whole review. A locked audit answers `409` with the code `locked`.
