---
title: Keep text whole when the page is zoomed to 200 %
criteria: 1.4.4
---

## What it means

People with low vision zoom pages to make the text larger. At 200 % zoom all text must still be there: none of it may be cut off, hidden behind other content or run over other text.

During the scan a real browser lays the page out as at 200 % zoom, with the viewport half as wide and half as high in CSS pixels, as a browser does. The check compares the text before and after. It reports a failure for each box with hidden overflow that now cuts off text it showed in full before, usually a box with a fixed height or width that no longer holds its text.

Text shortened with an ellipsis or a line clamp, and text that now runs over other text, are left for review. When the scan's first screen size is narrower than 640 pixels, the check does not run: half of it would be narrower than the 320 pixels the reflow check already covers. The check does not test zooming only the text, which some browsers offer; try that by hand.

## Who it affects

- People with low vision who zoom the page to read it.
- Older people who prefer larger text.
- People who read on small or distant screens.

## How to fix it

1. Use relative units (`rem`, `em`, `%`) for font sizes and the boxes that hold text.
2. Do not give boxes that hold text a fixed `height` or `width` with `overflow: hidden`.
3. Let navigation and toolbars wrap or collapse into a menu at narrow widths.
4. Do not prevent zooming with `maximum-scale` or `user-scalable=no` in the viewport meta element.
5. Zoom the page to 200 % in a browser and check that all text is shown in full.

## Examples

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
