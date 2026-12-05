---
title: Make the Tab order follow the visual order
criteria: 2.4.3
---

## What it means

When someone presses Tab, the focus should move through the page in an order that matches its meaning, usually the order in which the content is read. If the focus jumps around, people lose their place and may miss parts of the page.

During the scan a real browser presses Tab through the page. The check never reports a failure, only elements for review: when the focus jumps back up the page by more than half a screen height, and when an element has a positive `tabindex`. Stops in fixed or sticky elements, such as a sticky header, are ignored for the jumps.

Not every jump is a problem: the focus may rightly go back up to a sidebar, or to the next column of a layout. A person has to decide whether the order still makes sense, so press Tab through the reported places yourself.

## Who it affects

- Keyboard users, who expect the focus to move in reading order.
- Screen magnifier users, who see only a part of the screen and lose their place when the focus jumps.
- Screen reader users, for whom the order of the code decides the order in which the page is read.
- People with attention or memory difficulties.

## How to fix it

1. Put the elements in the code in the same order as they appear on screen.
2. Do not use a positive `tabindex` (such as `tabindex="1"`). Use `tabindex="0"` or no `tabindex` at all, and change the order of the code instead.
3. Avoid CSS that changes the visual order in a way that changes the meaning, such as `order`, `flex-direction: row-reverse` or absolute positioning.
4. Press Tab through the page and check that the order makes sense.

## Examples

```html incorrect
<form>
  <label for="name">Name</label>
  <input id="name" tabindex="2">
  <label for="email">Email</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Send</button>
</form>
```

```html correct
<form>
  <label for="name">Name</label>
  <input id="name">
  <label for="email">Email</label>
  <input id="email">
  <button>Send</button>
</form>
```
