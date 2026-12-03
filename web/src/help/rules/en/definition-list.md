---
title: Keep definition lists to terms and descriptions
criteria: 1.3.1
---

## What it means

A `<dl>` element contains something other than what a description list is allowed to hold. A `<dl>` is a list of name and value groups: each group has one or more `<dt>` terms followed by one or more `<dd>` descriptions. Directly inside a `<dl>` you may only have `<dt>` and `<dd>` elements, `<div>` elements that each wrap one whole group, and `<script>` or `<template>`.

When a `<p>`, `<span>`, heading or loose text sits directly in the list, or a `<dd>` comes before any `<dt>`, the structure is broken. Assistive technology may report the wrong number of items, skip content or fail to pair terms with their descriptions.

The automated check looks at the markup structure. It cannot tell whether a description list is the right choice in the first place; a person has to decide whether the content really is a set of terms and values.

## Who it affects

- Screen reader users, who rely on the list's structure to hear how many items there are and which description belongs to which term.
- Braille display users, who get the same structure in a different form.
- People using reading or reformatting tools that depend on correct markup.

## How to fix it

1. Make sure every child of the `<dl>` is a `<dt>`, a `<dd>`, a `<div>`, a `<script>` or a `<template>`.
2. Put each group in order: the `<dt>` term or terms first, then the `<dd>` description or descriptions.
3. Move headings, paragraphs and other content outside the `<dl>`, or inside a `<dd>`.
4. If you need a wrapper for styling, use a `<div>` around exactly one group, and put only `<dt>` and `<dd>` elements in it.
5. If the content is not a set of terms and values, use a plain list or paragraphs instead.

## Examples

```html incorrect
<dl>
  <h3>Shipping</h3>
  <dd>2 to 4 working days</dd>
  <dt>Delivery time</dt>
  <span>Returns: 30 days</span>
</dl>
```

```html correct
<h3>Shipping</h3>
<dl>
  <dt>Delivery time</dt>
  <dd>2 to 4 working days</dd>
  <div><dt>Returns</dt><dd>30 days</dd></div>
</dl>
```
