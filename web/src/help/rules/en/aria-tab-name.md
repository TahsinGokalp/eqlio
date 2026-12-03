---
title: Give every tab an accessible name
criteria: 4.1.2
---

## What it means

An element with `role="tab"` has no accessible name. A tab is the control people use to switch between panels in a tab set, so when it has no name a screen reader announces only "tab, 2 of 4" and the user has to guess what each one opens.

This usually happens when a tab shows only an icon, when its text is hidden from assistive technology, or when `aria-labelledby` points to an `id` that does not exist on the page.

The automated check can tell that a name is missing. It cannot tell whether a name it does find is clear, so check that each tab's name matches the heading or content of the panel it controls.

## Who it affects

- Screen reader users, who hear each tab announced without any label and cannot tell the panels apart.
- Voice control users, who need a visible, spoken name to say in order to switch tabs.
- People using braille displays, who get the same empty announcement in text form.

## How to fix it

1. Put visible text inside each element with `role="tab"`. This is the simplest and most robust fix, and it helps sighted users too.
2. If a tab shows only an icon, add `aria-label` with a short name, or include visually hidden text inside the tab. Mark the icon itself with `aria-hidden="true"` so it is not read twice.
3. If you use `aria-labelledby`, make sure every `id` it lists exists and contains text.
4. Keep tab names short and distinct. Two tabs called "Details" in the same set are as confusing as no names at all.
5. Make sure the visible text and the accessible name match, or at least that the name starts with the visible words, so voice control users can say what they see.
6. Check the rest of the tab pattern while you are there: the tabs sit inside an element with `role="tablist"`, and each tab points to its panel with `aria-controls`.

## Examples

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Overview"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Settings</button>
</div>
```
