---
title: Make clickable elements reachable with the keyboard
criteria: 2.1.1
---

## What it means

Everything that can be done with a mouse must also be possible with the keyboard. A `<div>` or `<span>` that reacts to clicks looks like a button, but the browser does not let the keyboard focus reach it, so keyboard users cannot use it.

The check reports elements for review that look clickable, because they have a pointer cursor or an `onclick` attribute, but cannot receive keyboard focus and contain nothing that can. It never reports a failure: a pointer cursor alone does not prove that the element does anything, and the same action may be available another way.

Click handlers added with scripts cannot be seen from the page, so the check may miss elements. Try the page with the keyboard to find them.

## Who it affects

- Keyboard users, who cannot reach or activate the control.
- People who use switch devices or other keyboard-like input.
- Screen reader users, who are not told that the element is a control.
- Voice control users, who may not be able to name the element.

## How to fix it

1. Use a `<button>` for actions and an `<a href>` for links. They can receive focus and work with Enter and Space without extra code.
2. If you must build a custom control, give it `tabindex="0"`, a fitting `role` (such as `role="button"`) and key handling for Enter and Space.
3. Give the control a visible focus indicator and an accessible name.
4. Remove the pointer cursor from elements that do nothing when clicked.

## Examples

```html incorrect
<div class="add-to-cart" onclick="addToCart()">Add to cart</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">Add to cart</button>
```
