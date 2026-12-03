---
title: Give every button an accessible name
criteria: 4.1.2
---

## What it means

A `<button>` element, or an element with `role="button"`, has no accessible name. Assistive technology announces it only as "button", so people cannot tell what it does before they press it.

This is common with icon buttons: a close "X" drawn with an SVG, a hamburger menu icon, or a button whose only content is an image without `alt` text. It also happens when the label exists but is hidden with `aria-hidden="true"` or `display: none`.

The automated check finds buttons with no name at all. It cannot judge whether a name is meaningful; "Click", "Button" or "Icon" pass the check but tell users nothing. Read the names yourself.

## Who it affects

- Screen reader users, who hear "button" with no hint of its action.
- Voice control users, who need a name to say to press the button.
- People who use the browser's list of controls to move around a page, where unnamed buttons look identical.

## How to fix it

1. Put visible text inside the button whenever you can. It helps everyone, not just assistive technology users.
2. For an icon-only button, add `aria-label` with the action ("Close", "Open menu"), or include visually hidden text, and set `aria-hidden="true"` on the decorative icon.
3. If the button contains an `<img>`, give the image an `alt` that describes the action.
4. For `<input type="button">` or `<input type="submit">`, set the `value` attribute.
5. Name the action, not the icon: "Search", not "Magnifying glass".
6. Where several buttons do similar things, make each name distinct, for example "Remove Blue Mug" instead of five "Remove" buttons.

## Examples

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Search"></button>
```
