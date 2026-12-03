---
title: Put the right kind of items inside composite widgets and lists
criteria: 1.3.1
---

## What it means

An element has a `role` that expects particular child roles, but its contents do not match. Some roles only make sense as containers for specific items: a `list` holds `listitem` elements, a `listbox` holds `option` elements, a `tablist` holds `tab` elements, a `menu` holds menu items, a `tree` holds `treeitem` elements, and a `table` or `grid` holds rows. Here the container is empty of the expected items, or contains elements with other roles directly inside it.

Assistive technology uses this structure to say how many items there are, which one is selected and how to move between them. When it is broken, a screen reader may announce "list, 0 items", fail to find the options at all, or the keyboard behavior users expect may not work.

The check examines the roles in the markup. It cannot tell whether items added later by script will fill the container correctly, so test the widget in each state.

## Who it affects

- Screen reader users, who lose item counts, positions and selection information.
- Braille display users, for the same reason.
- Keyboard users of assistive technology that relies on the structure to move between items.

## How to fix it

1. Look up which child roles the container's role requires, and give each item that role, such as `role="option"` inside a `listbox`.
2. Remove any element between the container and its items that adds a role of its own. A common case is an `<li>` inside `role="tablist"`: the `<li>` keeps its list item role, so mark it `role="none"` or restructure the markup.
3. Move headings, buttons and other unrelated content outside the container.
4. If the container is intentionally empty while content loads, consider adding `aria-busy="true"` and filling it before it is shown.
5. If the element does not really behave like that widget, remove the role and use plain HTML instead.

## Examples

```html incorrect
<div role="listbox" tabindex="0" aria-label="Size">
  <div>Small</div>
  <div>Medium</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Size">
  <div role="option" aria-selected="true">Small</div>
  <div role="option" aria-selected="false">Medium</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Overview</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Overview</button></li>
</ul>
```
