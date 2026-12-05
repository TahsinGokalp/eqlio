---
title: Let the keyboard focus leave every part of the page
criteria: 2.1.2
---

## What it means

Keyboard users must be able to move the focus into a part of the page and out of it again with the keyboard alone. A keyboard trap is a place where the focus gets stuck: Tab keeps returning to the same element, or circles within the same group of elements, and no key takes it out. Embedded players, editors and badly built dialogs are common causes.

During the scan a real browser presses Tab through the page and, when the focus stops moving on, tries Escape. The check reports a failure when Tab keeps the focus on one element, or circles within a part of the page that has no button or link, and Escape does not release it. It reports the part for review when the focus circles within a part that has buttons or links and Escape does not release it, because one of them may close it, like the close button of a dialog.

The check uses only Tab and Escape. A widget may be left in another documented way, and a person has to decide whether that way is clear to users. Check the reported parts with the keyboard.

## Who it affects

- Keyboard users, who cannot reach the rest of the page and may have to reload it or give up.
- Screen reader users, who move through the page with the keyboard.
- People who use switch devices or other keyboard-like input.

## How to fix it

1. Let Tab and Shift+Tab move the focus out of every widget, including embedded players and text editors.
2. If a widget needs Tab for itself, tell users before they enter it how to leave, and make that way work.
3. Dialogs that keep the focus inside while they are open must close with Escape and with a visible close button.
4. When a dialog closes, return the focus to the element that opened it.
5. Press Tab and Shift+Tab through the whole page and check that you can always move on.

## Examples

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Edit address</h2>
  …
  <button type="button" onclick="closeDialog()">Close</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
