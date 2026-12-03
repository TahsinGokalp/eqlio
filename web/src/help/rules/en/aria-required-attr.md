---
title: Add the states and properties a role needs
criteria: 4.1.2
---

## What it means

An element has a `role` that needs certain ARIA states or properties to work, and at least one of them is missing. For example, `role="checkbox"` and `role="switch"` need `aria-checked`, `role="slider"` needs `aria-valuenow`, and `role="combobox"` needs `aria-expanded`. Native elements such as `<input type="checkbox">` provide this information on their own; custom widgets built from `<div>` or `<span>` must supply it in code.

Without the required attribute, assistive technology cannot report the widget's current condition. A screen reader may say "checkbox" without saying whether it is checked, or "slider" without a value, so the user cannot tell what state the control is in or whether their action changed anything.

The check finds attributes that are missing. It cannot tell whether the values you set are kept up to date as the user interacts, so that still needs testing.

## Who it affects

- Screen reader users, who do not hear whether a control is on or off, open or closed, or what value it holds.
- Braille display users, who lose the same state information.
- Voice control and switch users, whose tools may describe the control incorrectly.

## How to fix it

1. Where possible, use the native element instead: `<input type="checkbox">`, `<input type="range">` or `<select>`. The browser then manages state for you.
2. If you keep the custom widget, add each required attribute with a valid starting value, such as `aria-checked="false"`.
3. Update the attribute from script every time the state changes, whether by mouse, keyboard or touch.
4. Check that the `role` is the one you meant. If a required attribute makes no sense for your widget, the widget may need a different role.
5. Test the widget with a screen reader to confirm the state is announced and changes when you operate it.

## Examples

```html incorrect
<div role="checkbox" tabindex="0">Email me about new releases</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Select a city</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">Email me about new releases</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Select a city</div>
```
