---
title: Make sure every table header labels some data
criteria: 1.3.1
---

## What it means

A data table has a header cell, marked with `<th>` or a header role, that does not describe any data cells. Often a column header has no cells below it, a row header has no cells next to it, or `<th>` has been used just to make text bold.

Screen readers use header cells to tell users which row and column they are in. A header with nothing to label makes the table structure confusing, and can mean the real relationship between headers and data is not marked up correctly.

## Who it affects

- Screen reader users, who navigate tables cell by cell and rely on headers.
- Braille display users, who read one cell at a time.
- People using reading modes or tools that convert tables to other formats.

## How to fix it

1. Find the header cell that was flagged and look at the row and column it belongs to.
2. If data is missing, add the cells that belong under or next to the header. Empty `<td>` cells are fine where there is no value.
3. If the header does not belong in the table, remove it.
4. If the cell is not a header but just emphasized text, change it to `<td>` and style it with CSS.
5. If the table is only used for layout, remove all `<th>` elements and give it `role="presentation"`, or better, use CSS for layout.
6. For headers that span several columns or rows, set `colspan`, `rowspan` and `scope` so the browser can work out which cells they cover.

The check can find headers with no matching data cells. A person still has to decide whether the table structure matches what the data means.

## Examples

```html incorrect
<table>
  <tr><th>Name</th><th>Role</th><th>Phone</th></tr>
  <tr><td>Ana Silva</td><td>Editor</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Name</th><th>Role</th></tr>
  <tr><td>Ana Silva</td><td>Editor</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```
