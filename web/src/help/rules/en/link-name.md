---
title: Give every link text that says where it goes
criteria: 2.4.4, 4.1.2
---

## What it means

A link has no accessible name. It may contain only an image with no `alt` text, an icon font or SVG with no label, or nothing at all. A screen reader then announces "link" and possibly the address, and the user has no way to know where it leads.

Links are one of the main ways people move around a site. Screen reader users often pull up a list of all links on a page and pick one from it, so each link name needs to make sense, ideally even out of context.

The check can find links with no name at all. It cannot judge whether a name like "Click here" or "More" is clear enough; those pass the check but should be reviewed by a person, especially when several links on the page share the same vague text.

## Who it affects

- Screen reader users, who hear nothing useful when the link is reached.
- Voice control users, who need a name to say in order to follow the link.
- Keyboard users with low vision, who may zoom in and see only part of the context around a link.
- People with cognitive disabilities, who benefit from link text that clearly states the destination.

## How to fix it

1. Put descriptive text inside the `<a>` element: "Download the 2024 annual report" rather than "Download".
2. For an image link, give the `<img>` an `alt` that describes the destination or action.
3. For an icon link, add visually hidden text inside the link, or an `aria-label` on the `<a>`, and hide the icon itself with `aria-hidden="true"`.
4. Avoid several links with the same text pointing to different places. Make each one specific, or add context that is part of the name.
5. Remove empty `<a>` elements that are left over from templates or anchors.
6. Make sure the link has an `href`; an `<a>` without one is not a link at all.

## Examples

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="Your account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Lakeside Library home"></a>
```
