---
title: Keep the focused element out from behind fixed content
criteria: 2.4.11
---

## What it means

When an element receives keyboard focus, at least part of it must stay visible. Sticky headers, cookie banners, chat buttons and other fixed or sticky elements often stay on screen while the page scrolls, and can cover the element that has just received focus.

During the scan a real browser presses Tab through the page. The check reports a failure when the focused element is entirely covered by a fixed or sticky element that has a background of its own. It reports an element for review when the covering element has no background, because the focused element may still show through it. Elements that are only partly covered are not reported.

The check looks at the page as it was loaded. Banners that appear later, or menus that open over the content, may cover the focus in other situations, so press Tab through the page yourself as well.

## Who it affects

- Keyboard users, who lose track of where they are when the focused element disappears behind a banner.
- People with low vision who use zoom, for whom fixed elements take up a larger part of the screen.
- People with attention or memory difficulties, who need to see what they are about to activate.

## How to fix it

1. Add `scroll-padding-top` to the scrolling container (often `html`) with the height of a sticky header, so that focused elements are scrolled into view below it.
2. Use `scroll-margin` on elements that need extra space, for example in front of a sticky footer.
3. Place cookie and other banners so that they do not cover the content, for example at the top of the page in the normal flow.
4. Let people close banners and chat windows, and do not reopen them on every page.
5. Press Tab through the page, including at high zoom, and check that the focused element can always be seen.

## Examples

```css incorrect
.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```

```css correct
html {
  scroll-padding-top: 96px;
}

.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```
