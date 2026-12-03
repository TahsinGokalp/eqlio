---
title: Label every drop-down list
criteria: 4.1.2
---

## What it means

A `<select>` element has no accessible name. No `<label>` is tied to it, and it has no `aria-label` or `aria-labelledby`. A screen reader announces a combo box and the selected option, but not what the choice is for.

A sighted user may guess the purpose from nearby text or the first option, such as "Choose…". Assistive technology does not make that link, and the first option disappears from view once something else is selected.

## Who it affects

- Screen reader users, who hear a list with no explanation of what it is for.
- Voice control users, who need a visible label to say in order to select the field.
- People with cognitive disabilities, who benefit from a clear, persistent label.
- Mouse and touch users, who can click a proper `<label>` to focus the field.

## How to fix it

1. Add a visible `<label>` with a `for` attribute that matches the `id` of the `<select>`, or wrap the `<select>` inside the `<label>`.
2. If the design has visible text that serves as a label, such as a table column header, point `aria-labelledby` at it.
3. Use `aria-label` only when there is truly no room for visible text, and make the purpose clear from context.
4. Do not rely on a placeholder option such as "Select…" or on `title` as the only label.
5. Keep the label text short and make it match what people see, so voice control users can say it.

The check can tell whether a name exists. It cannot tell whether the name is clear; a person must judge that.

## Examples

```html incorrect
<p>Country</p>
<select id="country">
  <option value="">Choose…</option>
  <option value="de">Germany</option>
</select>
```

```html correct
<label for="country">Country</label>
<select id="country">
  <option value="">Choose…</option>
  <option value="de">Germany</option>
</select>
```
