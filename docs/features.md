# Eqlio feature catalogue

Status: **draft**. Phases reflect the decisions taken so far and may still change.

Eqlio is a self-hosted, open-source platform for testing, fixing and monitoring digital accessibility. This document lists every feature under consideration and the release it is proposed for.

## Phases

| Phase | Meaning |
|---|---|
| **MVP** | First usable release: scan a website, understand the issues, get fix suggestions, export a report. |
| **Next** | Releases that follow the MVP and turn it into a team tool. |
| **Later** | Larger modules that depend on the core being stable. |
| **Open** | Needs a decision before it gets a phase. |

Within **Later**, mobile app features come last.
| **No** | Not planned. |

## Principles

1. **Deterministic first, AI second.** Issues are detected by rule engines and Eqlio's own checks. AI explains, prioritises and proposes fixes; it never decides on its own that something passes or fails.
2. **No compliance promises.** Automated testing covers only part of WCAG. A score is not a statement of conformance, and the interface says so wherever a score is shown.
3. **Every criterion has a status.** Each success criterion is tracked as automated, partly automated or manual, so the untested part stays visible.
4. **Fix at the source.** Suggestions target the code or content. A person reviews them before anything is applied.
5. **Self-hosted and private.** One installation serves one organisation. One `docker compose up`, no telemetry by default, and AI works with a provider the operator chooses, including a local model.
6. **The product is accessible itself.** The interface and every report meet the standard the product tests for.

## Standards and regulations

