---
title: Give embedded objects a text alternative
criteria: 1.1.1
---

## What it means

An `<object>` element has no text alternative. It has no `aria-label`, `aria-labelledby` or `title`, and no readable fallback content between its tags. A screen reader can only say that something is embedded, not what it is.

`<object>` is used to embed things like PDFs, images, SVG files or older plugin content. Whatever it shows, people who cannot see it, or whose browser cannot display it, need to know what it contains and how else to get at it.

## Who it affects

- Blind and low-vision people who use a screen reader or braille display.
- People whose browser or device cannot display the embedded content.
- Voice control users, who need a name to refer to the content.

## How to fix it

1. Give the `<object>` a short name with `aria-label`, or point `aria-labelledby` at a visible heading or caption.
2. Put fallback content between the opening and closing tags, such as a sentence that describes the content and a link to download it. Browsers show this when they cannot display the object.
3. For an embedded document, link to it directly as well, so people can open it in a tool that suits them.
4. If the object is purely decorative, give it `role="presentation"` or `role="none"` so it is ignored; this is rare.
5. Where possible, use a more suitable element instead: `<img>` with `alt` for images, `<video>` for video.

The check can tell that a name or fallback text exists. A person has to judge whether it really describes the content.

## Examples

```html incorrect
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"></object>
```

```html correct
<object data="/reports/annual-2025.pdf" type="application/pdf" width="600" height="800"
        aria-label="Annual report 2025">
  <p>Your browser cannot show this PDF.
    <a href="/reports/annual-2025.pdf">Download the annual report 2025 (PDF, 2 MB)</a>.</p>
</object>
```
