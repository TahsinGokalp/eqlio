---
title: Show where the keyboard focus is
criteria: 2.4.7
---

## What it means

When someone presses Tab, the element that receives focus must change visibly, so they can see where they are on the page. During the scan a real browser presses Tab through the page. For each stop it compares the element and the area around it (8 pixels on each side) with and without focus.

The check reports a failure when nothing on screen changes at all, usually because the page removes the browser's outline with `outline: none` and puts nothing in its place. It reports an element for review when the change is very small, or when focus lands on an element that is outside the screen or has no size, such as the links of a closed menu that is only moved out of view.

The check can tell that something changed, not whether the change is easy to notice. A thin, pale line may pass the check and still be hard to see. Look at the reported elements yourself, and press Tab through the page to see where the focus goes.

## Who it affects

- Keyboard users, who cannot tell which link or button they are about to activate.
- People with low vision or attention difficulties, who need a clear, strong focus indicator to keep their place.
- People who use switch devices or voice control together with the keyboard.

## How to fix it

1. Give every focusable element a visible focus style, for example with `:focus-visible`.
2. Use an outline with some offset from the element, in a colour with enough contrast against both the element and the background.
3. Never set `outline: none` or `outline: 0` without a replacement that is at least as easy to see.
4. Hide the links of closed menus and panels with `display: none`, `visibility: hidden` or the `inert` attribute, so focus does not land on something that cannot be seen.
5. Press Tab through the page and check that you can always see where the focus is.

## Examples

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Products</a>
  <a href="/contact">Contact</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Products</a>
  <a href="/contact">Contact</a>
</nav>
```
