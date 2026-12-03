---
title: Use only valid ARIA role values
criteria: 4.1.2
---

## What it means

An element has a `role` attribute whose value is not a real, usable ARIA role. This can be a typo (`navgation`), a made-up value (`nav`, `card`, `tooltip-trigger`), or an abstract role. Abstract roles such as `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` and `composite` exist only to organize the specification; authors must not put them on elements.

Browsers ignore role values they do not recognize. If none of the values in the attribute is valid, the element falls back to its native role, or to no meaningful role at all for a `<div>` or `<span>`. The author probably wanted a landmark, a widget or a different structure, and users of assistive technology never get it.

The check confirms that each role value is a valid, non-abstract role. It cannot tell whether the role you choose is the right one for the element, so that still needs judgment.

## Who it affects

- Screen reader users, who lose landmarks for navigation or hear controls without the intended role.
- Braille display users, who get the same missing information.
- Voice control users, whose commands depend on knowing what kind of control an element is.

## How to fix it

1. Check the spelling against the list of roles in the ARIA specification. Role values are lowercase.
2. Replace made-up or abstract values with the concrete role you need, such as `navigation`, `button` or `tabpanel`.
3. Better still, use the native element that already has the role: `<nav>`, `<button>`, `<main>`, `<header>` and so on.
4. If the value was only a styling or scripting hook, move it into a class or data attribute.
5. If you list several roles as fallbacks, make sure at least the first one is valid and widely supported.

## Examples

```html incorrect
<div role="nav">
  <a href="/">Home</a>
  <a href="/blog">Blog</a>
</div>
<div role="input" contenteditable="true" aria-label="Comment"></div>
```

```html correct
<nav>
  <a href="/">Home</a>
  <a href="/blog">Blog</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Comment"></div>
```
