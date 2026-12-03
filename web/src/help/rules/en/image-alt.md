---
title: Give every image a text alternative
criteria: 1.1.1
---

## What it means

An `<img>` element has no text alternative that assistive technology can read: it has no `alt` attribute, and no `aria-label`, `aria-labelledby` or `title` either. Without one, a screen reader falls back to the file name, or skips the image and leaves a gap the user cannot see.

Every image needs a decision. If it carries information, the alternative says what that information is. If it is only decoration, an empty `alt=""` tells assistive technology to leave it out.

## Who it affects

- Blind and low-vision people who use a screen reader or braille display.
- People who browse with images turned off, or on a slow connection where images fail to load.
- Voice control users, who need a name to say when an image is a link or button.

## How to fix it

1. Add an `alt` attribute to every `<img>`.
2. For an informative image, describe its purpose in a short phrase, not its looks: "Company logo" is less useful than the company's name.
3. For an image inside a link or button with no other text, describe where the link goes or what the button does.
4. For a purely decorative image, use `alt=""` (no space between the quotes), or move it into CSS.
5. Do not start with "Image of" or "Picture of"; screen readers already announce that it is an image.
6. If a chart or diagram needs more than a sentence, keep `alt` short and give the full description in the text next to it.

## Examples

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Northwind Bakery">
<a href="/cart"><img src="/icons/cart.svg" alt="Shopping cart"></a>
<img src="/images/divider.png" alt="">
```
