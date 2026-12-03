---
title: Name elements that are marked as images
criteria: 1.1.1
---

## What it means

An element has `role="img"` but no text alternative: it has no `aria-label`, no `aria-labelledby` and no `title`. The role tells assistive technology to treat the element and everything inside it as a single picture, so any text or child elements inside are hidden. Without a name, a screen reader announces "image" and nothing more.

This often happens with icons drawn in CSS, background images, star ratings, emoji and groups of shapes that together make up one picture.

## Who it affects

- Blind and low-vision people who use a screen reader or braille display.
- Voice control users, who need a name to refer to the image.
- People who use tools that read page content aloud.

## How to fix it

1. Add `aria-label` with a short description of what the image tells the user, such as "Rated 4 out of 5".
2. If visible text on the page already describes it, use `aria-labelledby` with that text's `id`.
3. If the element is decorative, remove `role="img"` and hide it with `aria-hidden="true"` instead of giving it an empty name.
4. If the element is a real picture, consider using an `<img>` element with `alt` instead of a role.
5. Avoid relying on `title` alone: it is not shown to keyboard or touch users and some screen readers ignore it.

The check can tell whether a name exists. It cannot tell whether the name says what a sighted user would learn from the picture; a person must check that.

## Examples

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="Rated 4 out of 5"></div>
<span role="img" aria-label="Celebration">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
