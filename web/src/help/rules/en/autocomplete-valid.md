---
title: Use valid autocomplete values on personal data fields
criteria: 1.3.5
---

## What it means

A form field has an `autocomplete` attribute whose value the browser does not recognize, or the value does not suit the type of field. HTML defines a fixed set of tokens such as `name`, `email`, `tel`, `street-address` and `postal-code`. When a field uses one of them correctly, browsers can fill it in from saved details, and assistive tools can add familiar icons or labels to it.

An invented value (`autocomplete="mail"`), a misspelling, tokens in the wrong order, or a token that clashes with the input type (such as `autocomplete="email"` on a checkbox) means none of this works.

The automated check can confirm that a value is valid and fits the field type. It cannot tell whether a field that collects personal data is missing `autocomplete` altogether, or whether the token describes what the field really asks for. Review both by hand.

## Who it affects

- People with motor disabilities, for whom typing is slow or tiring and autofill saves real effort.
- People with cognitive or memory disabilities, who may struggle to recall or spell details such as a postal code.
- People who use tools that add symbols or simplified labels to known field types.
- Mobile users, who benefit from fewer keystrokes.

## How to fix it

1. For each field that asks about the user, pick the token that matches its purpose: `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code` and so on.
2. Correct spelling and order. Optional parts come first: a section name (`section-…`), then `shipping` or `billing`, then `home`, `work` or `mobile` for contact fields, then the field token.
3. Make sure the token fits the input type; `tel` belongs on a text or telephone field, not a number field.
4. Use `autocomplete="off"` only when there is a real reason, such as a one-time code; it is valid, but it takes the benefit away.
5. Do not use `autocomplete` to store your own labels; use a `data-` attribute instead.

## Examples

```html incorrect
<label for="em">Email</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">Postcode</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">Email</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">Postcode</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
