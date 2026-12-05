# Contributing to Eqlio

Thank you for helping. Eqlio is an accessibility tool, so it has to be accessible itself; most of the rules below follow from that.

By taking part you agree to follow the [code of conduct](CODE_OF_CONDUCT.md). Security problems are reported privately, as described in the [security policy](SECURITY.md), never in a public issue.

## Before you start

- **Bugs.** Open an issue with the bug report form. Include the Eqlio version or commit, how it is installed, and the steps to reproduce.
- **Features and larger changes.** Open an issue first and describe the problem you want to solve. The decisions already made, and the topics still open, are in [docs/decisions.md](docs/decisions.md); the planned features and phases are in [docs/features.md](docs/features.md).
- **Small fixes** (typos, wording, an obvious bug) can go straight to a pull request.

## Development setup

[docs/development.md](docs/development.md) describes the layout of the repository, how to run Eqlio with Docker or locally, and every check. In short:

```sh
dotnet build Eqlio.slnx
dotnet test Eqlio.slnx            # needs Docker for the database tests
npm --prefix web test
npm --prefix web run build
npm --prefix toolbar test
npm --prefix toolbar run build
```

Changes to the Compose files or the images should also pass `tests/install/offline-check.sh` and `tests/install/backup-check.sh`.

## Branches

- `main` holds what has been released or is ready for release.
- `develop` is where work comes together. Base your branch on `develop` and open the pull request against `develop`.
- Keep a pull request to one topic. Rebase on `develop` rather than merging it into your branch.

## Commits

- One line in English, in the imperative, saying what the change does: `Add a skip link to the report page`, `Fix the contrast of disabled buttons in the dark theme`.
- No prefixes, emoji or trailers are needed.
- Never commit secrets: `.env` files, passwords, tokens, API keys, key rings or signing keys.

## Pull requests

A pull request is ready for review when:

- the checks in continuous integration pass
- new behaviour has tests; a fixed bug has a test that failed before the fix
- documentation in `docs/` is updated when behaviour, settings or the API change; a database migration that rewrites existing data is listed in the [migration notes](docs/install.md#migration-notes)
- the change is listed under `Unreleased` in [CHANGELOG.md](CHANGELOG.md) if users will notice it
- the accessibility checklist in the pull request template is done for every interface change

### Accessibility of the interface

Every screen of Eqlio, the reports and the visitor toolbar must meet WCAG 2.2 level AA. For an interface change:

- it works with the keyboard alone, in a sensible order, with a visible focus indicator
- every control has an accessible name, and form fields have labels, hints and errors linked to them (use `FormField` and `ChoiceGroup`)
- text and controls meet the contrast requirements in the light and the dark theme; colours come from the theme tokens
- the page works at 320 px width and at 200 % zoom without sideways scrolling
- new components are checked as described in [docs/development.md](docs/development.md#components)
- `npm --prefix web test` and, for visual changes, `npm run check:browser` in `web` pass

Automated checks find only part of the problems. If you can, also try the change with a screen reader and say which one in the pull request.

### Wording

Eqlio never promises conformance. Do not write that something is "fully compliant", "guarantees accessibility" or makes a site conform automatically, in the interface, the reports or the documentation. Say what was checked and what still needs a person.

## Translations

The interface is in English, Turkish, German, French and Spanish. Every new text in the interface is added in all of them in the same pull request; the tests fail when a language is missing a key. Adding a language is described in [docs/languages.md](docs/languages.md).

- Interface messages are in `web/src/locales/<language>/<area>.json`. The file name is the key prefix.
- Follow the [glossary](docs/glossary.md) for accessibility terms. If a term is missing, add it there first.
- Rule names and descriptions are in `web/src/rules/locales` ([docs/rule-help.md](docs/rule-help.md#rule-names-and-descriptions)).
- The visitor toolbar has its own texts in `toolbar/src/i18n.ts`.

Corrections to an existing translation are welcome at any time. To add a new language, open an issue first: a language touches the interface, the rule texts, the help pages, the reports and the toolbar, and its order is set in [docs/decisions.md](docs/decisions.md) (decision 7).

## Rule help pages

Each rule has a help page in `web/src/help/rules/<language>/<rule id>.md`. [docs/rule-help.md](docs/rule-help.md) describes the file format, how to translate a page and the tests that check them. In short:

1. Copy an existing page of the same language and keep the front matter (`title`, `criteria`) and the four sections in order.
2. Give at least one `incorrect` and one `correct` example.
3. Write the text yourself; do not copy it from the rule engine's documentation or from W3C.
4. Run `npm --prefix web test`.

## Licence

Eqlio is licensed under the [GNU Affero General Public License v3.0](LICENSE). By contributing you agree that your contribution is licensed under the same terms.
