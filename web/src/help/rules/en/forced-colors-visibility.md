---
title: Keep control edges and icons visible with forced colours
criteria: 1.4.11
---

## What it means

With forced colours, such as a high contrast theme in Windows, the browser replaces the page's colours with a small set the person has chosen. Background colours take the theme's background colour, and background gradients and box shadows are removed. A button or a field whose shape was shown only by one of them loses its edge, and people can no longer see where it is. An icon drawn as a coloured shape can turn into a flat block of one colour, or disappear.

This check runs only when the project turns on the forced colours mode. During the scan a real browser switches on `forced-colors: active`. The check reports controls, such as buttons, form fields and elements with `role="button"`, that have no border and whose shape was shown only by a background colour, a gradient or a box shadow. It also reports small pictures without text, such as SVG, CSS mask and background icons up to 96 pixels, that become a single flat colour. A typical case is an icon drawn with `mask-image` and `background-color`.

Every result is left for review: the check sees that the edge or the picture changed, not whether people can still use the control. In the same mode, the scanner also compares each focusable element with and without focus, and reports focus that can no longer be seen under the keyboard rule `keyboard-focus-visible`, also for review.

## Who it affects

- People with low vision who use a high contrast theme to read the screen.
- People with light sensitivity or migraine who use dark forced colours.
- People with reading difficulties who choose their own colours to reduce strain.

## How to fix it

1. Give buttons and fields a transparent border, such as `border: 1px solid transparent`. Forced colours make it visible.
2. Draw SVG icons with `currentColor`, so they take the text colour the person chose.
3. For icons drawn with a CSS mask, set `background-color: CanvasText` or `ButtonText` inside `@media (forced-colors: active)`, or use `forced-color-adjust` with care.
4. Do not rely on `box-shadow` for focus or for the edge of a control; use `outline`, which forced colours keep.
5. Turn on a high contrast theme yourself and check that every control and icon can still be seen.

## Examples

```css incorrect
.button {
  border: none;
  background: #1a4fd6;
  box-shadow: 0 0 0 2px #0b2e8a;
}

.button:focus-visible {
  box-shadow: 0 0 0 3px #f5b400;
}
```

```css correct
.button {
  border: 1px solid transparent;
  background: #1a4fd6;
}

.button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```css incorrect
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}
```

```css correct
.icon-search {
  mask-image: url(/icons/search.svg);
  background-color: #1a4fd6;
}

@media (forced-colors: active) {
  .icon-search {
    background-color: ButtonText;
  }
}
```
