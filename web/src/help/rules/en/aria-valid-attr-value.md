---
title: Use only allowed values in ARIA attributes
criteria: 4.1.2
---

## What it means

An ARIA attribute on this element has a value that the ARIA specification does not allow. Each ARIA attribute expects a particular kind of value: `true` or `false`, one word from a fixed list, a number, or the `id` of another element. When the value does not fit, browsers may ignore the attribute or fall back to a default, so assistive technology gets wrong or missing information.

Typical causes are a typo (`aria-expanded="ture"`), a word from the wrong list (`aria-live="on"`), or a reference to an `id` that is not on the page (`aria-controls="menu-1"` when the menu has a different `id`).

The automated check can compare a value with what the specification allows and look up referenced `id` values. It cannot tell whether a valid value matches what the control is really doing, such as `aria-expanded="false"` on a menu that is open; test that with assistive technology.

## Who it affects

- Screen reader users, who may hear the wrong state, such as a collapsed menu reported as expanded, or no state at all.
- Users of braille displays and other assistive technology that reads the same properties.
- Voice control users, when a broken reference removes the name they would say.

## How to fix it

1. Check the reported attribute against the allowed values for it. Boolean states take `true` or `false`; tokens such as `aria-live` take only listed words (`off`, `polite`, `assertive`).
2. Fix spelling and case. Values are written in lowercase.
3. For attributes that point to other elements (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`), make sure every listed `id` exists in the page. Separate several `id` values with spaces, not commas.
4. If the value is set by a script, make sure the script never writes an empty string, `undefined` or `null`.
5. Remove an ARIA attribute entirely rather than leaving it with a placeholder value.

## Examples

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="on">3 items in cart</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">3 items in cart</div>
```
