# Guides by role

Three short guides, each meant to be read in one sitting, open from **Guides** in the side menu:

| Guide | Covers |
|---|---|
| Developers | Semantic HTML, keyboard use, when to leave ARIA out, form fields, focus management |
| Designers | Contrast, target size, the focus indicator, not relying on colour alone, reflow and text size, motion |
| Content editors | Page titles and headings, text alternatives, link text, data tables, plain language and the language of a passage, documents and video |

Every section has a short incorrect and correct example, and ends with the rules that check it, linked to their [help pages](rule-help.md), and the WCAG success criteria behind it, linked to their Understanding documents. Like the rule help pages, the guides are bundled into the interface and open without internet access; only the Understanding documents are on the W3C site. The names of the criteria come from the installation; without them the numbers are shown.

The texts are Eqlio's own. They say what the automated checks can and cannot find and promise no conformance.

## Whose job is it

An issue found by a rule shows **Whose job is this?** under the rule: one sentence on the role that usually fixes it, and links to the guides that cover it. The roles come from `web/src/help/guideRoles.ts`:

- designers first: contrast, links told apart only by colour, target size, the focus indicator, reflow, text size and spacing, blinking and moving text;
- content editors first: page titles, headings, text alternatives of images, link names, data table headers, the language of a passage, captions and sound that plays on its own;
- developers for every other rule.

The second and later guides of a rule can help too; the developer is usually among them, because most fixes end up in the markup. Manual issues have no hint.

## Where the guides are

```
web/src/help/guides/<language>/<guide>.md
```

`<guide>` is `developer`, `designer` or `content-editor`; the page is at `/guides/<guide>`.

## File format

`````markdown
---
title: Accessibility for designers
summary: Contrast, target size, the focus indicator, not relying on colour alone, and motion.
---

An introduction of a paragraph or two.

## Give text and controls enough contrast

The text of the section, with lists where they help.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; }
```

```css correct
.hint { color: #595959; background: #ffffff; }
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```
`````

- **Front matter.** `title` is the page heading, `summary` the line under it and in the list of guides.
- **Sections.** An introduction, then `##` sections only. Each section has at least one `incorrect` and one `correct` example (the same keys as on [rule help pages](rule-help.md#file-format)) and exactly one ` ```related ` block.
- **Related block.** `rules:` lists rule ids that have a help page; `criteria:` lists success criterion numbers. The interface shows the rules by the title of their help page in the reader's language. Keep the block unchanged in translations.
- **Markdown only**, as on rule help pages: no raw HTML, images or tables.

## Checks

- `web/src/help/guides.test.ts` checks the layout above, that every rule a guide links to has a help page, that the issue hint of every such rule leads to that guide, that every rule with a help page has a role, and that every interface language has every guide with the same sections, examples and related blocks as the English one. A guide missing in a language is listed; the interface shows the English guide with a note until then.
- `web/src/rules/glossary.test.ts` checks the translated guides against the [glossary](glossary.md) like the rule help pages.
- `web/src/pages/guides.test.ts` runs axe-core on every guide in every interface language, and `npm run check:browser` checks the list and every guide in a real browser (contrast, reflow at 320 px and 200 % zoom, visible focus).

## Adding a translation

Copy the English files into `web/src/help/guides/<language>/`, keep their names, and translate the front matter, headings, text and the human-readable text inside the examples. Keep the info strings of the code blocks and the related blocks as they are, and follow the [glossary](glossary.md). Run `npm --prefix web test`.
