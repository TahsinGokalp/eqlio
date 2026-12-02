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

### Alternatives considered for the backend

- **A Rust full-stack framework (beta).** A trial app with a queue job, a scheduled job and translations ran well in containers and used very little memory. It was not chosen because the framework is pre-1.0 with breaking changes expected, has no built-in localisation, and would need a separate browser service in another language.
- **Node.js and TypeScript.** The native home of Playwright and axe-core. Remains the fallback if .NET turns out to be a poor fit.

## Open

| # | Topic | Options | Proposal |
|---|---|---|---|
| A | .NET version | 10 (long-term support) or 11 | 10 |
| B | Web interface | Server-rendered (Razor or Blazor), or a separate single-page app (React or Vue) talking to the API | To be decided |
| C | Background jobs and scheduling | Hangfire, Quartz.NET, or a small queue on PostgreSQL | To be decided |
| D | Container layout | One image for everything, or separate web and scan-worker images | Separate worker, because the browser is the heavy part |
| E | First AI providers | An OpenAI-compatible endpoint (covers local models) plus Anthropic | As listed |
| F | Visitor toolbar delivery | Served from the Eqlio installation, or a standalone script file the site hosts itself | To be decided |
| G | Report PDF generation | Print from the browser already used for scanning, or a PDF library | Browser print, with tagged PDF output verified |
| H | Rule help texts in Turkish | Write from scratch and offer upstream to the rule engine | To be decided |
| I | Project governance | Contribution guide, code of conduct, security policy, issue templates | Add before the first public announcement |
| J | Versioning and releases | Semantic versioning, changelog, published container images | As listed |
| K | Domain and trademark | Check the name before the first public announcement | To do |
| L | Authentication in the first release | Local accounts only, single sign-on afterwards | As listed |
| M | Database support | PostgreSQL only, or also SQLite for small installs | PostgreSQL only |
