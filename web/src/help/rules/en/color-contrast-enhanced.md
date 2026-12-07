---
title: Give text a stronger contrast with its background
criteria: 1.4.6
---

## What it means

The colour of this text and the colour behind it are not far enough apart for level AAA. Level AA asks for a contrast ratio of at least 4.5:1 for normal text and 3:1 for large text; level AAA asks for at least 7:1 for normal text and 4.5:1 for large text. Large text is 24 CSS pixels or more, or about 18.7 pixels or more when bold.

Text that meets AA but not AAA is readable for many people, but harder to read for people whose contrast sensitivity is lower, for example many people with low vision.

The automated check finds the ratio from the computed colours. It cannot always tell the background: text on images, gradients, semi-transparent layers or pseudo-elements may be reported as needing review rather than as a pass or a failure. Check those by eye with a colour picker. Disabled controls, logos and purely decorative text are exempt.

This is a level AAA criterion. WCAG does not recommend requiring AAA as a general policy for entire sites, and findings of this rule do not change the score.

## Who it affects

- People with low vision, who need strong contrast to tell letters apart.
- People with colour vision deficiencies, who see some colour pairs as closer than others do.
- Older people, whose contrast sensitivity often declines with age.
- Anyone reading in bright light or on a dim or low-quality screen.

## How to fix it

1. Find the colour of the text and the real background colour behind it, including any layer on top.
2. Darken the text or lighten the background (or the opposite in dark themes) until the ratio reaches 7:1, or 4.5:1 for large text.
3. Check every state: hover, focus, visited links, placeholders and error messages count too when they contain text.
4. For text on images, add a solid or semi-transparent backing behind the text.
5. Update the colour variables of your design system so the fix applies everywhere at once.

## Examples

```html incorrect
<p style="color: #767676; background: #ffffff;">Free returns within 30 days.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">Free returns within 30 days.</p>
```
