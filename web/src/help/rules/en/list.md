---
title: Put only list items directly inside lists
criteria: 1.3.1
---

## What it means

A `<ul>` or `<ol>` element has a direct child that is not an `<li>`. Lists may only contain `<li>` elements, plus the non-rendered `<script>` and `<template>` elements. Anything else, such as a `<div>`, a `<p>`, plain text, or an `<li>` whose role has been changed with ARIA, breaks the structure.

Screen readers announce a list with its number of items ("list, 5 items") and let people move from item to item. When the structure is broken, the count can be wrong, some content may be skipped or read outside the list, and moving between items stops working as expected.

The check looks at the markup only. It cannot tell whether the content should be a list in the first place, so a person should confirm that the list structure matches what is shown.

## Who it affects

- Screen reader users, who rely on list announcements and item counts to understand groups of related content.
- Braille display users, for whom the list structure shapes how content is presented.
- People who use reader modes or custom style sheets, which depend on correct markup.

## How to fix it

1. Make sure every direct child of `<ul>` and `<ol>` is an `<li>`.
2. Move wrapping elements such as `<div>` inside the `<li>` instead of around it.
3. If a heading or note belongs to the list as a whole, place it before the list, not inside it.
4. Do not change the role of an `<li>` or the list itself with `role="presentation"` or another role unless you remove the list meaning on purpose.
5. If a framework inserts wrapper elements around each item, configure it to render the `<li>` directly or apply the wrapper inside the item.
6. If the content is not really a list, use other elements instead of forcing it into one.

## Examples

```html incorrect
<ul>
  <h3>Opening hours</h3>
  <div><li>Monday to Friday: 9:00 to 18:00</li></div>
  <li>Saturday: 10:00 to 14:00</li>
</ul>
```

```html correct
<h3>Opening hours</h3>
<ul>
  <li>Monday to Friday: 9:00 to 18:00</li>
  <li>Saturday: 10:00 to 14:00</li>
</ul>
```
