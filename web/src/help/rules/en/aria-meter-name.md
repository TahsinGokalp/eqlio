---
title: Give every meter a name
criteria: 1.1.1
---

## What it means

An element with `role="meter"` has no accessible name. A meter shows a measurement within a known range, such as disk usage, battery level or password strength. Visually, the bar and its color tell the story, but assistive technology can only report the number, so without a name a screen reader says something like "meter, 70 percent" with no indication of what is being measured.

When a page has more than one meter, the problem grows: the user hears several numbers and cannot tell them apart.

The check finds meters with no name at all. It cannot judge whether the name you add explains the measurement well, or whether the value itself is reported in a useful way.

## Who it affects

- Screen reader users, who hear a value without knowing what it refers to.
- Braille display users, who get the same bare number.
- People with cognitive disabilities who use reading tools to make sense of on-screen graphics.

## How to fix it

1. If the meter has a visible label, give the label an `id` and point to it with `aria-labelledby` on the meter.
2. If there is no visible label, add an `aria-label` that names the measurement, such as "Storage used".
3. Consider using the native `<meter>` element instead, labelled with a `<label for>`.
4. If the raw number is not meaningful on its own, add `aria-valuetext` with a readable version, for example "7 of 10 GB".
5. Do not use a meter for progress through a task; that is what `progressbar` is for.

## Examples

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Storage used</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 of 10 GB">
  <div class="fill" style="width: 70%"></div>
</div>
```
