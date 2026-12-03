---
title: Give every tooltip readable text
criteria: 4.1.2
---

## What it means

An element with `role="tooltip"` has no accessible name. A tooltip exists only to hold a short piece of text, so when it is empty, or its content is hidden from assistive technology, the extra information it was meant to give never reaches screen reader users.

Tooltips are often filled in by a script just before they appear, or contain only an icon. If the check runs while the tooltip is empty, or the text lives somewhere assistive technology cannot reach, it reports this problem.

The check can tell that the tooltip has no name. It cannot tell whether the control that opens the tooltip actually refers to it, or whether the text is helpful; review those by hand.

## Who it affects

- Screen reader users, who miss hints, keyboard shortcuts or field instructions that sighted users see on hover.
- Keyboard users who rely on assistive technology to read the tooltip when a control gets focus.
- People with cognitive disabilities, who benefit from the extra explanation when it is both visible and announced.

## How to fix it

1. Put the tooltip text inside the element with `role="tooltip"`. Plain text content is the most reliable source of a name.
2. If the tooltip must stay visually compact, you can use `aria-label` or `aria-labelledby` instead, but plain text content is usually better.
3. Do not put `aria-hidden="true"` on the tooltip or on its text.
4. Connect the tooltip to the control it describes with `aria-describedby` on that control, pointing to the tooltip's `id`. Otherwise the text has a name but is never announced at the right moment.
5. If your script fills the tooltip later, make sure it is never left empty in the page; remove it or keep the text in place.
6. Keep tooltips to short, non-essential hints. Information people need to complete a task belongs in the page itself.

## Examples

```html incorrect
<button aria-describedby="tip-save">Save</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Save</button>
<div role="tooltip" id="tip-save">Saves a draft. Press Ctrl+S to save at any time.</div>
```
