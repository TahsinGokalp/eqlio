---
title: Use only real ARIA attribute names
criteria: 4.1.2
---

## What it means

An element has an attribute that starts with `aria-` but is not defined in the ARIA specification. Browsers only pass on the attributes they know, so a misspelled or invented one is silently ignored. Whatever state or relationship it was meant to describe never reaches assistive technology.

Most cases are typos (`aria-lable`, `aria-labeledby` with one "l"), made-up names copied between projects, or attributes from an old draft of the specification. Sometimes a component library uses the `aria-` prefix for its own settings, which has the same effect.

The automated check compares each `aria-` attribute name with the list in the specification. It cannot tell what you meant to write, so you need to decide which real attribute, if any, should replace it.

## Who it affects

- Screen reader users, who miss the name, state or description the attribute was supposed to supply.
- Voice control users, when the broken attribute was meant to give a control its name.
- Developers maintaining the page, who may believe the element is accessible because an ARIA attribute is present.

## How to fix it

1. Look at each reported attribute and find the correct name. Common corrections are `aria-label`, `aria-labelledby` (two "l"s), `aria-describedby` and `aria-expanded`.
2. If the attribute is not meant for assistive technology at all, rename it to a `data-` attribute, for example `data-tooltip-position`.
3. If no real attribute fits what you need, look for a native HTML element or a different ARIA role instead of inventing one.
4. After renaming, check that the value is valid for the corrected attribute and that the attribute is allowed on the element's role.
5. Watch for the problem in templates and shared components, where one typo can repeat across many pages.

## Examples

```html incorrect
<input type="search" aria-lable="Search products">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>Close dialog</span>
```

```html correct
<input type="search" aria-label="Search products">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>Close dialog</span>
```
