---
title: Give custom input fields a name
criteria: 4.1.2
---

## What it means

An element with an input role has no accessible name. The roles covered are `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` and `textbox`. These are custom fields, usually built from `<div>` elements with script, so they cannot use a `<label for>` the way native form controls do. Their name has to come from `aria-label`, `aria-labelledby` or `title`.

A field without a name is announced only by its role, for example "edit text" or "slider". The user cannot tell what to type or choose. Placeholder text or a nearby heading does not count unless it is connected to the field in code.

The check finds fields with no name at all. It cannot tell whether a name is accurate or matches the visible label, which is something a person needs to review.

## Who it affects

- Screen reader users, who reach a field without knowing what it is for.
- Voice control users, who usually activate a field by saying its visible label; that only works if the label is also the field's name.
- People with cognitive disabilities who use tools that read labels aloud or simplify forms.

## How to fix it

1. Consider using a native element instead: `<input>`, `<select>` or `<textarea>` with a `<label>` covers most needs and brings keyboard support with it.
2. If you keep the custom field, give it a visible label and connect it with `aria-labelledby`, pointing to the label's `id`.
3. If there is no room for a visible label, use `aria-label`, but make sure the purpose is still clear to sighted users, for example from an icon and its tooltip.
4. Make the name match the visible label text, or at least start with it, so voice commands work.
5. Do not rely on `aria-placeholder` or placeholder text alone; it is a hint, not a name.

## Examples

```html incorrect
<p>Delivery notes</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Delivery notes</p>
<div role="textbox" contenteditable="true" aria-multiline="true"
     aria-labelledby="notes-label"></div>
```

```html incorrect
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100"></div>
```

```html correct
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100" aria-label="Volume"></div>
```
