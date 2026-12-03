---
title: Pair braille-only labels with a regular text equivalent
criteria: 4.1.2
---

## What it means

An element uses `aria-braillelabel` or `aria-brailleroledescription` without the ordinary attribute it is meant to sit alongside. These braille attributes let authors give a shorter or specially formatted version of a name or role description for refreshable braille displays. They are meant as an addition, never as the only source of that information.

The pairs are:

- `aria-braillelabel` only makes sense on an element that already has an accessible name, from its content, a `<label>`, `aria-label` or `aria-labelledby`.
- `aria-brailleroledescription` only makes sense together with an `aria-roledescription`.

When the regular version is missing, speech output and most other tools have nothing to announce, and braille displays that do not support the newer attributes have nothing either. Only a small group of users would get the text, and the control is unnamed for everyone else.

## Who it affects

- Screen reader users who listen with speech, who get no name or no custom role description.
- Braille users whose display or screen reader does not yet support the braille attributes.
- Voice control users, who need a name to say aloud.

## How to fix it

1. For each `aria-braillelabel`, make sure the element has a proper accessible name first. Add visible text, a `<label>`, `aria-label` or `aria-labelledby`.
2. For each `aria-brailleroledescription`, add an `aria-roledescription` with the full wording.
3. Ask whether you need the braille attribute at all. In most cases the regular name works fine in braille, and the braille-specific version should be kept for real abbreviations or symbols that braille users expect.
4. Keep the braille version consistent in meaning with the regular one; it should be a shorter form, not different information.
5. The check confirms that a regular equivalent exists. It cannot judge whether the braille text is a sensible abbreviation, so have it reviewed by someone who reads braille if you can.

## Examples

```html incorrect
<button type="button" aria-braillelabel="snd">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="sld">Quarterly results</article>
```

```html correct
<button type="button" aria-label="Send" aria-braillelabel="snd">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="slide" aria-brailleroledescription="sld">Quarterly results</article>
```
