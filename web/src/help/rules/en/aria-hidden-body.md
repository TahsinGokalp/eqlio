---
title: Do not hide the whole page from assistive technology
criteria: 1.3.1, 4.1.2
---

## What it means

The `<body>` element has `aria-hidden="true"`. That attribute removes an element and everything inside it from the accessibility tree, so on the body it hides the entire page. Sighted users still see and use everything, but a screen reader finds nothing to read, or behaves unpredictably as the user tabs to controls it has been told do not exist.

This often happens by accident. Dialog and menu scripts sometimes set `aria-hidden` on the background to keep screen reader users inside an open dialog, and a bug or a dialog placed inside the body's direct children can end up hiding the body itself. Sometimes the attribute is left behind after the dialog closes.

The check finds the attribute on the body at the moment the page was tested. If it only appears in certain states, test those states too.

## Who it affects

- Screen reader users, who may get a blank page or no content at all.
- Braille display users, for the same reason.
- Voice control users, whose tools may not find any links or buttons to activate.

## How to fix it

1. Remove `aria-hidden` from `<body>`. There is no correct use for it there.
2. If a script adds it, find the code (often a modal, drawer or menu library) and change it to target the content behind the dialog, not the body.
3. To keep focus and reading inside an open modal, consider the `inert` attribute on the page content outside the dialog, or a native `<dialog>` opened with `showModal()`, which handles this for you.
4. Place dialogs outside the main content wrapper, so that wrapper can be hidden or made inert without affecting the dialog.
5. Make sure whatever you add when a dialog opens is removed again when it closes.

## Examples

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Sign in">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Sign in">…</div>
</body>
```
