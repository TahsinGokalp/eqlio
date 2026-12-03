---
title: Point table headers attributes at header cells in the same table
criteria: 1.3.1
---

## What it means

A table cell has a `headers` attribute, but one or more of the `id` values in it do not match a cell in the same table. The `id` may be misspelled, belong to a cell in another table, be missing altogether, or point back at the cell itself.

The `headers` attribute lists the header cells that describe a data cell, so a screen reader can announce them as the user moves through the table. When the link is broken, the user hears the wrong headers or none, and loses track of what a value means.

## Who it affects

- Screen reader users, who rely on announced headers to understand each value.
- Braille display users, who read one cell at a time.
- People using tools that turn tables into other formats, such as reading modes.

## How to fix it

1. For each `id` in the `headers` attribute, check that a header cell with that exact `id` exists in the same table. Values are case sensitive and separated by spaces.
2. Fix misspelled values and remove ones that no longer exist.
3. Make sure a cell does not list its own `id`.
4. Give each header cell a unique `id`, and use `<th>` for those cells.
5. For a simple table with one row of column headers and maybe one column of row headers, you can usually remove `headers` and rely on `<th>` with `scope` instead.

The check confirms that the references resolve. It cannot tell whether the chosen headers are the right ones for each cell, so read the table with a screen reader or check the mapping by hand.

## Examples

```html incorrect
<table>
  <tr><th id="item">Item</th><th id="price">Price</th></tr>
  <tr><td headers="itme">Tea</td><td headers="cost">3.50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Item</th><th id="price">Price</th></tr>
  <tr><td headers="item">Tea</td><td headers="price">3.50</td></tr>
</table>
```
