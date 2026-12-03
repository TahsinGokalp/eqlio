# Decisions

A running record of what has been decided for Eqlio and what is still open. The feature list and release phases are in [features.md](features.md).

## Decided

| # | Topic | Decision | Reason |
|---|---|---|---|
| 1 | Name | Eqlio, with the tagline "Accessibility without barriers" | |
| 2 | License | AGPL-3.0 | Anyone may use, change and customise it; a changed version offered to others must stay open. |
| 3 | Distribution | Self-hosted with Docker Compose; one installation serves one organisation | Multi-tenancy is not planned. |
| 4 | Backend | .NET (ASP.NET Core) with PostgreSQL | Official Playwright and axe-core packages exist for .NET, so scanning runs in the same code base without a second service. Mature, long-term support, built-in localisation. |
| 5 | Scanning | A real browser driven by Playwright, with axe-core as the first rule engine | Deterministic detection first; AI only explains and suggests. |
| 6 | AI | Several providers and models side by side, a model chosen per task, local models supported, and the product works with AI switched off | |
| 7 | Languages | English, Turkish and German in the first release; then French and Spanish; later Italian, Dutch, Portuguese, Polish and Arabic | Interface, rule help and reports are translated together. |
| 8 | Visitor toolbar | Included in the first release as a comfort feature | It is never presented as a way to reach conformance, and it does not patch pages at runtime. |
| 9 | Claims | No promise of full or automatic conformance anywhere in the product or its documentation | Automated testing covers only part of WCAG. |
| 10 | After the first release | Scheduled scans and trends, scans behind a login, the Turkish Level A checklist, statement generator, CLI and CI | |
| 11 | Later | Documents, media, sign language, audio and QR features; mobile app scanning comes last | |
| 12 | Repository content | English | The project is meant for international use. |
| 13 | .NET version | The current release (11) | |
| 14 | Web interface | A Vue and TypeScript single-page app that talks to the API | |
| 15 | Background jobs and scheduling | Hangfire, stored in PostgreSQL | No extra service to run. |
| 16 | Container layout | Separate API and scan-worker images | The browser is the heavy part and can be limited and scaled on its own. |
| 17 | Visitor toolbar delivery | One script, usable both from an Eqlio installation and as a file a site hosts itself | |
| 18 | Interface components | shadcn-vue (Tailwind CSS and Reka UI), copied into the repository as source | MIT licensed. Each component is checked against WCAG 2.2 AA before use; the library alone does not guarantee conformance. |
| 19 | Theme colour | An administrator picks the panel's colour from verified palettes or enters a custom colour, which is accepted only if it meets contrast requirements. One colour per installation, stored in the database and applied through the interface's CSS variables; the dark theme and the hover and pressed tones are derived from it. Light or dark is each browser's own choice | The colour is the organisation's; reading comfort is the person's. A derived tone can always be found, so one colour is enough to ask for. |
| 20 | Accessibility score | Computed on request from severity and the share of checked pages each issue affects; versioned, best practices left out, shown everywhere with a note that it is not a statement of conformance ([score.md](score.md)) | Scans stay comparable over time, and the number cannot be mistaken for a conformance claim. |
| 21 | First AI providers | An OpenAI-compatible endpoint (which also covers local model servers) and Anthropic, several side by side, with the model chosen per task and model ids taken from the settings only | One generic protocol reaches most services and local models; nothing is sent anywhere until the operator sets a provider up. |
| 22 | Stored secrets | API keys are encrypted with Data Protection using a key ring kept in its own volume, apart from the database and from the session keys | A database backup alone does not reveal the keys. |
| 23 | Checking suggested fixes | The worker checks each AI fix with the same rule on the element alone, in an offline page where nothing can run, before it is shown; rules that depend on the rest of the page are never shown as verified, and fixes needing human wording are drafts | A model's fix is only as good as the rule says; the check cannot see the page, so it must not claim more than it checked. |
| 24 | Report PDF generation | The worker prints the HTML report with the browser it already has, as a tagged PDF, then adds what PDF/UA-1 asks for and the browser leaves out (metadata, link descriptions, list bodies) as an incremental update; every report is checked with veraPDF in the tests | No second rendering engine or PDF library to keep in step with the HTML; one document, one structure. |
| 25 | API tokens | Personal tokens sent as `Authorization: Bearer`; only a SHA-256 hash is stored, the secret is shown once; requests with a token skip the request-token check, are rate limited per token and cannot manage tokens or change the password; a token may expire and may be limited to reading (`GET`/`HEAD` only, `403` otherwise) | A token is high-entropy, so a fast hash is enough and allows lookup; a browser never adds the header itself, so such requests cannot be forged from another site; a leaked token must not be able to outlive its revocation or take the account over. |
| 26 | Rule help pages | Eqlio's own texts in Markdown files, one per rule and language, bundled into the web interface; "How to fix this" opens them instead of the rule engine's website, and an untranslated page falls back to English ([rule-help.md](rule-help.md)) | Works without internet access, can be translated without code changes, and tests can check that every WCAG rule has a page. |
| 27 | Rule names and descriptions in other languages | Scans keep the rule engine's English texts; the interface looks up the translation by rule id when it shows them. German uses the rule engine's own translation, corrected where it conflicts with the [glossary](glossary.md); Turkish is Eqlio's own translation in the engine's locale format. A text without a translation is shown in English, marked as English | Old scans read in every language, a corrected translation applies everywhere, and the Turkish file can be offered to the engine project as it is. |
| 28 | Toolbar embed code | The installation serves the toolbar at an address made of its version and a short hash of the file, cached for good, readable from any origin and given with a Subresource Integrity value; the project's toolbar settings are written into the code as `data-` attributes ([toolbar.md](toolbar.md#adding-it-to-a-site)) | A changed file always gets a new address, so a cached copy never fails its integrity check; the toolbar asks the installation for nothing, so the self-hosted copy needs no Eqlio at all. Only the current version is served: after an upgrade the code must be copied again. |
| 29 | Production setup | `compose.yml` is the production stack: no default database password (Compose refuses to start without one), resource limits, health checks for every service, non-root API and worker without capabilities, read-only file systems. Development uses `compose.dev.yml` ([install.md](install.md)) | A default password ends up in production; the limits keep a heavy scan from starving the database. |
| 30 | Reverse proxy and public address | Forwarded headers are trusted only from the networks in `ReverseProxy:TrustedNetworks`; `PublicUrl` gives the address used in the toolbar's embed code. Eqlio runs at the root of a host name, not under a sub-path | A client must not be able to claim another address or HTTPS; the embed code must not carry an internal address. |
| 31 | Outgoing proxy | `HTTP_PROXY`, `HTTPS_PROXY` and `NO_PROXY` are honoured by the API's HTTP client and by the worker's filtering proxy, which checks each host first and then passes the connection on through the organisation's proxy | Scans stay subject to the internal-network check whether or not a proxy is used. |
| 32 | Backups | Shell scripts around `pg_dump`/`pg_restore` and a tar of the `storage` and `keys` volumes, checked by restoring into a new installation ([install.md](install.md#backups)) | No extra service; the key ring travels with the backup, so encrypted settings stay readable. |
| 33 | Worker image | Only Chromium's headless shell is installed, not the full browser | Scans, screenshots and PDFs run headless; the full browser added about 630 MB. |
| 34 | Project governance | A contribution guide ([CONTRIBUTING.md](../CONTRIBUTING.md)), the Contributor Covenant 2.1 as code of conduct, a security policy that takes reports only through GitHub's private vulnerability reporting ([SECURITY.md](../SECURITY.md)), and issue and pull request templates with an accessibility checklist | Reports stay private without publishing a personal address; every interface change is checked against the same list. |
| 35 | Versioning and releases | Semantic versioning with tags `vX.Y.Z`, starting at `v0.1.0`; before 1.0 a minor version may break compatibility. [CHANGELOG.md](../CHANGELOG.md) in the Keep a Changelog format, with an `Unreleased` section filled in by each pull request. The API and worker images are published to the GitHub Container Registry (`ghcr.io`) when a release is tagged, as `X.Y.Z`, `X.Y` and `latest`; the production Compose file pulls them by default, and building from source stays possible with `compose.build.yml` | Installing and upgrading no longer needs a build; versions say whether an upgrade can break something. |
| 36 | Encrypting the key rings | Optional: a certificate from the configuration (`DataProtection:CertificatePath`) encrypts the session and secrets key rings; without one, they are stored unencrypted as before. The certificate is not part of backups ([install.md](install.md#encrypting-the-key-rings)) | A copy of the database, of the `keys` volume or of a backup is then of no use on its own; small installations need not manage a certificate. |

### Alternatives considered for the backend

- **A Rust full-stack framework (beta).** A trial app with a queue job, a scheduled job and translations ran well in containers and used very little memory. It was not chosen because the framework is pre-1.0 with breaking changes expected, has no built-in localisation, and would need a separate browser service in another language.
- **Node.js and TypeScript.** The native home of Playwright and axe-core. Remains the fallback if .NET turns out to be a poor fit.

## Open

| # | Topic | Options | Proposal |
|---|---|---|---|
| H | Turkish rule texts upstream | Offer Eqlio's Turkish translation of the rule engine (`web/src/rules/locales/tr.json`) to the rule engine project | Written from scratch; offered upstream later (sending is a separate decision) |
| K | Domain and trademark | Check the name before the first public announcement | To do |
| L | Authentication in the first release | Local accounts only, single sign-on afterwards | As listed |
| M | Database support | PostgreSQL only, or also SQLite for small installs | PostgreSQL only |
