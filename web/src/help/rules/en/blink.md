---
title: Remove blinking text made with the blink element
criteria: 2.2.2
---

## What it means

The page uses a `<blink>` element. It was a non-standard way to make text flash on and off, and it is not part of HTML. Modern browsers no longer animate it, but any browser or tool that still does gives users no way to stop the flashing.

WCAG asks that anything that blinks, scrolls or moves automatically for more than five seconds, alongside other content, can be paused, stopped or hidden. `<blink>` offers no such control. Even where it does not flash, it is invalid markup that adds no meaning and can confuse tools that process the page.

The automated check simply finds the element. It cannot tell whether a CSS animation or script elsewhere makes text blink in the same way; look for those by hand.

## Who it affects

- People with attention or cognitive disabilities, who find moving content distracting and may be unable to focus on the rest of the page.
- People with low vision or reading difficulties, who cannot read text that keeps disappearing.
- Screen magnifier users, who may lose their place when content changes.
- People with photosensitive conditions, for whom flashing content can be uncomfortable.

## How to fix it

1. Delete the `<blink>` element and keep its text in a suitable element such as `<strong>` or `<span>`.
2. If you need to draw attention to something, use static emphasis: bold weight, a color with enough contrast, an icon, or a heading.
3. Do not recreate the effect with a CSS animation or a script. If movement is truly needed, stop it within five seconds or provide a visible pause button.
4. Respect the `prefers-reduced-motion` setting for any animation you keep.
5. Make sure the meaning does not rely on visual emphasis alone; words such as "Important:" help everyone.

## Examples

```html incorrect
<p><blink>Sale ends tonight!</blink></p>
```

```html correct
<p><strong>Sale ends tonight!</strong></p>
```
