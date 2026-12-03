---
title: Use ARIA attributes only where the element's role allows them
criteria: 4.1.2
---

## What it means

Some ARIA attributes are allowed on an element only under certain conditions. This rule looks at two common cases:

- A native checkbox, `<input type="checkbox">`, has an `aria-checked` value that disagrees with its real checked state. The browser already reports whether the box is checked, so `aria-checked` adds nothing and, when it is out of date, gives assistive technology conflicting information.
- A table row (`<tr>`) uses attributes that only belong to rows in a tree grid, such as `aria-expanded`, `aria-level`, `aria-posinset` or `aria-setsize`, inside an ordinary table. Rows in a plain table cannot be expanded or nested, so these attributes are not supported there.

In both cases a screen reader may announce the wrong state, or ignore the attribute so the information the author meant to share never arrives.

## Who it affects

- Screen reader users, who may hear "not checked" for a box that is checked, or miss that a row can be expanded.
- Braille display users, who get the same wrong or missing state.
- Voice control users, whose tools describe controls from the same information.

## How to fix it

1. On native checkboxes, remove `aria-checked` and let the `checked` attribute and property carry the state. For a "partly checked" state, set the element's `indeterminate` property from script instead.
2. If you need to keep `aria-checked` for some reason, make sure script updates it every time the box changes, so the two never disagree. Removing it is simpler and safer.
3. For table rows that expand, collapse or nest, decide whether the table really is a tree grid. If it is, set `role="treegrid"` on the `<table>` and provide the keyboard behavior a tree grid needs.
4. If the table is a plain data table, remove the tree-only attributes from its rows and expose the show/hide control as a button inside a cell, with `aria-expanded` on that button.
5. The check reports the mismatch; a person still needs to confirm that the remaining state matches what is shown on screen.

## Examples

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">Send me the newsletter</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">Send me the newsletter</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>Invoices 2025</td><td>12 files</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">Invoices 2025</button></td>
    <td>12 files</td>
  </tr>
</table>
```
