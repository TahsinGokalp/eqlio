---
title: Give every progress bar a name
criteria: 1.1.1
---

## What it means

An element with `role="progressbar"` has no accessible name. A progress bar shows how far along a task is, such as an upload, an installation or a multi-step form. Sighted users understand it from its position and any text near it. Assistive technology can report the value, but without a name a screen reader only says "progress bar, 45 percent", and the user does not know which task it belongs to.

This matters most when several things are loading at once, or when the progress bar appears after an action and the user needs to know it is related to what they just did.

The check finds progress bars with no name. It cannot tell whether the name describes the task clearly, or whether the value is updated as the task moves forward.

## Who it affects

- Screen reader users, who hear a percentage with no context.
- Braille display users, who see the same unlabeled value.
- People with cognitive disabilities who rely on clear labels to understand what is happening on the page.

## How to fix it

1. If there is visible text describing the task, give it an `id` and reference it with `aria-labelledby` on the progress bar.
2. If there is no visible text, add an `aria-label` such as "Uploading report.pdf".
3. Consider the native `<progress>` element, labelled with a `<label for>`.
4. Keep `aria-valuenow` updated as the task advances. If the progress cannot be measured, leave out `aria-valuenow` so the bar is reported as indeterminate.
5. Use `aria-valuetext` when a plain number is not clear, for example "Step 2 of 4".
6. When the task finishes, tell the user, for example with a status message, rather than leaving the bar to disappear silently.

## Examples

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="Uploading report.pdf">
  <div class="bar" style="width: 45%"></div>
</div>
```
