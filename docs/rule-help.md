# Rule help pages

Every rule a WCAG A, AA or AAA project can run has a help page inside Eqlio: what the rule found, who it affects, how to fix it, an incorrect and a correct code example, and the success criteria it checks. "How to fix this" in the scan results and on an issue opens this page, not a page on the internet, so it works in an installation without internet access. The page links to the W3C Understanding document of each criterion as further reading.

The texts are Eqlio's own, written for this project. They are not copied from the rule engine's documentation or from W3C.

## Where the pages are

```
web/src/help/rules/<language>/<rule id>.md
```

One file per rule and language, for example `web/src/help/rules/en/image-alt.md`. The rule id is the rule engine's id, the same one shown next to each issue. The files are bundled into the web interface when it is built; each page is loaded only when it is opened. The page is at `/rules/<rule id>/help`.

Every page exists in English, Turkish, German, French, Spanish, Italian, Dutch, European Portuguese and Polish. When a page has no file in the interface language, the English page is shown with a note that it has not been translated yet, and the text is marked `lang="en"` so screen readers read it with an English voice.

Best practices may have no page yet; for those, "How to fix this" opens the rule engine's own page in a new tab, as before.

Scan reports link the same pages, under the installation's address ([reports.md](reports.md#help-links)). The list of rules with a page is taken from the English files when Eqlio is built.

## File format

`````markdown
---
title: Give every image a text alternative
criteria: 1.1.1
---

## What it means

What the rule found and why it is a barrier.

## Who it affects

- Groups of people and how they are affected.

## How to fix it

1. Concrete steps.

## Examples

```html incorrect
<img src="/images/logo.svg">
```

```html correct
<img src="/images/logo.svg" alt="Northwind Bakery">
```
`````

- **Front matter.** `title` is the page heading: a short instruction in sentence case. `criteria` lists the WCAG success criteria the rule checks, comma separated; it must match the rule engine's tags.
- **Sections.** Exactly four `##` headings, in this order. Translate the heading text; keep the order. No other heading levels.
- **Examples.** At least one fenced block marked `incorrect` and one marked `correct` after the language (`html incorrect`, `css correct`). The words `incorrect` and `correct` are keys, not text: do not translate them. Each block is shown with a visible "Incorrect example" or "Correct example" label in the interface language, as a labelled group that can be scrolled with the keyboard. Keep the code itself unchanged in translations, apart from human-readable text inside it (such as `alt` text) if it helps.
- **Markdown only.** Raw HTML in the text is shown as text, not rendered. Use `code` for element and attribute names. No images or tables.
- Do not promise conformance ("fully compliant", "guarantees accessibility"); say what the automated check can and cannot tell where it matters.

## Adding a translation

1. Create `web/src/help/rules/<language>/`, with the same language code as `web/src/locales/<language>`.
2. Copy an English file, keep its name, and translate the title and the text. Keep `criteria`, the number of sections and the example blocks as they are.
3. Follow the [glossary](glossary.md); add the language's column there first.
4. Run `npm --prefix web test`. The tests check that every translated page has an English page with the same criteria, the same number of sections and the same kinds of examples, and list every English page that the interface languages do not have yet.

Translations can be added one page at a time; untranslated pages fall back to English. No code changes are needed.

## Checks

- `web/src/help/ruleHelp.test.ts` reads the rule engine's rules (the `axe-core` package of the web tests) and fails when a WCAG A, AA or AAA rule that is neither experimental nor deprecated has no English page, when a page's `criteria` differ from the rule's tags, or when a page does not follow the format above. It also fails when the web package's engine version (major and minor) differs from the scanner's, so both are upgraded together.
- `RuleCatalogScanTests` (in the .NET crawl tests) reads the engine the scanner bundles and fails when a rule that a WCAG 2.0, 2.1 or 2.2 AAA project runs, other than a best practice, has no English page.
- `web/src/pages/ruleHelp.test.ts` runs axe-core on every help page, and `npm run check:browser` checks every page in a real browser (contrast, reflow at 320 px and 200 % zoom, visible focus) and fails when the interface requests anything from another origin.

After an engine upgrade, write the pages for new rules until both tests pass.

## Eqlio's own rules

The six `keyboard-…` rules ([keyboard-checks.md](keyboard-checks.md)), the five `layout-…` rules ([layout-checks.md](layout-checks.md)) and the rules of the extra modes, `reduced-motion` and `forced-colors-visibility` ([display-modes.md](display-modes.md)), are Eqlio's own, run by the scanner rather than the rule engine. Their severity, tags and names and descriptions in every interface language are in one file per kind, `web/src/rules/locales/keyboard.json`, `layout.json` and `modes.json`, which the scanner reads too (`web/src/rules/ownRules.ts`, `OwnRules` in the core). They have help pages like the engine's rules, and the tests above treat them as rules of the engine.

## Rule names and descriptions

The short rule name ("Images must have alternative text") and the description shown with each issue come from the rule engine, in English. Scans store them in English; the interface shows them in its own language, looked up by rule id:

| Language | Source |
|---|---|
| German | The rule engine's German translation, with Eqlio's own text in `web/src/rules/locales/de.json` where a rule is missing there or where its wording conflicts with the [glossary](glossary.md). The engine's file is kept unchanged as a copy in `web/src/rules/locales/engine/de.json`; a test fails when it differs from the installed `axe-core/locales/de.json`, and the file must be copied again after an engine upgrade. |
| French | The rule engine's French translation, kept unchanged in `web/src/rules/locales/engine/fr.json` like the German one, with Eqlio's own text in `web/src/rules/locales/fr.json` for the six rules it lacks and where its wording conflicts with the [glossary](glossary.md) (for example "intitulé accessible" and "libellé" for "nom accessible", "déprécié" for "obsolète"). |
| Spanish | The rule engine's Spanish translation, kept unchanged in `web/src/rules/locales/engine/es.json` like the German one, with Eqlio's own text in `web/src/rules/locales/es.json` for the 25 rules it lacks and where its wording conflicts with the [glossary](glossary.md) or reads badly. The engine's file is older than its English texts, so Eqlio replaces most of it (for example "Garantiza que" becomes "Comprueba que", "punto de referencia" becomes "región"). |
| Turkish | `web/src/rules/locales/tr.json`, Eqlio's own translation of the whole rule engine (rules, check messages and summaries) in the engine's locale format, so it can be offered to the engine project as it is. |

The scan reports read the same files: they are built into the .NET code as resources, so the interface and the reports always show the same text. A text without a translation is shown in English and marked `lang="en"`. `web/src/rules/ruleText.test.ts` lists every rule of the engine without a name or description in each language, and every message of the engine's template (`axe-core/locales/_template.json`) missing from the Turkish file or with different placeholders; both lists must be empty. After an engine upgrade, translate the new texts until the tests pass.

## Terms

Translations follow the [glossary](glossary.md). `web/src/rules/glossary.test.ts` fails when a Turkish, German, French or Spanish rule text or help page uses one of its words to avoid outside code.
