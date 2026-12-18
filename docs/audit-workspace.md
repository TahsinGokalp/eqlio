# Audit workspace

The workspace is where an auditor works through an audit ([audits.md](audits.md)): criterion by criterion, page by page, following written test steps and recording what they find. It sits beside the checklist and uses the same results: a result set in the workspace is the checklist's result for that page or criterion, and the other way round.

Open an audit and choose **Open the workspace**. The workspace is offered for audits against WCAG, EN 301 549 and BITV 2.0; the Turkish checklist has its own review pages ([turkey-checklist.md](turkey-checklist.md)).

## Layout

| Part | What it holds |
|---|---|
| Left | The sample page being checked (or the whole criterion, all pages), who that page is given to, a filter (all criteria, those given to me, those without a result, failed ones) and the list of criteria with their result, the steps answered on the chosen page, their findings and who they are given to |
| Middle | The chosen criterion: its test steps, the result for the page (or the whole criterion), the second person's confirmation and the criterion's findings |
| Right | What the scan found for the criterion on that page, and the evidence of the criterion on that page |

On narrow screens the three parts are stacked in the same order. The chosen criterion and page are kept in the address (`?criterion=1.4.3&page=…`), so a link opens the same place.

## Test steps

Every WCAG success criterion at Level A and AA (WCAG 2.0, 2.1 and 2.2, 4.1.1 Parsing included) has two to five test steps. Each step says what to do, what must hold for it to pass, and what to do it with: looking at the page, the keyboard, a screen reader, the browser's developer tools, zoom, a contrast checker, a mouse or touch, a text spacing style, the media player or a mobile device. Level AAA criteria and the clauses of EN 301 549 and BITV 2.0 checked by hand have no steps; they are checked with the guide in the checklist. A test step under BITV 2.0 that is part of a WCAG criterion (9.1.1.1a) takes the steps of that criterion.

Each step takes a result (passed, failed, not applicable or not checked) and a note, on each sample page and for the whole criterion. A result is saved as soon as it is chosen, a note shortly after typing stops and when leaving the field. The steps add up to a suggestion for the page's result: a failed step suggests a failure; once every step has a result, a passed step suggests a pass and only not applicable steps suggest not applicable. The suggestion is never stored as the result; **Use the steps' result** fills it in, and a person saves it.

Evidence (a screenshot, an address or an element selector) can belong to a step, or to the result as before.

### Content as plain files

The steps are in `web/src/workspace/steps.json`: for each criterion, its steps' identifiers and tools. Their wording is in `web/src/locales/<language>/auditSteps.json`, in every interface language, keyed like `c1_4_3.ratio.do` and `c1_4_3.ratio.expect`. The server reads the same `steps.json` (embedded in `Eqlio.Core`) to check step identifiers. Tests check that every A and AA criterion has steps, that the tools are known and that every language words every step.

## Two people at once

Every step result, criterion result and finding carries a version that rises with each change. A change is sent with the version it was made from. When someone else saved in between, nothing is overwritten: the answer is `409` with the code `conflict` and the stored value, and the workspace shows both versions with who saved the other one. **Save my version** puts this person's version over it, now that they have seen it; **Use the saved version** drops theirs. Two saves at the same moment from the same version end the same way: one is saved, the other is told. A request without a version (an API client that does not send one) is saved as before.

## Findings

