---
title: Give every frame a name that describes its content
criteria: 4.1.2
---

## What it means

An `<iframe>` or `<frame>` has no accessible name. It has no `title` attribute, or the `title` is empty, and there is no `aria-label` or `aria-labelledby` either. When a screen reader reaches the frame, it can only announce "frame" or read out the address of the embedded page, which is rarely helpful.

Frames often hold important content: videos, maps, payment forms, chat windows, advertising. A name lets people decide whether to enter the frame or skip past it, and lets them find it again in a list of the page's frames.

The check can tell whether a name exists. It cannot tell whether the name is meaningful; a `title` of "iframe" or "frame1" passes the check but helps nobody, so a person should read the names.

## Who it affects

- Screen reader users, who hear the frame's name when they reach it or when they list the frames on a page.
- Voice control users, who need a name to say when they want to move to the frame.
- People using braille displays, where an unnamed frame shows up as a bare role.

## How to fix it

1. Add a `title` attribute to every `<iframe>` and `<frame>`.
2. Describe what the frame contains or does, in a few words: "Store location map", "Card payment form", "Product demo video".
3. Avoid generic words such as "iframe", "embed" or "content" on their own.
4. If the frame is decorative or purely technical (for example a hidden tracking frame), hide it from everyone with `hidden` or `display: none` and give it no focusable content, rather than leaving it unnamed.
5. If a visible heading already describes the embed, you can point to it with `aria-labelledby` instead of repeating the text in `title`.
6. Make the name unique if there are several frames on the page.

## Examples

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Map showing our shop on Harbor Street"></iframe>
```
