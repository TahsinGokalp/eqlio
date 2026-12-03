---
title: Use one label element per form field
criteria: 3.3.2
---

## What it means

A form field is connected to more than one `<label>` element, either through several `<label for>` elements with the same target or through a mix of a wrapping `<label>` and a `<label for>`. Browsers and assistive technologies handle this inconsistently: some read all labels, some only the first, and some only the last. Users may hear an incomplete or confusing name for the field.

This often happens when a hint or error message is marked up as a second `<label>`, or when a design repeats the label for small screens.

The automated check counts the labels pointing to a field. It cannot tell which one carries the real name, or whether the extra text is a hint that belongs elsewhere; decide that from the content.

## Who it affects

- Screen reader users, who may hear only part of the label, or hear a hint where they expect the field's name.
- Voice control users, who may not know which label text to say to reach the field.
- People with cognitive disabilities, who benefit from one clear, consistent label per field.

## How to fix it

1. Keep one `<label>` per field that contains the field's name.
2. Turn hint text, format examples and error messages into ordinary elements, such as a `<span>` or `<p>`, and connect them with `aria-describedby` on the field.
3. If a label really needs to combine several pieces of visible text, use `aria-labelledby` with a list of `id` values instead of extra `<label>` elements.
4. Do not combine a wrapping `<label>` with a separate `<label for>` for the same field.
5. If a duplicate label exists for another screen size, show or hide one element with CSS rather than having two.

## Examples

```html incorrect
<label for="dob">Date of birth</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">Use the format DD/MM/YYYY</label>
```

```html correct
<label for="dob">Date of birth</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">Use the format DD/MM/YYYY</p>
```
