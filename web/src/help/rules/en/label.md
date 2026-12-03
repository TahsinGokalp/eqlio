---
title: Give every form field a label
criteria: 4.1.2
---

## What it means

A form field such as an `<input>`, `<select>` or `<textarea>` has no accessible name. Nothing tells assistive technology what the field is for: it is not connected to a `<label>` element, it has no `aria-label` or `aria-labelledby`, and it has no `title`. A screen reader then says only "edit text" or "combo box", and the user has to guess what to type.

Placeholder text is not a reliable substitute. It disappears as soon as the user starts typing, is often low in contrast, and is not treated as a label consistently across browsers and assistive technology.

The check can tell whether a field has a name. It cannot tell whether the name is clear or matches what the field really asks for; a person should read the labels in context.

## Who it affects

- Screen reader users, who cannot see the nearby text and depend on the field's name.
- Voice control users, who say a field's label to move to it.
- People with cognitive or memory impairments, who need the label to stay visible while they type.
- People with motor impairments, who benefit from a clickable `<label>` that makes the target larger.

## How to fix it

1. Add a visible `<label>` for each field and connect it with `for` and a matching `id`, or wrap the field inside the `<label>`.
2. Make the label text describe what to enter: "Email address", "Date of birth".
3. If a visible label truly does not fit the design, such as a single search field next to a "Search" button, use `aria-label` or point `aria-labelledby` at existing text.
4. Do not rely on `placeholder` alone. You can keep it for an example value, but add a real label as well.
5. For a group of radio buttons or checkboxes, label each option and wrap the group in a `<fieldset>` with a `<legend>`.
6. Hidden inputs (`type="hidden"`) do not need labels.

## Examples

```html incorrect
<p>Email</p>
<input type="email" name="email" placeholder="you@example.com">
```

```html correct
<label for="email">Email</label>
<input type="email" id="email" name="email" placeholder="you@example.com">
```
