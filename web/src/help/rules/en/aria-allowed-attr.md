---
title: Use only ARIA attributes that fit the element's role
criteria: 4.1.2
---

## What it means

An element carries an `aria-*` attribute that its role does not support. Every role, whether it comes from the HTML element itself or from a `role` attribute, has a set of states and properties that make sense for it. A button can be pressed, a checkbox can be checked, a tab can be selected, but a button cannot be "checked" and a heading cannot be "expanded".

When an attribute does not belong to the role, browsers and assistive technology usually ignore it. The author meant to convey something, such as an on/off state, but the user never hears it. In some combinations the result is worse: a screen reader may announce a confusing mix of states that does not match what is on screen.

The check compares each attribute against the role's allowed list. It cannot tell what you intended, so you need to decide whether the attribute or the role is the thing that is wrong.

## Who it affects

- Screen reader users, who miss state information or hear states that make no sense for the control.
- Braille display users, who get the same missing or contradictory information.
- Voice control and switch users, whose tools rely on roles and states to describe and operate controls.

## How to fix it

1. Look up which role the element has. Without a `role` attribute this is the element's built-in role, for example `button` for `<button>`.
2. Decide what you are trying to express. If a toggle button should report "on" or "off", the supported attribute is `aria-pressed`, not `aria-checked`.
3. Replace the attribute with the one the role supports, or remove it if nothing needs to be conveyed.
4. If the widget really behaves like a different control, change the role (or better, the element) to match, for example a real checkbox instead of a button with a checked state.
5. Global attributes such as `aria-label`, `aria-describedby` and `aria-hidden` are allowed on most roles; this rule is usually about state attributes.
6. Test the result with a screen reader to confirm the state is announced and updates when it changes.

## Examples

```html incorrect
<button type="button" aria-checked="true">Bold</button>
<h2 aria-expanded="false">Shipping details</h2>
```

```html correct
<button type="button" aria-pressed="true">Bold</button>
<h2><button type="button" aria-expanded="false">Shipping details</button></h2>
```
