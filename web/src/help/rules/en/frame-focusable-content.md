---
title: Let keyboard users reach the content inside frames
criteria: 2.1.1
---

## What it means

An `<iframe>` or `<frame>` has `tabindex="-1"`, but the document inside it contains links, buttons, form fields or other elements that can take focus. A negative `tabindex` on a frame takes the frame out of the Tab order, and in several browsers that also means the Tab key never moves into the embedded document. Everything interactive inside it can then only be used with a mouse or touch.

Authors often add `tabindex="-1"` to stop an embed from "stealing" focus, or because they assume the frame is decorative. If the frame holds anything a person could operate, such as a video player, a map, a payment form or a chat widget, that assumption locks keyboard users out.

The check can only look inside frames whose content it is allowed to read. A frame loaded from another origin may be skipped, so a person still needs to tab through embeds from third parties.

## Who it affects

- People who use only a keyboard, including many with motor impairments or tremors.
- Screen reader users, who move through the page with the keyboard and may never hear the frame's controls.
- People using switch devices or other inputs that act like a keyboard.
- Power users who simply prefer the keyboard and lose access to part of the page.

## How to fix it

1. Remove `tabindex="-1"` from the frame if its content has anything focusable. Frames take part in the Tab order on their own; they rarely need a `tabindex` at all.
2. If the frame really should be hidden from everyone, hide it fully with the `hidden` attribute or `display: none` rather than only removing it from the Tab order.
3. If the embedded content is purely decorative and has no controls, make sure the document inside the frame has no focusable elements either, so the frame does not need to be skipped.
4. After the change, tab through the page and confirm that focus enters the frame, moves through its controls in a sensible order, and comes back out again.
5. For third-party embeds, check the provider's settings; some offer an option that keeps their controls reachable by keyboard.

## Examples

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Book a table"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Book a table"></iframe>
```
