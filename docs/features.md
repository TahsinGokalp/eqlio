# Eqlio feature catalogue

Status: **draft**. Phases reflect the decisions taken so far; planned versions may still change.

Eqlio is a self-hosted, open-source platform for testing, fixing and monitoring digital accessibility. This document lists every feature under consideration, the release it arrived in or the release it is planned for.

## Phases

| Phase | Meaning |
|---|---|
| **Done** | Built, with the version it arrived in (for example **Done 0.3**). Version 0.1 is the first usable release: scan a website, understand the issues, get fix suggestions, export a report. Versions 0.2 to 0.5 turn it into a team tool. No version has been tagged yet; see the [changelog](../CHANGELOG.md). |
| **Partly** | Part of the feature is built; the cell names the part that is done and the part that is left. |
| **Later** | Planned, with the version it is planned for (0.6 to 0.9). The [roadmap](#roadmap) lists them in the order they are planned. Mobile app features come last. |
| **Open** | Needs a decision before it gets a phase. |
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
| WCAG 2.2, levels A and AA | Primary rule mapping | Done 0.1 |
| WCAG 2.1 | Selectable for rules that still reference it | Done 0.1 |
| EN 301 549 (V3.2.1 and V4.1.1) | Clause mapping for web content, clause filter for issues, audits and audit reports in clause order ([en-301-549.md](en-301-549.md)) | Done 0.5 |
| Turkey: Presidential Circular 2025/10, Level A checklist | Checklist workflow and review report ([turkey-checklist.md](turkey-checklist.md)) | Done 0.2 |
| EU Web Accessibility Directive | Accessibility statement in the EU model format ([statements.md](statements.md)) | Done 0.2 |
| Germany: BITV 2.0 and BFSG | Statement template ([statements.md](statements.md#germany)), audits in test steps after EN 301 549 with the checks of BITV 2.0 ([bitv.md](bitv.md)) | Done 0.2 (statement), Done 0.5 (test steps) |
| Section 508 and conformance reports | Accessibility Conformance Report in WCAG, Section 508, EU and international editions, with OpenACR export ([conformance-reports.md](conformance-reports.md)) | Done 0.7 |
| PDF/UA | Document validation | Later 0.8 |
| France: RGAA | RGAA 4.1.2 as data with its WCAG mapping, audits by its criteria with its conformance rates, a French audit report, RGAA criteria on issues and as a filter, and the French statement ([rgaa.md](rgaa.md), [statements.md](statements.md#france)) | Done 0.7 |
| WCAG level AAA | Optional rule set: AAA rules run only at level AAA, with Eqlio's own 2.5.5 check; AAA failures are counted apart from the score ([score.md](score.md)) | Done 0.6 |

## 1. Scanning and crawling

| ID | Feature | Phase |
|---|---|---|
| SC-01 | Scan a single URL in a real browser with JavaScript rendered | Done 0.1 |
| SC-02 | Crawl a whole site from a sitemap or by following links, with page limits and include/exclude patterns | Done 0.1 |
| SC-03 | Respect `robots.txt`, rate limits and a configurable concurrency | Done 0.1 |
| SC-04 | Rule engine results mapped to WCAG success criteria, with severity (critical, serious, moderate, minor) | Done 0.1 |
| SC-05 | Per-issue evidence: element selector, HTML snippet and a highlighted screenshot | Done 0.1 |
| SC-06 | Group the same issue across pages (shared header, footer, component) into one entry | Done 0.1 |
| SC-07 | Desktop and mobile viewport scans | Done 0.1 |
| SC-08 | Keyboard checks: the scanner presses Tab through each page and checks tab order, visible focus, keyboard traps, skip links, focus hidden under fixed content and clickable elements out of keyboard reach; reliable findings are failures, the rest left for review; the tab order shown numbered on the page screenshot and as a list ([keyboard-checks.md](keyboard-checks.md)) | Done 0.3 |
| SC-09 | Scans behind a login: basic auth, headers, cookies, sent only to the project's site, with the scan stopping and saying why when the session ends ([site-authentication.md](site-authentication.md)) | Done 0.2 |
| SC-10 | Scripted user journeys (log in, fill a form, open a dialog, then scan each step): declarative steps found by role, label or CSS selector, a sign-in flow run before each scan, journeys whose scan steps are page states of their own, encrypted secrets masked in screenshots ([user-flows.md](user-flows.md)) | Done 0.3 |
| SC-11 | Extra checks beyond the main engine: reflow at 320 px (data tables, code, maps and other two-dimensional content excepted), text spacing, zoom to 200 % and target size for the controls the engine does not judge; text the change cut off or overlapped, compared with the page as it loaded, each finding with a screenshot before and after ([layout-checks.md](layout-checks.md)) | Done 0.3 |
| SC-12 | Dark mode, reduced motion and forced-colours scans: each chosen mode emulated on every page at the first screen size; contrast checked again in the dark scheme (skipped, at almost no cost, on a page without one), animations and moving content that ignore reduced motion, and control edges, icons and focus that forced colours take away left for review with a screenshot; one finding per element with the modes it was found in, filtered by mode ([display-modes.md](display-modes.md)) | Done 0.6 |
| SC-13 | Results from a second rule engine merged with the first, duplicates removed | Later 0.8 |
| SC-14 | Scan local HTML files or a build directory without a public URL: the command-line tool serves it on the loopback interface, with a fallback for single-page apps and a base path; not on a server ([cli.md](cli.md#a-build-directory)) | Done 0.4 |
| SC-15 | Broken-link check during a site scan: every link on the checked pages, each address once (`HEAD`, then `GET`), for error statuses, timeouts, unknown hosts, missing places on a page and redirect chains; links to other sites asked politely per host, kept for an hour and switched off per project; rate limits and bot blocks not verified rather than broken; listed with pages and link texts and as CSV, not scored, a broken skip link tied to 2.4.1 ([broken-links.md](broken-links.md)) | Done 0.6 |

## 2. Issue management

| ID | Feature | Phase |
|---|---|---|
| IS-01 | Issue list with filters by severity, criterion, page and component (issues of shared elements found on several pages, or an element's selector or HTML) | Done 0.1 |
| IS-02 | Issue status: open, fixed, ignored, false positive, with a note | Done 0.1 |
| IS-03 | Automatic comparison between scans: new, fixed, recurring and reopened issues, on the pages both scans checked; on the scan page, in a scan's issue list and in reports ([scan-comparison.md](scan-comparison.md)) | Done 0.2 |
| IS-04 | Assign issues to a person, add comments | Done 0.3 |
| IS-05 | "Needs a human" list for results a tool cannot decide | Done 0.1 |
| IS-06 | Send issues to GitHub, GitLab, Jira or Azure DevOps, by hand, in bulk or on their own for new critical issues, once per issue; comment on or close them when fixed ([issue-trackers.md](issue-trackers.md)) | Done 0.7 |
| IS-07 | Priority by estimated user impact and number of pages affected: a versioned formula without AI or visitor data, the default order of issue lists, the five fixes that help most on the project page, and important pages that raise it ([issue-priority.md](issue-priority.md)) | Done 0.3 |

## 3. AI assistance

| ID | Feature | Phase |
|---|---|---|
| AI-01 | Explain an issue in plain language, in the interface language, with who is affected and why | Done 0.1 |
| AI-02 | Suggest a code fix for the element, shown as a before/after diff | Done 0.1 |
| AI-03 | Re-check a suggested fix against the rules before showing it | Done 0.1 |
| AI-04 | Several AI providers and models configured side by side, including a local model, with a model chosen per task; the platform works with AI switched off | Done 0.1 |
| AI-05 | Alternative-text suggestions for images, using the image and its page context, with the image's role, in the page's language, as drafts a person approves, changes or rejects ([development.md](development.md#alternative-text-suggestions)) | Done 0.4 |
| AI-06 | Summary of a scan and of what changed since the last one, for managers, from counts only, with every number checked before it is shown, optionally at the start of a report ([development.md](development.md#scan-summaries)) | Done 0.4 |
| AI-07 | Assistant chat about a project's results ("why does 1.4.3 fail on this page?"), with read-only tools bound to the project, links to every issue, page and criterion it mentions, numbers checked against the data, and private conversations ([assistant.md](assistant.md)) | Done 0.7 |
| AI-08 | Review of things rules cannot judge: whether text alternatives fit their images, link and button texts make sense on their own, headings and labels describe their content, and the text is plain; started by a person who sees the number of requests first, with findings as suggestions apart from issues and the score until a person records one as an issue, and a hand-labelled evaluation set ([ai-review.md](ai-review.md)) | Done 0.7 |
| AI-09 | Open a pull request with the fix against a connected repository | Later 0.9 |
| AI-10 | Server for code agents (MCP) over Streamable HTTP with API tokens: list projects, search and read issues with their elements and rule help, get a fix suggestion, start a scan and follow it (a token that may write); team and role limits as in the interface, site data marked as untrusted, off by default ([mcp.md](mcp.md)) | Done 0.7 |

## 4. Manual and guided testing

| ID | Feature | Phase |
|---|---|---|
| MT-01 | Checklist of every criterion of an audit's standard, per criterion and sample page, with pass / fail / not applicable, notes, evidence and the scan's findings beside it; issues recorded from failures; locked once completed ([audits.md](audits.md#the-checklist)) | Done 0.2 |
| MT-02 | Guided tests with step-by-step instructions (keyboard, forms, images, headings, media): what to do, what to expect and a yes / no / not applicable answer per step, the scanned page's images, headings, fields and media listed to judge one by one, resumable, with results recorded in the checklist; content in plain files in three languages ([guided-tests.md](guided-tests.md)) | Done 0.2 |
| MT-03 | Page sample for an audit: key page types, a page of each section and random pages from the latest scan, with a stored seed, frozen once the audit starts ([audits.md](audits.md)) | Done 0.2 |
| MT-04 | Audit workspace: pages and criteria, test steps for every A and AA criterion in every interface language with a result, note and evidence each, what the scan found beside them; findings with severity, affected users, steps to reproduce and a recommendation on several pages; criteria and pages given to people, who checked what, an optional second person's confirmation; saved as you go, with a warning instead of overwriting when two people change the same thing; retest rounds that carry failed findings over and are compared in the report; templates; single-key shortcuts that can be turned off ([audit-workspace.md](audit-workspace.md)) | Done 0.7 |
| MT-05 | Record of testing with assistive technology and with disabled users for every standard: sessions with a pseudonymous tester, assistive technology, browser, system and device, tasks with their results and observations, evidence images, issues from observations against a criterion, a disability category only with consent, ready-made tasks and common combinations, and a coverage table in the audit report with testers numbered by default ([user-tests.md](user-tests.md)) | Done 0.7 |
| MT-06 | Turkey's Level A checklist (V2.2.30.01): every question answered yes, no or not applicable with explanation and evidence, the list's branching, the scan's findings per criterion, the review commission and the three test stages, and a review report in Turkish as HTML and tagged PDF. The report layout is Eqlio's own until the ministry publishes its format ([turkey-checklist.md](turkey-checklist.md)) | Done 0.2 |

## 5. Reports and compliance documents

| ID | Feature | Phase |
|---|---|---|
| RP-01 | Scan report as accessible HTML and PDF | Done 0.1 |
| RP-02 | CSV and JSON export | Done 0.1 |
| RP-03 | Score with a visible note on what it does and does not mean | Done 0.1 |
| RP-04 | Results of an audit by criterion: automated result, manual result, status and evidence, with a summary, CSV and JSON download and an HTML and PDF audit report in three languages ([audits.md](audits.md#results-by-criterion)) | Done 0.2 |
| RP-05 | Accessibility statement generator: EU model (English, Turkish, German, Spanish), German "Erklärung zur Barrierefreiheit" or BFSG information, UK model; drafted from a completed audit, edited, and built as accessible HTML and PDF ([statements.md](statements.md)) | Done 0.2 |
| RP-06 | Reports in a language other than the interface language | Done 0.1 |
| RP-07 | Accessibility Conformance Report (WCAG, Section 508, EU and international editions) drafted from a completed audit, with levels chosen by a person, as accessible HTML, tagged PDF, an editable document and machine-readable OpenACR ([conformance-reports.md](conformance-reports.md)) | Done 0.7 |
| RP-08 | Report branding: logo, organisation name, colours | Done 0.4 |
| RP-09 | Read-only share link for a report: expiry, optional password, revocation, the project's list of links ([reports.md](reports.md#sharing-by-link)) | Done 0.4 |

## 6. Monitoring and alerts

| ID | Feature | Phase |
|---|---|---|
| MO-01 | Scheduled scans (daily, weekly on chosen days, monthly), at a time in a time zone; a run is skipped while a scan of the project is still running ([scheduled-scans.md](scheduled-scans.md)) | Done 0.2 |
| MO-02 | Score and issue trend charts: score, counted issues by severity, and new and fixed issues per scan over a chosen period, each with a data table ([trends.md](trends.md)) | Done 0.2 |
| MO-03 | Alerts by email on new critical or serious issues, failed scans and a score drop, in the project's language ([alerts.md](alerts.md)) | Done 0.2 |
| MO-04 | Slack, Microsoft Teams and Discord notifications in the project's language, with the channel address stored encrypted and limited to the services' domains ([chat-notifications.md](chat-notifications.md)) | Done 0.6 |
| MO-05 | Weekly digest email per user, on a day and time set for the installation, in the user's language, skipped in weeks without changes, with a signed one-click unsubscribe link ([weekly-digest.md](weekly-digest.md)) | Done 0.6 |

## 7. Developer tools

| ID | Feature | Phase |
|---|---|---|
| DV-01 | REST API with tokens and an OpenAPI description | Done 0.1 |
| DV-02 | Command-line tool: `eqlio scan <url>` with exit codes for CI, on its own or starting a scan on a server, as a .NET tool and a container image ([cli.md](cli.md)) | Done 0.4 |
| DV-03 | GitHub Action and GitLab CI template with a baseline, failing only on new issues; a build directory, a site the job starts or a preview address; job summary and report artifacts ([ci.md](ci.md)) | Done 0.4 |
| DV-04 | Comment on the pull or merge request with new, fixed and remaining failures against the baseline: a table by severity, the first new failures with rule, criteria and element (HTML in code blocks), a link to the full report; one comment updated on every run, skipped for forks without write access, in a chosen language ([ci.md](ci.md#pull-request-comments)) | Done 0.6 |
| DV-05 | Static source-code scan for web frameworks (JSX, Vue, Angular, Svelte templates) | Later 0.8 |
| DV-06 | Browser extension that sends the current page, including logged-in pages, to Eqlio | Later 0.8 |
| DV-07 | Outgoing webhooks for scan and issue events: signed, retried, recorded, and refused for internal addresses unless allowed ([webhooks.md](webhooks.md)) | Done 0.2 |
| DV-08 | Component-library scan (Storybook) | Later 0.8 |

## 8. Documents

| ID | Feature | Phase |
|---|---|---|
| DC-01 | Find PDF, Word, Excel and PowerPoint files linked from a site scan's pages and list them with their pages, link texts and sizes, without downloading them; a first look at each PDF from its first bytes (tagged, title, language); not scored ([documents.md](documents.md)) | Done 0.5 |
| DC-02 | PDF check: tagged or not, title, language, reading order, alt text, headings, tables, PDF/UA validation | Later 0.8 |
| DC-03 | AI-assisted PDF tagging with human review | Later 0.9 |
| DC-04 | Word, PowerPoint and Excel checks: headings, alt text, tables, reading order | Later 0.8 |
| DC-05 | Audio version of a document with section navigation: from a PDF with a text layer, HTML, Markdown or text, split by headings without running headers and page numbers, checked by a person, read a sentence at a time with highlighting by the browser's voices or optional server-made audio (Piper or an OpenAI-compatible service), shared by link and downloaded as one HTML file; scanned PDFs refused ([audio-versions.md](audio-versions.md)) | Done 0.7 |
| DC-06 | QR code that links printed material to a content page with its audio version, sign-language video, easy-to-read text, full text and large print: a permanent short address (optionally unguessable) on the organisation's own domain, the code as SVG (frame, text, address) and PNG with a chosen error correction, a page without session, cookie, script or third-party request for phone screen readers, a total of opens only, a print guide in nine languages ([content-pages.md](content-pages.md)) | Done 0.7 |

## 9. Media

| ID | Feature | Phase |
|---|---|---|
| MD-01 | List the video, audio and embedded players on a scan's pages from the page alone, with their caption and description tracks, autoplay, controls and a possible transcript nearby; a shown video without a caption track and sound that cannot be stopped are failures, embedded players are for review; no request to players or their services ([media.md](media.md)) | Done 0.5 |
| MD-02 | Generate captions from speech, with an editor, exported as WebVTT and SRT | Later 0.8 |
| MD-03 | Generate a transcript | Later 0.8 |
| MD-04 | Draft audio description from the video image, with human review | Later 0.9 |
| MD-05 | Live captions for meetings | Later 0.9 |

## 10. Mobile apps

| ID | Feature | Phase |
|---|---|---|
| MB-01 | Android app scan from an APK: labels, contrast, touch-target size, focus order, with screenshots | Later 0.9 |
| MB-02 | iOS app scan | Later 0.9 |
| MB-03 | Static source scan for mobile code (Jetpack Compose, SwiftUI, Flutter, React Native) | Later 0.9 |
| MB-04 | Manual checklist for screen-reader testing on a device | Later 0.9 |

## 11. Visitor toolbar

A toolbar that lets a visitor adjust how a site is shown. It is a comfort feature and does not make a site conformant. See [toolbar.md](toolbar.md).

| ID | Feature | Phase |
|---|---|---|
| WG-01 | Text size, spacing, line height, readable font, contrast and colour modes, link highlight, stop animations, reading guide | Done 0.1 |
| WG-02 | Read aloud | Done 0.1 |
| WG-03 | Preferences stored only in the visitor's browser; no tracking and no detection of assistive technology | Done 0.1 |
| WG-05 | Delivery from an Eqlio installation (versioned, cacheable, with an integrity value) or as a file the site hosts itself; per-project position, colour, language and offered settings, with embed code on the project page | Done 0.1 |
| WG-04 | Runtime patches for simple issues (labels, alt text, language attribute) applied by script | No |

## 12. Sign language

| ID | Feature | Phase |
|---|---|---|
| SL-01 | Attach recorded sign-language videos to pages, sections, documents and videos: a library per project (MP4 or WebM with type, size and length checks, sign language, interpreter, written text), optional smaller copies with ffmpeg, a sign-language button in the visitor toolbar only on pages with a video, a movable and resizable player used with the keyboard that never plays by itself, an embeddable player, a list for self-hosted toolbars, and coverage with the home page for BITV-4.1 ([sign-language.md](sign-language.md)) | Done 0.7 |
| SL-02 | Automatic sign-language avatar from text | Later 0.9 |

## 13. Design tools

| ID | Feature | Phase |
|---|---|---|
| DS-01 | Contrast checker and colour-blindness simulation for a palette: every pair against level AA for normal text, large text and interface components in a readable table, the nearest tone that passes, protanopia, deuteranopia, tritanopia and no colour vision with pairs that are hard to tell apart, the colours of a project's latest contrast failures in one click, shared by link and downloaded as JSON or CSS, worked out in the browser ([color-tool.md](color-tool.md)) | Done 0.6 |
| DS-02 | Design-file plugin (contrast, focus order, annotations) | Open |

## 14. Knowledge base

| ID | Feature | Phase |
|---|---|---|
| KB-01 | A help page for every rule: what it means, who it affects, how to fix it, code examples | Done 0.1 |
| KB-02 | Help pages translated into every interface language | Done 0.1 |
| KB-03 | Short guides by role: developer, designer, content editor, linked to the rule help pages and success criteria, and a "whose job is this" hint on each issue ([guides.md](guides.md)) | Done 0.6 |

## 15. Administration

| ID | Feature | Phase |
|---|---|---|
| AD-01 | Projects (one per site), each with its own settings | Done 0.1 |
| AD-02 | Local user accounts with a first-run setup | Done 0.1 |
| AD-03 | Roles: owner, admin, member and viewer, checked by the server on every request; invitations by e-mail or one-time link, disabling users, the last owner kept, a security log of role and secret changes ([roles.md](roles.md)) | Done 0.3 |
| AD-04 | Single sign-on with OpenID Connect (authorization code flow with PKCE): accounts linked only by a verified e-mail address, created at the first sign-in when allowed (all or listed domains), roles mapped from a group or role claim, password sign-in that can be turned off with a command-line way back in for owners, set-up examples for Keycloak, Microsoft Entra ID and Google ([single-sign-on.md](single-sign-on.md)); SAML 2.0 as service provider next to it, with metadata from an address or a file, signed responses checked for audience, recipient, time and replay, the same account rules, and attribute mapping for e-mail, name, role and team groups ([saml.md](saml.md)); LDAP and Active Directory sign-in with a service account search and the user's own bind, over LDAPS or StartTLS with certificate checks, escaped filters, no empty-password binds, groups read again at every sign-in for roles and teams, the same rate limit and lockout as passwords, and connection and user tests ([ldap.md](ldap.md)) | Partly: OIDC Done 0.3; SAML Done 0.7; LDAP Done 0.7 (not tried against a real Active Directory) |
| AD-05 | Teams inside the organisation, for many sites and departments: projects belong to a team or are general, members see only their teams' and the general projects on every endpoint, list and e-mail, team roles manager, member and viewer stand in for the installation role inside the team's projects, single sign-on groups join teams, an overview of scores and open issues by team for owners and administrators ([teams.md](teams.md)) | Done 0.7 |
| AD-12 | Several organisations in one installation (multi-tenancy) | No |
| AD-06 | Audit log of who changed what: sign-ins and failed sign-ins, users and roles, API tokens, projects and their settings, stored secrets (without their values), locked audits, deleted data and shared links, each with time, user or token, record, before and after and IP address; only added, kept for a set time (a year by default), filtered and downloaded as CSV by administrators and owners; IP addresses can be turned off ([audit-log.md](audit-log.md)) | Done 0.6 |
| AD-07 | Docker Compose install, backups, upgrade path, health endpoint | Done 0.1 |
| AD-08 | Works offline and behind a proxy; no outbound calls unless configured | Done 0.1 |
| AD-09 | Kubernetes Helm chart: the API and the worker as separate Deployments, a Service and optional Ingress, an external database by default or an embedded one for trials, shared volumes and a migrate job for several API copies, a restricted security context and network policies that keep the worker off internal networks ([install.md](install.md#kubernetes)) | Done 0.6 |
| AD-10 | CMS plugins (WordPress, Drupal) that show issues next to the content | Later 0.8 |
| AD-11 | Data retention: keep the latest scans or the scans of the last days, for the installation or per project, applied every night; scan lists, scores, trends and issues kept; scans of an audit's sample left alone; storage use per project; deleting a scan or all scan data of a project ([retention.md](retention.md)) | Done 0.3 |
| AD-13 | Panel theme colour for the installation: ready palettes checked for contrast in both themes, or the organisation's own colour if it has enough contrast; light or dark chosen per browser | Done 0.1 |

## 16. Languages

Interface, rule help and reports are all translated; a language counts as supported only when all three are.

| Language | Reason | Phase |
|---|---|---|
| English | Default | Done 0.1 |
| Turkish | Level A checklist and public-sector deadlines; rule help has to be written from scratch | Done 0.1 |
| German | BITV 2.0, BFSG; also Austria and Switzerland | Done 0.1 |
| French | RGAA has its own method and statement; also Belgium, Switzerland, Canada | Done 0.5 |
| Spanish | Public-sector reporting in Spain; Latin America | Done 0.5 |
| Italian | Yearly statement duty for public bodies | Done 0.6 |
| Dutch | Mandatory statement register | Done 0.6 |
| Portuguese | European Portuguese (Portugal) | Done 0.6 |
| Polish | Largest central-European market under the EU act | Done 0.6 |

Translations live in plain files so the community can add a language without touching code.

## Roadmap

The features still to come, by planned version, in the order they are planned.

| Version | Features |
|---|---|
| 0.6 | MO-04 Slack, Microsoft Teams and Discord notifications; MO-05 weekly digest; SC-15 broken links; DS-01 palette contrast and colour-blindness simulation; KB-03 guides by role; AD-06 audit log; SC-12 dark mode, reduced motion and forced colours; WCAG level AAA; DV-04 pull request comments; AD-09 Helm chart; Italian, Dutch, Portuguese and Polish |
| 0.7 | IS-06 issue trackers; AD-05 teams; AD-04 SAML; AD-04 LDAP; MT-05 assistive technology and user testing record; MT-04 full audit workspace; RP-07 and Section 508 Accessibility Conformance Report; France: RGAA; AI-07 assistant chat; AI-08 AI review; AI-10 MCP server; SL-01 sign-language videos; DC-05 read-aloud documents; DC-06 QR codes |
| 0.8 | DC-02 and PDF/UA PDF check; DC-04 office document checks; MD-02 and MD-03 captions and transcripts; SC-13 second rule engine; DV-06 browser extension; DV-08 Storybook scan; DV-05 source-code scan; AD-10 CMS plugins |
| 0.9 | AI-09 pull request with a fix; DC-03 AI-assisted PDF tagging; MD-04 audio description; MD-05 live captions; MB-04 screen-reader checklist; MB-01 Android; MB-03 mobile source scan; MB-02 iOS; SL-02 sign-language avatar |
