---
title: Replace scrolling marquee text with static content
criteria: 2.2.2
---

## What it means

The page uses a `<marquee>` element. It makes text or images scroll across the screen on their own, and it offers no built-in way for the user to pause, stop or hide the movement. The element is obsolete in HTML and browsers handle it inconsistently.

Moving content is hard to read and hard to ignore. Text that keeps scrolling can be missed entirely by slow readers, and the motion pulls attention away from the rest of the page. Content that moves for more than five seconds alongside other content needs a way for the user to pause, stop or hide it, and `<marquee>` has none.

The check finds the element itself. It does not detect other kinds of moving content, such as CSS animations or scripted tickers, which need to be reviewed by a person against the same requirement.

## Who it affects

- People with attention-related or cognitive disabilities, who find it hard to focus on the rest of the page while something keeps moving.
- People with low vision or reading difficulties, including dyslexia, who cannot read moving text fast enough.
- Screen magnifier users, who see only part of the screen and lose moving text as it scrolls out of view.
- People with vestibular disorders, for whom motion can cause discomfort.

## How to fix it

1. Remove the `<marquee>` element and show its content as normal, static text.
2. If the content is a list of news or announcements, show it as a short list, or show one item at a time and let people move between items with buttons.
3. If you must keep movement, build it with CSS or script and provide a visible pause or stop control that works with the keyboard.
4. Respect the `prefers-reduced-motion` media query by turning off the animation for people who ask for less motion.
5. Make sure the full message is available without waiting for it to scroll past.

## Examples

```html incorrect
<marquee>Our offices are closed on Monday for maintenance.</marquee>
```

```html correct
<p class="notice">Our offices are closed on Monday for maintenance.</p>
```
