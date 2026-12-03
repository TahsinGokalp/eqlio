---
title: Give every custom switch, checkbox and radio button a name
criteria: 4.1.2
---

## What it means

An element built as a custom on/off control has no accessible name. The check covers elements with the roles `checkbox`, `switch`, `radio`, `menuitemcheckbox` and `menuitemradio`. Assistive technology can announce the control's type and whether it is on or off, but not what it turns on or off.

Native `<input type="checkbox">` and `<input type="radio">` get their name from a `<label>`. A `<div>` or `<span>` with an ARIA role cannot use `<label for>`, so the name has to come from its own text, `aria-label` or `aria-labelledby`. When none of those is present, the user hears something like "switch, off" and nothing else.

The automated check finds controls with no name at all. It cannot judge whether an existing name describes the setting well; a person has to read it.

## Who it affects

- Screen reader users, who cannot tell which option they are changing.
- Voice control users, who have no name to say to operate the control.
- People with cognitive disabilities, who rely on clear labels next to settings and benefit when the visible label is tied to the control.

## How to fix it

1. Where you can, use a native `<input type="checkbox">` or `<input type="radio">` with a `<label>`. It gets a name, keyboard support and state for free.
2. For a custom control, put the label text inside the element, or point `aria-labelledby` to the `id` of the visible label next to it.
3. Use `aria-label` only when there is no visible text to reference, and keep its wording the same as what sighted users see.
4. For a group of radio buttons, name each option and also give the group a name, for example with `role="radiogroup"` and `aria-labelledby` pointing to the question.
5. Check that the name describes the setting ("Email notifications"), not the state ("On"); the state comes from `aria-checked`.

## Examples

```html incorrect
<span>Dark mode</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Dark mode</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Show grid</li>
```
