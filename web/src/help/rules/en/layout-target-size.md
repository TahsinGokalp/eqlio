---
title: Make controls large enough, or leave space around them
criteria: 2.5.8
---

## What it means

Controls that are small and close together are easy to miss and easy to hit by mistake. A control must be at least 24 by 24 CSS pixels, or have enough space around it: a circle of 24 CSS pixels on its centre must not touch another control, or another small control's circle.

The rule engine's own `target-size` rule measures focusable controls such as links and buttons. This check measures the clickable elements it does not judge, such as elements with a click handler or a pointer cursor that are not focusable, and leaves every element the engine judged to it, so no control is counted twice. It does not report links in a sentence, whose size the line of text sets, or controls with enough space around them.

It reports a failure for a small control that has a role, a click handler or a tab index. It leaves for review a form field the browser draws itself (the success criterion's user agent exception), a field with a label that can be clicked instead, and an element known as clickable only by its pointer cursor. The other exceptions, another control on the same page that does the same thing and is large enough, and a size that is essential, need a person to decide.

## Who it affects

- People with tremors or limited dexterity.
- People who use a touch screen, a head pointer or other pointing devices.
- Anyone using a device on the move.

## How to fix it

1. Make icon buttons and other small controls at least 24 by 24 CSS pixels, for example with `min-width`, `min-height` or padding.
2. Leave space between small controls, so their 24 pixel circles do not meet.
3. Use real `button` and `a` elements instead of clickable `div` or `span` elements; they also work with the keyboard.
4. Make the label of a checkbox or radio button part of the clickable area with a `label` element.

## Examples

```html incorrect
<div class="toolbar">
  <div class="icon" onclick="bold()">B</div><div class="icon" onclick="italic()">I</div>
</div>
<style>.icon { width: 16px; height: 16px; }</style>
```

```html correct
<div class="toolbar">
  <button type="button" class="icon" onclick="bold()">B</button>
  <button type="button" class="icon" onclick="italic()">I</button>
</div>
<style>.icon { min-width: 24px; min-height: 24px; }</style>
```
