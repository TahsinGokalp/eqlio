---
title: Give custom buttons, links and menu items a name
criteria: 4.1.2
---

## What it means

An element with `role="button"`, `role="link"` or `role="menuitem"` has no accessible name. These are custom controls built from elements such as `<div>` or `<span>`. Because they are not native buttons or links, they only get a name from their text content, `aria-label`, `aria-labelledby` or `title`, and here none of those gives anything usable.

A common cause is an icon-only control: the visible content is an SVG or icon font glyph, so there is no text for assistive technology to read. A screen reader then announces only "button" or "link", and the user has to guess what it does.

The check can find a control with no name. It cannot tell whether a name it does find is clear and accurate, so that still needs a human look.

## Who it affects

- Screen reader users, who hear the role with no indication of what the control does.
- Voice control users, who cannot activate a control they cannot name.
- People who use the browser's or assistive technology's list of links and buttons to move around a page.

## How to fix it

1. Where possible, replace the custom control with a native `<button>` or `<a href>`. They come with keyboard support and the correct role for free, though they still need a name.
2. If the control has visible text, make sure it is real text in the element and not hidden from assistive technology.
3. For an icon-only control, add an `aria-label` that says what it does ("Close", "Next page"), or add visually hidden text inside it.
4. If a visible label already exists elsewhere, point to it with `aria-labelledby`.
5. Mark the decorative icon itself with `aria-hidden="true"` so it does not add noise.
6. Use the action or destination as the name, not a description of the icon: "Search", not "Magnifying glass".

## Examples

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Help</span>
```
