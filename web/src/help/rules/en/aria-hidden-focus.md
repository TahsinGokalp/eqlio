---
title: Keep hidden content out of the keyboard focus order
criteria: 4.1.2
---

## What it means

An element marked `aria-hidden="true"` can still receive keyboard focus, either because it is focusable itself or because it contains links, buttons, form fields or elements with a `tabindex` of zero or more. `aria-hidden` removes content from what assistive technology reports, but it does not stop the browser from moving focus there.

The result is a "ghost" stop in the tab order. A screen reader user presses Tab and lands on something that is announced with no name or role, or not at all. They cannot tell what has focus or what will happen if they press Enter.

This typically comes from off-screen menus, carousels that hide inactive slides, or duplicated content that was hidden from screen readers without also being made unfocusable.

## Who it affects

- Screen reader users, who reach focus stops that are silent or meaningless.
- Keyboard users with low vision, who may lose track of where focus has gone when it lands on hidden or off-screen content.
- Voice control users, who may not be able to target the element that has focus.

## How to fix it

1. Decide whether the content should be hidden from everyone. If it is not meant to be visible right now, hide it fully with the `hidden` attribute or `display: none`; then you do not need `aria-hidden` at all.
2. If the content stays visible but must be skipped, make everything inside it unfocusable: add `tabindex="-1"` to links and custom controls and `disabled` to form fields, or use the `inert` attribute on the container.
3. If the content is meant to be used, remove `aria-hidden` instead.
4. Remember to undo these changes when the content becomes active again, for example when a menu opens or a slide becomes current.
5. The check finds focusable content inside hidden areas; test by tabbing through the page to confirm that focus never disappears.

## Examples

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Home</a>
  <a href="/contact">Contact</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Home</a>
  <a href="/contact">Contact</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Previous slide</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Previous slide</button>
</div>
```
