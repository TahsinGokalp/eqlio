---
title: Make scrollable areas reachable by keyboard
criteria: 2.1.1, 2.1.3
---

## What it means

An element on the page has its own scroll bar, because its content is larger than the box and its `overflow` is set to `auto` or `scroll`. But neither the element nor anything inside it can receive keyboard focus.

Mouse and touch users can scroll the area, but keyboard users cannot move focus into it, so the arrow keys and Page Down scroll the whole page instead. Content that is cut off can never be read. Some browsers now make such areas focusable on their own, but not all do, so the page should not rely on it.

## Who it affects

- Keyboard users, who cannot scroll the area to see the hidden content.
- People with motor disabilities who use switch devices or other keyboard-like input.
- Screen reader users, who may not know the area scrolls or what it contains.

## How to fix it

1. Add `tabindex="0"` to the scrolling element so keyboard users can focus it and scroll with the arrow keys.
2. Give it a name and a role so screen readers announce what it is, for example `role="region"` with `aria-label` or `aria-labelledby` pointing at its heading.
3. Make sure the focus outline is clearly visible on the element.
4. If the area contains links or form fields, check that focusing them also scrolls the hidden part into view; if all the content can be reached that way, no extra tab stop is needed.
5. Ask whether the inner scrolling is needed at all. Letting the content grow with the page is often simpler for everyone.

The check finds scrolling areas without a focusable element. It cannot tell whether every part of the content can be reached, so test with the keyboard.

## Examples

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Terms and conditions …</p>
  <p>More text that does not fit …</p>
</div>
```

```html correct
<h2 id="terms-heading">Terms and conditions</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Terms and conditions …</p>
  <p>More text that does not fit …</p>
</div>
```
