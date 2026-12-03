---
title: Place widget items inside the container they belong to
criteria: 1.3.1
---

## What it means

An element has a `role` that only makes sense inside a particular kind of container, but it is not inside one. For example, a `tab` must be in a `tablist`, an `option` in a `listbox` or a `group` within one, a `listitem` in a `list`, a `menuitem` in a `menu` or `menubar`, a `treeitem` in a `tree`, and a `row` in a `table`, `grid`, `treegrid` or `rowgroup`.

The item and its container work as a unit. Assistive technology uses the container to report how many items there are, where the current one sits in the set, and which keys move between them. An orphaned item may be announced without that context, with the wrong role, or not as an interactive element at all.

The check looks for the required container among the item's ancestors. It cannot tell whether the overall widget behaves the way its roles promise, so keyboard and screen reader testing is still needed.

## Who it affects

- Screen reader users, who miss positions such as "tab 2 of 4" and may not recognize the items as part of one control.
- Braille display users, for the same reason.
- Keyboard users, when the expected arrow key behavior is tied to the container.

## How to fix it

1. Wrap the items in an element with the required container role, such as `role="tablist"` around a set of tabs.
2. Check for elements in between that add their own role, such as a `<ul>` or `<li>`, and remove the role or set them to `role="none"` so the relationship is not broken.
3. If items are rendered in a separate component from their container, make sure the final markup still nests them correctly.
4. If the element is not really part of such a widget, remove its role and use plain HTML instead.
5. Give the container a name, for example with `aria-label`, when there is more than one similar widget on the page.

## Examples

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Overview</button>
  <button role="tab" aria-selected="false">Reviews</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Product details">
  <button role="tab" aria-selected="true">Overview</button>
  <button role="tab" aria-selected="false">Reviews</button>
</div>
```
