# Languages

Eqlio speaks English, Turkish, German, French, Spanish, Italian, Dutch, European Portuguese and Polish. English is the source: every other language is translated from it, and a text that has no translation yet is shown in English, marked `lang="en"`.

A language covers everything a person reads: the web interface, the rule names and descriptions, the rule help pages, the guided tests, the scan and audit reports, the e-mails, the shared report pages, the command-line tool, the visitor toolbar, and the names of the WCAG success criteria and EN 301 549 clauses. Accessibility statements are not part of a language: each statement template has its own languages, after its legal source ([statements.md](statements.md)).

## Where the language list is

The list of languages is kept in three places, one per program, and a test fails when they differ:

| Program | List |
|---|---|
| Web interface | `locales` in `web/src/i18n.ts`, with each language's own name (`Français`) |
| Server, reports, e-mails, command-line tool | `InterfaceLanguages.All` in `src/Eqlio.Core/Localization/InterfaceLanguages.cs`, with the culture dates and numbers are written in (`fr-FR`) |
| Visitor toolbar | `LANGS` in `toolbar/src/settings.ts` (the toolbar is a separate script without dependencies) |

`InterfaceLanguagesTests` compares the server's list with the other two and with the folders under `web/src/locales`. Every other place takes the languages from these lists: language menus and pickers, the project's report language, the e-mail language, the report and API checks, and the command line's `--lang`.

## Dates, numbers and plurals

- **Web interface.** Dates and numbers are written by vue-i18n (`d()`, `n()`) in the interface language, using `pt-PT` for European Portuguese via `useLocaleFormats`. Plural messages list their forms separated by `|`. The default rule treats 1 as singular and 0 as plural; a language with other rules adds a function to `pluralRules` in `web/src/i18n.ts`. French treats 0 and 1 as singular ("0 problème", "1 problème", "2 problèmes"). Polish has three forms ("1 problem", "2 problemy", "5 problemów", "22 problemy"). Polish messages keep an explicit zero form where English has one.
- **Reports, e-mails, command line.** The texts are .NET format strings written with the language's culture from `InterfaceLanguages` (`InterfaceLanguages.Culture`), so dates and numbers follow the language (`5 décembre 2026`, `1 234,5`). Where a count needs a plural, the text has separate keys for it.

## Adding a language

Use the language's two-letter code (`es`) everywhere. Translate from English, never from another translation.

