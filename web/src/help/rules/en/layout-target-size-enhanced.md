---
title: Make controls at least 44 by 44 CSS pixels
criteria: 2.5.5
---

## What it means

Level AAA asks for click and touch targets of at least 44 by 44 CSS pixels. Unlike the level AA criterion (24 by 24 pixels), it has no spacing exception: a small control is reported even if there is space around it.

The check measures every clickable element on the page as it was loaded: links, buttons, form fields, elements with a control role, a click handler or a tab index, and elements that set a pointer cursor. It does not report links in a sentence, whose size the line of text sets. It leaves for review a form field the browser draws itself, a field with a label that can be clicked instead, and an element known as clickable only by its pointer cursor. Whether another control on the page does the same thing at a sufficient size, or whether a size is essential, needs a person to decide.

This is a level AAA criterion. WCAG does not recommend requiring AAA as a general policy for entire sites, and findings of this rule do not change the score.

## Who it affects

- People with tremors, limited dexterity or other motor disabilities.
- People who use a touch screen, a head pointer or other pointing devices.
- People with low vision who zoom in and use a pointer with less precision.
- Anyone using a device on the move.

## How to fix it

1. Give the control a size of at least 44 by 44 CSS pixels, using `min-width`, `min-height` or padding.
2. If a small visual icon is needed, keep the icon small but enlarge the clickable area around it with padding.
3. If a small control cannot grow, offer another control on the same page that does the same thing and is large enough.

## Examples

```html incorrect
<button type="button" aria-label="Close" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Close" style="min-width: 44px; min-height: 44px">×</button>
```
