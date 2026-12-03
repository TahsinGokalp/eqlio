---
title: Give input buttons a text label
criteria: 4.1.2
---

## What it means

An `<input>` of type `button`, `submit` or `reset` has no accessible name. For these buttons, the visible label comes from the `value` attribute. A `type="button"` input with no `value`, or with an empty one, appears as a blank button, and assistive technology announces only "button" with nothing to say what it does.

Submit and reset inputs get a default label from the browser ("Submit", "Reset") when `value` is missing, so they usually pass. The rule still flags them when `value=""` is set explicitly, which removes that default.

The check can tell whether a name exists. It cannot tell whether "Go" or "OK" is clear enough in context; a person should read the label next to the form it belongs to.

## Who it affects

- Screen reader users, who hear "button" with no hint of what it will do.
- Voice control users, who need a name to say in order to press the button.
- Sighted users, who see an empty or unclear control when the `value` is missing.
- People with cognitive disabilities, who rely on clear, specific labels.

## How to fix it

1. Add a `value` attribute that says what the button does: `value="Search"`, `value="Add to cart"`.
2. Prefer a specific verb over a generic one; "Send message" is clearer than "Submit".
3. If you need an icon or more complex content, use a `<button>` element instead, which can contain text and images.
4. Use `aria-label` only when there is no way to give the button visible text, and keep it consistent with any icon shown.
5. Remove `value=""` from submit and reset inputs unless you replace it with real text.
6. Avoid `type="reset"` where possible; it is easy to press by accident and erases the user's input.

## Examples

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Apply filters" onclick="applyFilters()">
<input type="submit" value="Send message">
```
