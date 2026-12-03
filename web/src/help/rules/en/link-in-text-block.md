---
title: Make links in text stand out by more than color
criteria: 1.4.1
---

## What it means

A link sits inside a paragraph or other block of text, and the only thing that sets it apart from the surrounding words is its color. It has no underline, no bold weight, no border or other visual cue. People who cannot tell the two colors apart see a normal sentence and have no way of knowing that part of it is clickable.

Color alone can work only if the contrast between the link color and the body text color is at least 3:1, and the link then gets a non-color cue, such as an underline, when it is hovered or focused. Most link colors chosen to look subtle do not reach that contrast.

The check compares the colors and looks for common visual cues. It cannot always see every styling technique, such as background images or pseudo-elements, so a person may need to confirm whether a flagged link is really hard to spot.

## Who it affects

- People with color vision deficiencies, who may not see the difference in hue.
- People with low vision, or anyone reading on a dim or glare-affected screen.
- Older users, whose perception of contrast is often reduced.
- People with cognitive disabilities, who benefit from clear, familiar link styles.

## How to fix it

1. Underline links that appear within running text. This is the simplest and most widely understood cue.
2. If the design must avoid underlines, use another visible difference that does not depend on color, such as bold weight together with a 3:1 contrast against the body text, plus an underline or outline on hover and focus.
3. Do not remove the underline with `text-decoration: none` without putting another cue in its place.
4. Check visited link colors as well; they need the same treatment.
5. Links that stand on their own, such as navigation menus or buttons, are not covered by this rule, since their position already shows they are interactive.

## Examples

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
