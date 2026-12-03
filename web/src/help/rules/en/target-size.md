---
title: Make click and touch targets big enough or well spaced
criteria: 2.5.8
---

## What it means

A link, button or other control is smaller than 24 by 24 CSS pixels, and it sits so close to another control that there is not enough room around it. Small targets packed together are easy to miss, and a slip of the finger or pointer activates the wrong one.

A small target is acceptable if it has enough space: imagine a circle 24 pixels across centered on it, and that circle must not touch another target or another small target's circle. There are also exceptions, for example links inside a sentence of text, controls whose size is set by the browser and not by the page, and cases where another control on the page does the same thing at a sufficient size.

## Who it affects

- People with tremors, limited dexterity or other motor disabilities.
- People using touch screens, especially with larger fingers or on the move.
- People with low vision who zoom in and use a pointer with less precision.
- Older people and anyone using a device with a less precise pointer.

## How to fix it

1. Give the control a size of at least 24 by 24 CSS pixels, using `min-width`, `min-height` or padding; for main actions, aim larger.
2. If a small visual icon is needed, keep the icon small but enlarge the clickable area around it with padding.
3. Otherwise add enough space between neighboring targets so their 24-pixel circles do not overlap.
4. Check whether an exception applies, such as a link inside running text; if so, the target can stay as it is.

The check measures the size and spacing of targets as they are drawn. It cannot always judge the exceptions, and targets that overlap other content may need a manual look.

## Examples

```html incorrect
<button type="button" aria-label="Previous" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Next" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Previous" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Next" style="min-width: 24px; min-height: 24px">›</button>
```
