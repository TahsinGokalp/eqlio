# Rule help pages

Every rule a WCAG A or AA project can run has a help page inside Eqlio: what the rule found, who it affects, how to fix it, an incorrect and a correct code example, and the success criteria it checks. "How to fix this" in the scan results and on an issue opens this page, not a page on the internet, so it works in an installation without internet access. The page links to the W3C Understanding document of each criterion as further reading.

The texts are Eqlio's own, written for this project. They are not copied from the rule engine's documentation or from W3C.

## Where the pages are

```
web/src/help/rules/<language>/<rule id>.md
```

One file per rule and language, for example `web/src/help/rules/en/image-alt.md`. The rule id is the rule engine's id, the same one shown next to each issue. The files are bundled into the web interface when it is built; each page is loaded only when it is opened. The page is at `/rules/<rule id>/help`.

When a page has no file in the interface language, the English page is shown with a note that it has not been translated yet, and the text is marked `lang="en"` so screen readers read it with an English voice.

Rules that are not WCAG A or AA (best practices, AAA-only rules) may have no page yet; for those, "How to fix this" opens the rule engine's own page in a new tab, as before.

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
3. Run `npm --prefix web test`. The tests check that every translated page has an English page with the same criteria, the same number of sections and the same kinds of examples.

Translations can be added one page at a time; untranslated pages fall back to English. No code changes are needed.

## Checks

- `web/src/help/ruleHelp.test.ts` reads the rule engine's rules (the `axe-core` package of the web tests) and fails when a WCAG A or AA rule that is neither experimental nor deprecated has no English page, when a page's `criteria` differ from the rule's tags, or when a page does not follow the format above. It also fails when the web package's engine version (major and minor) differs from the scanner's, so both are upgraded together.
- `RuleCatalogScanTests` (in the .NET crawl tests) reads the engine the scanner bundles and fails when a rule that a WCAG 2.0, 2.1 or 2.2 AA project runs, other than a best practice, has no English page.
- `web/src/pages/ruleHelp.test.ts` runs axe-core on every help page, and `npm run check:browser` checks every page in a real browser (contrast, reflow at 320 px and 200 % zoom, visible focus) and fails when the interface requests anything from another origin.

After an engine upgrade, write the pages for new rules until both tests pass.