| Standard | Use in Eqlio | Phase |
|---|---|---|
| WCAG 2.2, levels A and AA | Primary rule mapping | MVP |
| WCAG 2.1 | Selectable for rules that still reference it | MVP |
| EN 301 549 (V3.2.1 and V4.1.1) | Clause mapping for web content, clause filter for issues, audits and audit reports in clause order ([en-301-549.md](en-301-549.md)) | Next |
| Turkey: Presidential Circular 2025/10, Level A checklist | Checklist workflow and review report ([turkey-checklist.md](turkey-checklist.md)) | Next |
| EU Web Accessibility Directive | Accessibility statement in the EU model format ([statements.md](statements.md)) | Next |
| Germany: BITV 2.0 and BFSG | Statement template ([statements.md](statements.md#germany)), audits in test steps after EN 301 549 with the checks of BITV 2.0 ([bitv.md](bitv.md)) | Next |
| Section 508 and VPAT 2.5 | Accessibility Conformance Report export | Later |
| PDF/UA | Document validation | Later |
| France: RGAA | Criterion mapping and statement | Later |
| WCAG level AAA | Optional rule set | Later |

## 1. Scanning and crawling

| ID | Feature | Phase |
|---|---|---|
| SC-01 | Scan a single URL in a real browser with JavaScript rendered | MVP |
| SC-02 | Crawl a whole site from a sitemap or by following links, with page limits and include/exclude patterns | MVP |
| SC-03 | Respect `robots.txt`, rate limits and a configurable concurrency | MVP |
| SC-04 | Rule engine results mapped to WCAG success criteria, with severity (critical, serious, moderate, minor) | MVP |
| SC-05 | Per-issue evidence: element selector, HTML snippet and a highlighted screenshot | MVP |
| SC-06 | Group the same issue across pages (shared header, footer, component) into one entry | MVP |
| SC-07 | Desktop and mobile viewport scans | MVP |
| SC-08 | Keyboard checks: the scanner presses Tab through each page and checks tab order, visible focus, keyboard traps, skip links, focus hidden under fixed content and clickable elements out of keyboard reach; reliable findings are failures, the rest left for review; the tab order shown numbered on the page screenshot and as a list ([keyboard-checks.md](keyboard-checks.md)) | Next |
| SC-09 | Scans behind a login: basic auth, headers, cookies, sent only to the project's site, with the scan stopping and saying why when the session ends ([site-authentication.md](site-authentication.md)) | Next |
| SC-10 | Scripted user journeys (log in, fill a form, open a dialog, then scan each step): declarative steps found by role, label or CSS selector, a sign-in flow run before each scan, journeys whose scan steps are page states of their own, encrypted secrets masked in screenshots ([user-flows.md](user-flows.md)) | Next |
| SC-11 | Extra checks beyond the main engine: reflow at 320 px (data tables, code, maps and other two-dimensional content excepted), text spacing, zoom to 200 % and target size for the controls the engine does not judge; text the change cut off or overlapped, compared with the page as it loaded, each finding with a screenshot before and after ([layout-checks.md](layout-checks.md)) | Next |
| SC-12 | Dark mode, reduced motion and forced-colours scans | Later |
| SC-13 | Results from a second rule engine merged with the first, duplicates removed | Later |
| SC-14 | Scan local HTML files or a build directory without a public URL: the command-line tool serves it on the loopback interface, with a fallback for single-page apps and a base path; not on a server ([cli.md](cli.md#a-build-directory)) | Next |
| SC-15 | Broken-link check during the crawl | Later |

## 2. Issue management

| ID | Feature | Phase |
|---|---|---|
| IS-01 | Issue list with filters by severity, criterion, page and component (issues of shared elements found on several pages, or an element's selector or HTML) | MVP |
| IS-02 | Issue status: open, fixed, ignored, false positive, with a note | MVP |
| IS-03 | Automatic comparison between scans: new, fixed, recurring and reopened issues, on the pages both scans checked; on the scan page, in a scan's issue list and in reports ([scan-comparison.md](scan-comparison.md)) | Next |
| IS-04 | Assign issues to a person, add comments | Next |
| IS-05 | "Needs a human" list for results a tool cannot decide | MVP |
| IS-06 | Send issues to GitHub, GitLab, Jira or Azure DevOps and close them when fixed | Later |
| IS-07 | Priority by estimated user impact and number of pages affected: a versioned formula without AI or visitor data, the default order of issue lists, the five fixes that help most on the project page, and important pages that raise it ([issue-priority.md](issue-priority.md)) | Next |

## 3. AI assistance

| ID | Feature | Phase |
|---|---|---|
| AI-01 | Explain an issue in plain language, in the interface language, with who is affected and why | MVP |
| AI-02 | Suggest a code fix for the element, shown as a before/after diff | MVP |
| AI-03 | Re-check a suggested fix against the rules before showing it | MVP |
| AI-04 | Several AI providers and models configured side by side, including a local model, with a model chosen per task; the platform works with AI switched off | MVP |
| AI-05 | Alternative-text suggestions for images, using the image and its page context, with the image's role, in the page's language, as drafts a person approves, changes or rejects ([development.md](development.md#alternative-text-suggestions)) | Next |
| AI-06 | Summary of a scan and of what changed since the last one, for managers, from counts only, with every number checked before it is shown, optionally at the start of a report ([development.md](development.md#scan-summaries)) | Next |
| AI-07 | Assistant chat about a project's results ("why does 1.4.3 fail on this page?") | Later |
| AI-08 | Review of things rules cannot judge: alt text quality, link text, heading wording, plain language | Later |
| AI-09 | Open a pull request with the fix against a connected repository | Later |
| AI-10 | Server for coding agents (MCP) that exposes issues and fixes | Later |

## 4. Manual and guided testing

| ID | Feature | Phase |
|---|---|---|
| MT-01 | Checklist of every criterion of an audit's standard, per criterion and sample page, with pass / fail / not applicable, notes, evidence and the scan's findings beside it; issues recorded from failures; locked once completed ([audits.md](audits.md#the-checklist)) | Next |
| MT-02 | Guided tests with step-by-step instructions (keyboard, forms, images, headings, media): what to do, what to expect and a yes / no / not applicable answer per step, the scanned page's images, headings, fields and media listed to judge one by one, resumable, with results recorded in the checklist; content in plain files in three languages ([guided-tests.md](guided-tests.md)) | Next |
| MT-03 | Page sample for an audit: key page types, a page of each section and random pages from the latest scan, with a stored seed, frozen once the audit starts ([audits.md](audits.md)) | Next |
| MT-04 | Full audit workspace: test steps per criterion, screenshots, tester notes, retest | Later |
| MT-05 | Record of testing with assistive technology and with disabled users (who, with what, when, result) | Later |
| MT-06 | Turkey's Level A checklist (V2.2.30.01): every question answered yes, no or not applicable with explanation and evidence, the list's branching, the scan's findings per criterion, the review commission and the three test stages, and a review report in Turkish as HTML and tagged PDF. The report layout is Eqlio's own until the ministry publishes its format ([turkey-checklist.md](turkey-checklist.md)) | Next |

## 5. Reports and compliance documents

| ID | Feature | Phase |
|---|---|---|
| RP-01 | Scan report as accessible HTML and PDF | MVP |
| RP-02 | CSV and JSON export | MVP |
| RP-03 | Score with a visible note on what it does and does not mean | MVP |
| RP-04 | Results of an audit by criterion: automated result, manual result, status and evidence, with a summary, CSV and JSON download and an HTML and PDF audit report in three languages ([audits.md](audits.md#results-by-criterion)) | Next |
| RP-05 | Accessibility statement generator: EU model (English, Turkish, German), German "Erklärung zur Barrierefreiheit" or BFSG information, UK model; drafted from a completed audit, edited, and built as accessible HTML and PDF ([statements.md](statements.md)) | Next |
| RP-06 | Reports in a language other than the interface language | MVP |
| RP-07 | Accessibility Conformance Report (VPAT 2.5 editions) and machine-readable OpenACR export | Later |
| RP-08 | Report branding: logo, organisation name, colours | Next |
| RP-09 | Read-only share link for a report: expiry, optional password, revocation, the project's list of links ([reports.md](reports.md#sharing-by-link)) | Next |

## 6. Monitoring and alerts

| ID | Feature | Phase |
|---|---|---|
| MO-01 | Scheduled scans (daily, weekly on chosen days, monthly), at a time in a time zone; a run is skipped while a scan of the project is still running ([scheduled-scans.md](scheduled-scans.md)) | Next |
| MO-02 | Score and issue trend charts: score, counted issues by severity, and new and fixed issues per scan over a chosen period, each with a data table ([trends.md](trends.md)) | Next |
| MO-03 | Alerts by email on new critical or serious issues, failed scans and a score drop, in the project's language ([alerts.md](alerts.md)) | Next |
| MO-04 | Slack, Microsoft Teams and Discord notifications | Later |
| MO-05 | Weekly digest email | Later |

## 7. Developer tools

| ID | Feature | Phase |
|---|---|---|
| DV-01 | REST API with tokens and an OpenAPI description | MVP |
| DV-02 | Command-line tool: `eqlio scan <url>` with exit codes for CI, on its own or starting a scan on a server, as a .NET tool and a container image ([cli.md](cli.md)) | Next |
| DV-03 | GitHub Action and GitLab CI template with a baseline, failing only on new issues; a build directory, a site the job starts or a preview address; job summary and report artifacts ([ci.md](ci.md)) | Next |
| DV-04 | Comment on the pull request with new and fixed issues | Later |
| DV-05 | Static source-code scan for web frameworks (JSX, Vue, Angular, Svelte templates) | Later |
| DV-06 | Browser extension that sends the current page, including logged-in pages, to Eqlio | Later |
| DV-07 | Outgoing webhooks for scan and issue events: signed, retried, recorded, and refused for internal addresses unless allowed ([webhooks.md](webhooks.md)) | Next |
| DV-08 | Component-library scan (Storybook) | Later |

## 8. Documents

| ID | Feature | Phase |
|---|---|---|
| DC-01 | Find PDF, Word, Excel and PowerPoint files linked from a site scan's pages and list them with their pages, link texts and sizes, without downloading them; a first look at each PDF from its first bytes (tagged, title, language); not scored ([documents.md](documents.md)) | Next |
| DC-02 | PDF check: tagged or not, title, language, reading order, alt text, headings, tables, PDF/UA validation | Later |
| DC-03 | AI-assisted PDF tagging with human review | Later |
| DC-04 | Word, PowerPoint and Excel checks: headings, alt text, tables, reading order | Later |
| DC-05 | Read-aloud version of a document with section navigation | Later |
| DC-06 | QR code that links printed material to an audio, sign-language or easy-read version | Later |

## 9. Media

| ID | Feature | Phase |
|---|---|---|
| MD-01 | List the video, audio and embedded players on a scan's pages from the page alone, with their caption and description tracks, autoplay, controls and a possible transcript nearby; a shown video without a caption track and sound that cannot be stopped are failures, embedded players are for review; no request to players or their services ([media.md](media.md)) | Next |
| MD-02 | Generate captions from speech, with an editor, exported as WebVTT and SRT | Later |
| MD-03 | Generate a transcript | Later |
| MD-04 | Draft audio description from the video image, with human review | Later |
| MD-05 | Live captions for meetings | Later |

## 10. Mobile apps

| ID | Feature | Phase |
|---|---|---|
| MB-01 | Android app scan from an APK: labels, contrast, touch-target size, focus order, with screenshots | Later |
| MB-02 | iOS app scan | Later |
| MB-03 | Static source scan for mobile code (Jetpack Compose, SwiftUI, Flutter, React Native) | Later |
| MB-04 | Manual checklist for screen-reader testing on a device | Later |

## 11. Visitor toolbar

A toolbar that lets a visitor adjust how a site is shown. It is a comfort feature and does not make a site conformant. See [toolbar.md](toolbar.md).

| ID | Feature | Phase |
|---|---|---|
| WG-01 | Text size, spacing, line height, readable font, contrast and colour modes, link highlight, stop animations, reading guide | MVP |
| WG-02 | Read aloud | MVP |
| WG-03 | Preferences stored only in the visitor's browser; no tracking and no detection of assistive technology | MVP |
| WG-05 | Delivery from an Eqlio installation (versioned, cacheable, with an integrity value) or as a file the site hosts itself; per-project position, colour, language and offered settings, with embed code on the project page | MVP |
| WG-04 | Runtime patches for simple issues (labels, alt text, language attribute) applied by script | No |

## 12. Sign language

| ID | Feature | Phase |
|---|---|---|
| SL-01 | Attach recorded sign-language videos to pages, documents and videos | Later |
| SL-02 | Automatic sign-language avatar from text | Later |

## 13. Design tools

| ID | Feature | Phase |
|---|---|---|
| DS-01 | Contrast checker and colour-blindness simulation for a palette | Later |
| DS-02 | Design-file plugin (contrast, focus order, annotations) | Open |

## 14. Knowledge base

| ID | Feature | Phase |
|---|---|---|
| KB-01 | A help page for every rule: what it means, who it affects, how to fix it, code examples | MVP |
| KB-02 | Help pages translated into every interface language | MVP |
| KB-03 | Short guides by role: developer, designer, content editor | Later |

## 15. Administration

| ID | Feature | Phase |
|---|---|---|
| AD-01 | Projects (one per site), each with its own settings | MVP |
| AD-02 | Local user accounts with a first-run setup | MVP |
| AD-03 | Roles: owner, admin, member and viewer, checked by the server on every request; invitations by e-mail or one-time link, disabling users, the last owner kept, a security log of role and secret changes ([roles.md](roles.md)) | Next |
| AD-04 | Single sign-on with OpenID Connect (authorization code flow with PKCE): accounts linked only by a verified e-mail address, created at the first sign-in when allowed (all or listed domains), roles mapped from a group or role claim, password sign-in that can be turned off with a command-line way back in for owners, set-up examples for Keycloak, Microsoft Entra ID and Google ([single-sign-on.md](single-sign-on.md)); SAML and LDAP | Next (OIDC), Later (SAML, LDAP) |
| AD-05 | Teams inside the organisation, for many sites and departments | Later |
| AD-12 | Several organisations in one installation (multi-tenancy) | No |
| AD-06 | Audit log of who changed what | Later |
| AD-07 | Docker Compose install, backups, upgrade path, health endpoint | MVP |
| AD-08 | Works offline and behind a proxy; no outbound calls unless configured | MVP |
| AD-09 | Kubernetes Helm chart | Later |
| AD-10 | CMS plugins (WordPress, Drupal) that show issues next to the content | Later |
| AD-11 | Data retention: keep the latest scans or the scans of the last days, for the installation or per project, applied every night; scan lists, scores, trends and issues kept; scans of an audit's sample left alone; storage use per project; deleting a scan or all scan data of a project ([retention.md](retention.md)) | Next |
| AD-13 | Panel theme colour for the installation: ready palettes checked for contrast in both themes, or the organisation's own colour if it has enough contrast; light or dark chosen per browser | MVP |

## 16. Languages

Interface, rule help and reports are all translated; a language counts as supported only when all three are.

| Language | Reason | Phase |
|---|---|---|
| English | Default | MVP |
| Turkish | Level A checklist and public-sector deadlines; rule help has to be written from scratch | MVP |
| German | BITV 2.0, BFSG; also Austria and Switzerland | MVP |
| French | RGAA has its own method and statement; also Belgium, Switzerland, Canada | Next |
| Spanish | Public-sector reporting in Spain; Latin America | Next |
| Italian | Yearly statement duty for public bodies | Later |
| Dutch | Mandatory statement register | Later |
| Portuguese | Portugal and Brazil | Later |
| Polish | Largest central-European market under the EU act | Later |
| Arabic | Right-to-left support; rule help has to be written from scratch | Later |

Translations live in plain files so the community can add a language without touching code.
