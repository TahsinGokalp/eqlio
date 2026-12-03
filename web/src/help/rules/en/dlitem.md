---
title: Place terms and descriptions inside a definition list
criteria: 1.3.1
---

## What it means

A `<dt>` or `<dd>` element is not inside a `<dl>`. These elements only have meaning as parts of a description list: `<dt>` names a term and `<dd>` gives its description or value. Outside a `<dl>` they are invalid, and browsers do not expose them as list items, so the link between each term and its description is lost.

A `<div>` that wraps a term and its description is allowed, but only when that `<div>` is itself a direct child of a `<dl>`. This problem often appears when a component outputs `<dt>` and `<dd>` pairs and the surrounding `<dl>` is missing or replaced by another element.

The automated check finds the misplaced elements. It cannot decide whether you meant a description list or something else; that is a judgement about the content.

## Who it affects

- Screen reader users, who no longer hear that the content is a list, how many items it has, or which value goes with which term.
- Braille display users, who lose the same structure.
- People using tools that restyle or simplify pages, which depend on valid markup.

## How to fix it

1. Wrap the `<dt>` and `<dd>` elements in a `<dl>`.
2. If you use a `<div>` to group a pair for styling, make sure that `<div>` sits directly inside the `<dl>` and holds only `<dt>` and `<dd>` elements.
3. Check templates and components that output pairs separately, and add the `<dl>` in the parent that renders them.
4. If the content is not really a set of terms and descriptions, replace `<dt>` and `<dd>` with headings and paragraphs, or a plain list.

## Examples

```html incorrect
<div class="specs">
  <dt>Weight</dt>
  <dd>1.2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Weight</dt>
  <dd>1.2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Color</dt><dd>Forest green</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Color</dt><dd>Forest green</dd></div>
</dl>
```
