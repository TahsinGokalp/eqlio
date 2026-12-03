---
title: Make text stand out clearly from its background
criteria: 1.4.3
---

## What it means

The color of this text and the color behind it are too close together. WCAG measures the difference as a contrast ratio, from 1:1 (no difference) to 21:1 (black on white). Normal text needs at least 4.5:1. Large text needs at least 3:1; large means 24 CSS pixels or more, or about 18.7 pixels or more when bold.

Text below these ratios is hard or impossible to read for many people, especially on a phone in sunlight or on a poor screen.

The automated check calculates the ratio from the computed colors. It cannot always work out the background: text over images, gradients, semi-transparent layers or pseudo-elements may be reported as needing review rather than as a clear pass or fail. Check those by eye with a color picker. Disabled controls, logos and purely decorative text are exempt.

## Who it affects

- People with low vision, who need strong contrast to tell letters apart.
- People with color vision deficiencies, for whom some color pairs look much closer than they do to others.
- Older people, whose contrast sensitivity often declines with age.
- Anyone reading in bright light or on a dim or low-quality screen.

## How to fix it

1. Find the text color and the actual background color behind it, including any overlay.
2. Darken the text or lighten the background (or the reverse in dark themes) until the ratio reaches 4.5:1, or 3:1 for large text.
3. Check every state: hover, focus, visited links, placeholders and error messages all count when they contain text.
4. For text on images, add a solid or semi-opaque backdrop behind the text, rather than relying on a part of the photo that happens to be dark.
5. Update the color tokens in your design system, so the fix applies everywhere at once.
6. Aim a little above the minimum; rounding and anti-aliasing can make thin fonts look lighter than the numbers suggest.

## Examples

```html incorrect
<p style="color: #999999; background: #ffffff;">Free returns within 30 days.</p>
<button style="color: #ffffff; background: #7fb2f0;">Continue</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">Free returns within 30 days.</p>
<button style="color: #ffffff; background: #1f5fae;">Continue</button>
```
