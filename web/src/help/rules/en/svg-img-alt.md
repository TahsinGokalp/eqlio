---
title: Give SVG images a text alternative
criteria: 1.1.1
---

## What it means

An `<svg>` element has `role="img"` (or a similar image role) but no text alternative. It has no `<title>` child, no `aria-label` and no `aria-labelledby`. The role tells assistive technology to treat the drawing as one picture, so a screen reader announces "image" with nothing to say what it shows.

Inline SVG is used for logos, icons, charts and illustrations. If the drawing carries meaning, that meaning has to be available as text.

## Who it affects

- Blind and low-vision people who use a screen reader or braille display.
- Voice control users, when the SVG is the only content of a link or button.
- People using tools that read page content aloud.

## How to fix it

1. Add a `<title>` as the first child of the `<svg>` with a short description, or add `aria-label` to the `<svg>`.
2. If a visible caption already describes it, point `aria-labelledby` at the caption's `id`.
3. For a chart or diagram, keep the name short and give the full details in nearby text or a table.
4. If the SVG is decorative or repeats visible text next to it, remove `role="img"` and add `aria-hidden="true"` instead.
5. Inside a link or button, the name should describe the action, such as "Search", not the shape, such as "Magnifying glass".

The check can tell that a name is present. It cannot tell whether the name matches the picture; a person must judge that.

## Examples

```html incorrect
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <path d="M12 2 2 22h20z"></path>
</svg>
```

```html correct
<svg role="img" viewBox="0 0 24 24" width="24" height="24">
  <title>Warning</title>
  <path d="M12 2 2 22h20z"></path>
</svg>
<svg aria-hidden="true" viewBox="0 0 24 24" width="24" height="24">
  <path d="M4 12h16"></path>
</svg>
```
