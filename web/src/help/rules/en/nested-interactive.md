---
title: Do not put a control inside another control
criteria: 4.1.2
---

## What it means

An interactive element, such as a button, contains another element that can receive keyboard focus, such as a link, a form field or something with `tabindex`. Some roles, including `button`, `checkbox`, `tab`, `switch` and `img`, treat their content as plain text. Assistive technology reads them as one thing, so the control inside is hidden from it.

The result is a focus stop that a screen reader announces with no name or a confusing one, or a control that cannot be reached or used at all. Clicking may also trigger both controls at once, so the outcome is hard to predict.

## Who it affects

- Screen reader users, who may hear a control without a name or not hear the inner control at all.
- Keyboard users, who meet extra or unexpected tab stops.
- Voice control users, who cannot target the inner control by name.
- People using switch devices, who must step through every focus stop.

## How to fix it

1. Find the outer control and the focusable element inside it.
2. Move the inner control out so the two sit side by side, each with its own name.
3. If the whole area should act as one control, keep one control and turn the inner element into plain content (for example, replace a nested link with text).
4. If the inner element only needs to be clickable by mouse, remove its `tabindex` and handle the click on the outer control.
5. For a card that is a link but also contains buttons, make only the heading a link and let the other controls sit next to it.

The check finds nesting in the markup. A person still needs to decide which of the two controls the design really needs.

## Examples

```html incorrect
<button type="button">
  Download report
  <a href="/help/reports">What is this?</a>
</button>
```

```html correct
<button type="button">Download report</button>
<a href="/help/reports">What is this?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  Accept the <a href="/terms">terms</a>
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Accept the terms</label>
<a href="/terms">Read the terms</a>
```