1. **Glossary.** Add the language's column to [glossary.md](glossary.md), with the sources the terms follow (an authorised W3C translation of WCAG where there is one), and its words to avoid. Do this first: every text below follows it.
2. **Language lists.** Add the code to the three lists above. The tests then list everything that is still missing.
3. **Web interface.** Copy `web/src/locales/en/` to `web/src/locales/<code>/` and translate every file. Keep the keys, the placeholders (`{name}`), the linked messages (`@:key`) and an explicit zero form where present. Use the number of forms required by the new language. Add a plural rule to `web/src/i18n.ts` when the language needs one. `npm --prefix web test` checks that every language has exactly the English keys and no empty message.
4. **Rule names and descriptions.** When the rule engine ships a translation (`web/node_modules/axe-core/locales/<code>.json`), copy it unchanged to `web/src/rules/locales/engine/<code>.json`, put Eqlio's corrections and the missing rules in `web/src/rules/locales/<code>.json`, and add `web/src/rules/texts/<code>.ts` and a loader in `web/src/rules/ruleText.ts` like the German and French ones. Otherwise translate the engine's template (`_template.json`) into `web/src/rules/locales/<code>.json`, as for Turkish. Add the language to the `help` and `description` of Eqlio's own rules in `web/src/rules/locales/keyboard.json`, `layout.json` and `modes.json`. Embed the new files in `src/Eqlio.Core/Eqlio.Core.csproj` and read them in `src/Eqlio.Core/Rules/RuleTexts.cs`. See [rule-help.md](rule-help.md#rule-names-and-descriptions).
5. **Rule help pages.** Translate `web/src/help/rules/en/*.md` into `web/src/help/rules/<code>/` ([rule-help.md](rule-help.md#adding-a-translation)). Pages can be added one at a time; missing ones fall back to English. Translate the guides by role in `web/src/help/guides/en/` the same way ([guides.md](guides.md#adding-a-translation)).
6. **Server texts.** Add the language to each text table in the .NET code. Each has a test that fails when a language has other keys than English:
   - `src/Eqlio.Core/Reports/ReportText.cs`: scan and audit reports;
   - `src/Eqlio.Core/Alerts/AlertText.cs`: e-mails;
   - `src/Eqlio.Api/Sharing/SharedReportPages.cs`: the pages of a shared report link;
   - `src/Eqlio.Cli/CliTexts.cs`: the command-line tool's output and reports;
   - `src/Eqlio.Core/Wcag/WcagCatalog.cs`, `src/Eqlio.Core/Audits/Europe/En301549.cs` and `src/Eqlio.Core/Audits/Europe/BitvSteps.cs`: the names of the success criteria, clauses and BITV 2.0 test steps;
   - `src/Eqlio.Core/Ai/ExplanationPrompt.cs`, `FixPrompt.cs`, `Summary/SummaryPrompt.cs` and `AltText/AltTextPrompt.cs`: the language the AI model is asked to write in, and the headings it uses;
   - `src/Eqlio.Core/Ai/Summary/SummaryCheck.cs`: the wording that states or denies conformance in the language, which an AI summary may not use, and how numbers are written;
   - `src/Eqlio.Core/Ai/AltText/AltTextCandidates.cs`: generic words ("image", "photo") that make a text alternative a candidate for a suggestion;
   - `src/Eqlio.Core/Audits/SampleSuggester.cs`: the words in addresses and titles that find the key pages of an audit sample (contact, sign-in, search …);
   - `src/Eqlio.Core/Localization/InterfaceLanguages.cs`: `Colon`, when the language writes a space before a colon (French: a no-break space).

   The CSV exports use a comma for English and a semicolon for every other language, as spreadsheet programs expect in those languages; a new language that expects a comma needs a change in `IssueEndpoints.Export.cs` and `Audits/AuditTableEndpoints.cs`. Tests with example texts per language (`[InlineData]` rows, for example in `ReportHtmlTests`, `AlertMailTests` and `SummaryTests`) need a row for the new language.
7. **Visitor toolbar.** Add the messages and the language's own name to `toolbar/src/i18n.ts`.
8. **End-to-end test.** Add a project for the language to `tests/e2e/playwright.config.ts`; the scenario then runs once in it.
9. **Check the layout.** Translations are often longer than English. Build the interface and run `LOCALE=<code> npm --prefix web run check:browser -- <screenshot directory>`: every page is opened in the language at desktop width, at 320 px and at 200 % zoom, and fails on sideways scrolling. Look through the screenshots for cut-off text. For scan reports, set `EQLIO_REPORT_SCREENSHOTS` to an absolute output directory when running `ReportScanTests`. For the toolbar, build it and run `npm --prefix toolbar run check:browser -- <screenshot directory>`.
10. **Review.** Read the whole translation once from start to end in the running interface. A review by a native speaker who knows accessibility is strongly recommended before a release.

## French

French follows the W3C authorised French translation of WCAG 2.1 and the RGAA's wording ([glossary.md](glossary.md)). The rule names and descriptions are the rule engine's French translation, with Eqlio's corrections and the rules it lacks in `web/src/rules/locales/fr.json`. The names of the WCAG 2.2 success criteria that the authorised WCAG 2.1 translation does not have are Eqlio's own. The RGAA criteria and a French accessibility statement template are not part of the language.

## Italian, Dutch, European Portuguese and Polish

The [glossary](glossary.md) lists each language’s WCAG source and terminology. The rule names and descriptions start from the corresponding axe-core translation, with Eqlio’s additions for missing and custom rules. Portuguese uses the `pt_PT` engine file and the `pt-PT` culture; the application code is `pt`. The [EU model](statements.md) is available in all four languages.

## Spanish

Spanish is neutral Spanish that reads the same in Spain and Latin America: buttons use the infinitive, sentences address the reader as "usted", and regional words are avoided ([glossary.md](glossary.md)). The terms follow the W3C candidate authorised Spanish translation of WCAG 2.0, the only Spanish translation of WCAG the W3C lists; the names of the success criteria new in WCAG 2.1 and 2.2 are Eqlio's own. The rule names and descriptions are the rule engine's Spanish translation, with Eqlio's corrections and the rules it lacks in `web/src/rules/locales/es.json`. Dates and numbers are written in the `es-ES` culture. The EU model accessibility statement is offered in Spanish after the official Spanish text of Decision (EU) 2018/1523 ([statements.md](statements.md)).
