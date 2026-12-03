---
title: Use unique IDs for elements referenced by labels and ARIA
criteria: 4.1.2
---

## What it means

Two or more elements on the page share the same `id`, and that `id` is used by a `<label for>` or an ARIA attribute such as `aria-labelledby`, `aria-describedby` or `aria-controls`. An `id` should identify exactly one element. When it does not, the browser picks only one of them, usually the first, and the reference may land on the wrong element.

The result is a form field that gets the wrong label, a button described by an unrelated message, or a control that points to the wrong panel. Nothing looks wrong on screen, but assistive technology tells users something different from what they see.

The automated check finds the repeated `id` values that are referenced. It cannot tell which element was meant to be the target; you need to decide that from the content.

## Who it affects

- Screen reader users, who may hear a label or description that belongs to another field.
- Voice control users, who may say the visible label and find that the name the browser has for the field is different.
- People who click a label to focus or toggle a field, when the click goes to another field.

## How to fix it

1. Search the page for each reported `id` and find every element that uses it.
2. Give each element its own `id`, and update the `for`, `aria-labelledby`, `aria-describedby` or `aria-controls` values that point to it.
3. When the same component appears more than once, generate `id` values in code (for example with a counter or a framework helper) instead of hard-coding them.
4. Check that hidden copies, such as a mobile and a desktop version of the same form, do not reuse `id` values.
5. Test the corrected fields with a screen reader to confirm each one announces the right label.

## Examples

```html incorrect
<label for="qty">Quantity of mugs</label>
<input id="qty" type="number">
<label for="qty">Quantity of plates</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Quantity of mugs</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Quantity of plates</label>
<input id="qty-plates" type="number">
```
