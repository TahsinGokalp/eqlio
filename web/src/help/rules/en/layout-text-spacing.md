---
title: Keep text readable with wider spacing
criteria: 1.4.12
---

## What it means

Some people read more easily with more space between lines, paragraphs, letters and words, and set it with a browser extension or their own style sheet. The page must not lose content when they do: no text may be cut off, and no text may run over other text.

During the scan a real browser applies the spacing the success criterion names to every element: line height 1.5 times the font size, space after paragraphs 2 times the font size, letter spacing 0.12 times and word spacing 0.16 times. The check compares the text before and after. It reports a failure for each box with hidden overflow that now cuts off text it showed in full before, usually a box with a fixed height or width.

Text shortened with an ellipsis or a line clamp, and text that now runs over other text, are left for review: the full text may be available elsewhere, or the overlap may be meant. The check looks at the page as it loads; check menus, dialogs and tooltips by hand.

## Who it affects

- People with dyslexia or low vision who need more space to read.
- People who use their own style sheets or reading tools.

## How to fix it

1. Do not give boxes that hold text a fixed `height`; use `min-height` or let them grow.
2. Avoid `overflow: hidden` on boxes with text, unless the text is shown in full some other way.
3. Size buttons, tabs and labels with padding rather than fixed widths and heights.
4. Leave room for longer lines in navigation and cards, for example by letting items wrap.
5. Test with a text spacing bookmarklet or extension and check that all text stays visible.

## Examples

```css incorrect
.card-title {
  height: 2.4em;
  overflow: hidden;
}
```

```css correct
.card-title {
  min-height: 2.4em;
}
```
