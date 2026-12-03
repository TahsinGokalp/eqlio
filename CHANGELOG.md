# Changelog

All notable changes to Eqlio are listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html). Before version 1.0, a minor version may contain changes that are not backwards compatible; they are listed under **Changed** or **Removed** with what to do.

Each release names the database migrations that rewrite existing data (see the [migration notes](docs/install.md#migration-notes)). Security fixes are listed under **Security** and announced in a GitHub security advisory.

## [Unreleased]

### Added

- Site scanning in a real browser with axe-core, crawling from a sitemap or by following links, at desktop and mobile sizes.
- Issue lists grouped across pages, with filters, status, review decisions, screenshots and CSV or JSON export.
- An accessibility score, with a note that it is not a statement of conformance.
- Rule help pages and rule texts in English, Turkish and German.
- Explanations and suggested fixes from AI providers set up by the operator, each fix checked against the rule before it is shown.
- HTML and tagged PDF reports.
- Personal API tokens and an OpenAPI description of the API.
- A theme colour for the panel, chosen from palettes checked for contrast or entered as the organisation's own colour.
- A visitor toolbar with display settings and reading aloud, served by the installation or hosted by the site itself.
- A production Docker Compose stack with backup and restore scripts.
- Contribution guide, code of conduct, security policy, and issue and pull request templates.

[Unreleased]: https://github.com/TahsinGokalp/eqlio/commits/develop
