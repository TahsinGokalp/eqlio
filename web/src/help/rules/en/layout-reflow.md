---
title: Let content fit a narrow screen without scrolling sideways
criteria: 1.4.10
---

## What it means

People who zoom a desktop browser to 400 % see the page in a viewport only 320 CSS pixels wide, the width of a small phone. Content must then reflow into one column that scrolls only up and down. If they have to scroll sideways to read every line, or if part of the content is cut off at the edge, the page is hard or impossible to use.

During the scan a real browser narrows the page to 320 CSS pixels. The check reports a failure for each element that goes past the side of the screen, reporting the outermost one. Data tables, code, maps, video, frames and other content that needs two dimensions may scroll sideways, as the success criterion allows, and are not reported. It also reports text that a box with hidden overflow newly cuts off at that width.

Some results are left for review: an image or a drawing wider than the screen, a part of the page that scrolls sideways in a box of its own, a box that cuts off sideways content such as a carousel, text shortened with an ellipsis, and text that newly runs over other text. They may be meant, or may need two dimensions; a person decides. The check looks at the page as it loads; menus, dialogs and other states need to be checked by hand.

## Who it affects

- People with low vision who zoom the page to read it.
- People who use a phone or a narrow browser window.
- People with reading or attention difficulties, who lose their place when they scroll back and forth for every line.

## How to fix it

1. Use flexible layouts (flexbox, grid) and relative widths instead of fixed widths in pixels.
2. Let images and media scale down with `max-width: 100%` and `height: auto`.
3. Use media queries to stack columns, toolbars and navigation at narrow widths.
4. Let long words and addresses break with `overflow-wrap: anywhere`.
5. Put wide data tables and code in a container that scrolls sideways on its own, so the rest of the page does not.
6. Zoom the page to 400 % on a desktop browser 1280 pixels wide and check that nothing needs sideways scrolling.

## Examples

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