A finding records a problem of a criterion: a description, a severity (critical, serious, moderate or minor), the people it affects (blind people, people with low vision, with colour vision deficiency, deaf and hard of hearing people, people with motor, cognitive or learning, or speech disabilities, people with photosensitive seizure disorders), steps to reproduce, a recommendation, and the sample pages it is on (none for the whole site). One finding can be on several pages. Findings are listed in the results table's JSON, in the audit report and in the retest round. They are separate from the project's issues; a failed criterion can still be recorded as an issue from the checklist ([audits.md](audits.md#issues-from-failed-criteria)).

## Several auditors

- **Who checks what.** A criterion and a sample page can each be given to one person who can work on the project (in a team's project, the team's members and managers). The workspace's filter shows what is given to the signed-in person.
- **Who checked what.** Every step result and result keeps who set it. The workspace, the results table and the audit report name everyone who recorded a result or step of each criterion.
- **Second person.** An audit can ask for a second person's confirmation (**A second person confirms the results**, when starting it or on the audit). A criterion with a result can then be confirmed by someone who recorded none of its results or steps, and the audit can only be locked once every criterion with a result is confirmed (otherwise `409` with the code `reviewPending`). A change of a criterion's results removes its confirmation. Confirmations are named in the results table and the report.

## Retest rounds

A locked audit can be checked again in a retest round: **Start a retest round** on the audit. The new audit takes the standard, its version and level, the auditor, the platform, the sample's pages and the second-person setting. Criteria that passed or were not applicable keep their results (with who set them and when); failed criteria start again without a result. The previous round's findings that were not fixed are carried over, each marked **not checked again yet**, to be marked **fixed** or **still there**. The new round's automated results come from the project's latest scan.

The results table, its JSON download and the audit report of a retest round compare it with the round before: the criteria by status in both rounds, how many failed criteria are fixed, still failing or newly failing, how the carried-over findings stand, and every criterion whose status changed. A round can be checked again in turn; each audit links to the round before and after it.

## Templates

A template keeps a standard with its version and level, the platform, the number of random sample pages and the second-person setting, for the whole installation. Save the settings of the form as a template on the project's audits page, and choose one when starting an audit; the form's fields can still be changed. An audit started from a template keeps its settings when the template is removed.

## Keyboard

Everything in the workspace is reached with the keyboard in reading order. Single-key shortcuts are off until **Use single-key shortcuts** is turned on (kept in the browser), work only outside text fields and lists, and can be turned off again (WCAG 2.1.4):

| Key | Does |
|---|---|
| `j`, `k` | Next or previous criterion in the list; focus moves to its heading |
| `n`, `p` | Next or previous sample page |

Saves, conflicts and changes are announced in a status message.

## API

| Method | Path | What it does |
|---|---|---|
| `GET` | `/api/projects/{id}/audits/{auditId}/workspace` | The pages with who checks them, and every criterion with its result, number of steps, steps answered by page, findings, who checks it and who confirmed it; `?lang=` names the criteria |
| `GET` | `/api/projects/{id}/audits/{auditId}/workspace/criteria/{criterion}` | One criterion on a page (`?page=`, empty for the whole criterion): its steps with their results, the suggestion, the result, what the scan found there, evidence, findings, the confirmation and who checked it |
| `PUT` | `/api/projects/{id}/audits/{auditId}/criteria/{criterion}/steps/{step}` | Set a step's result. Body: `{ "pageUrl", "outcome", "note", "version" }`; see [Two people at once](#two-people-at-once) |
| `PUT` | `/api/projects/{id}/audits/{auditId}/criteria/{criterion}/result` | The checklist's result, which also takes `version` |
| `GET` | `/api/projects/{id}/audits/{auditId}/findings` | The audit's findings |
| `POST` | `/api/projects/{id}/audits/{auditId}/criteria/{criterion}/findings` | Record a finding (`201`). Body: `{ "title", "severity", "affectedUsers", "stepsToReproduce", "recommendation", "pages" }` |
| `PUT` | `/api/projects/{id}/audits/{auditId}/findings/{findingId}` | Replace a finding; the body as above, with `version` |
| `PUT` | `/api/projects/{id}/audits/{auditId}/findings/{findingId}/retest` | Mark a carried-over finding. Body: `{ "retest": "pending" \| "fixed" \| "persists", "version" }` |
| `DELETE` | `/api/projects/{id}/audits/{auditId}/findings/{findingId}` | Remove a finding |
| `PUT` | `/api/projects/{id}/audits/{auditId}/assignments` | Give a criterion or a page to someone. Body: `{ "criterion" }` or `{ "pageUrl" }`, with `userId`; without `userId` the assignment is removed |
| `POST`, `DELETE` | `/api/projects/{id}/audits/{auditId}/criteria/{criterion}/review` | Confirm a criterion's results as the second person, or withdraw the confirmation |
| `POST` | `/api/projects/{id}/audits/{auditId}/retest` | Start a retest round of a locked audit (`201`). Body: `{ "name", "date" }`, both optional |
| `GET`, `POST` | `/api/audit-templates` | The templates, or save one. Body: `{ "name", "standard", "wcagVersion", "wcagLevel", "checklistVersion", "platform", "randomCount", "requireSecondReview" }` |
| `DELETE` | `/api/audit-templates/{templateId}` | Remove a template |

`POST /api/projects/{id}/audits` also takes `templateId` and `requireSecondReview`; `PUT` takes `requireSecondReview`. An audit carries `requireSecondReview`, `round`, `previousAuditId` and `nextAuditId`. Evidence takes a `step` form field. Changes to a locked audit answer `409` with the code `locked`.
