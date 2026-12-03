---
title: Place list items inside a list
criteria: 1.3.1
---

## What it means

An `<li>` element is not inside a `<ul>`, `<ol>` or `<menu>` element (or an element with `role="list"`). A list item only has meaning as part of a list. On its own, browsers may still draw a bullet, but assistive technology does not know which list it belongs to, how many items there are, or where the list starts and ends.

This often happens when list items are split across components, when a wrapper `<div>` replaces the list element, or when the parent list's role is changed with ARIA, for example `<ul role="navigation">`.

The check confirms the parent element. It cannot tell whether a set of items is grouped the way the visual design suggests, so a person should look at how the items are presented.

## Who it affects

- Screen reader users, who would otherwise hear "list, 4 items" and be able to move from item to item.
- Braille display users, whose output relies on the list structure.
- People using reader modes or their own style sheets, which rely on correct markup to lay out content.

## How to fix it

1. Wrap the `<li>` elements in a `<ul>` (for unordered items) or an `<ol>` (when the order matters).
2. If a component renders individual `<li>` elements, make sure the parent component renders the list element around them.
3. Do not override the role of the parent list. If you need a navigation landmark, wrap the list in a `<nav>` element instead of giving the list `role="navigation"`.
4. If the item is not part of a list at all, replace the `<li>` with a more fitting element, such as a `<p>` or `<div>`.
5. If removing list bullets with CSS, keep the list markup; some browsers drop list semantics when `list-style: none` is set, so adding `role="list"` to the `<ul>` can help.

## Examples

```html incorrect
<div class="menu">
  <li><a href="/">Home</a></li>
  <li><a href="/contact">Contact</a></li>
</div>
```

```html correct
<nav aria-label="Main">
  <ul class="menu">
    <li><a href="/">Home</a></li>
    <li><a href="/contact">Contact</a></li>
  </ul>
</nav>
```
