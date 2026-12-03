---
title: Let users override text spacing set in inline styles
criteria: 1.4.12
---

## What it means

An element sets `line-height`, `letter-spacing` or `word-spacing` in its `style` attribute and marks it `!important`. Inline styles marked important beat almost any user stylesheet, browser extension or reading tool, so people who need wider spacing to read comfortably cannot change it on this text.

WCAG expects that people can increase line height to 1.5 times the font size, paragraph spacing to 2 times, letter spacing to 0.12 times and word spacing to 0.16 times without losing content or function. That is only possible if the page does not lock the values in place.

The automated check only looks at inline `style` attributes. It cannot see `!important` rules in your stylesheets, and it does not test whether text overlaps or is cut off once spacing grows. Try a text spacing bookmarklet or user stylesheet to check the whole page.

## Who it affects

- People with dyslexia, who often read more easily with extra space between letters, words and lines.
- People with low vision, who may combine larger spacing with zoom.
- People with cognitive disabilities, who benefit from less crowded text.

## How to fix it

1. Remove `!important` from inline `line-height`, `letter-spacing` and `word-spacing` declarations.
2. Better still, move the spacing into your stylesheet, where it is easier to manage and override.
3. Avoid fixed heights on containers that hold text, so lines can wrap and the box can grow when spacing increases.
4. Avoid `overflow: hidden` on text boxes unless you are sure the content still fits with larger spacing.
5. Test with the spacing values above applied and check that no text is clipped, overlapped or hidden.

## Examples

```html incorrect
<p style="line-height: 1.2 !important; letter-spacing: 0 !important;">
  Delivery takes three to five working days.
</p>
```

```html correct
<p style="line-height: 1.5; letter-spacing: 0.01em;">
  Delivery takes three to five working days.
</p>
```
