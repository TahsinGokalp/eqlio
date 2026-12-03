---
title: Let people zoom the page
criteria: 1.4.4
---

## What it means

The page's `<meta name="viewport">` element stops people from zooming in. It either sets `user-scalable=no` (or `0`), or sets `maximum-scale` so low that the page cannot be enlarged to twice its size.

On phones and tablets, pinch zoom is often the only way to make small text readable. When a page turns it off, people who need larger text have no way to get it. Some mobile browsers now ignore these settings, but many apps and embedded browsers still honor them, so the page should not rely on that.

## Who it affects

- People with low vision who enlarge text to read it.
- Older people and anyone reading on a small screen in poor light.
- People with reading or cognitive disabilities who find larger text easier to follow.
- People who zoom in to see small details in images, maps or charts.

## How to fix it

1. Remove `user-scalable=no` or `user-scalable=0` from the `content` attribute.
2. Remove `maximum-scale`, or set it to at least `2` (a value of `5` or more is better, so people can zoom well beyond double size).
3. Keep `width=device-width, initial-scale=1`, which is what most responsive pages need.
4. Check that the layout still works when zoomed: text should reflow and not be cut off or overlap.
5. If zooming was disabled to stop a layout from jumping, for example when a form field gets focus, fix the cause instead, such as giving form fields a font size of at least 16px.

The check reads the viewport settings only. It cannot tell whether the page still works well at 200% zoom, so test that yourself.

## Examples

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
