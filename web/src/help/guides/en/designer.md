---
title: Accessibility for designers
summary: Contrast, target size, the focus indicator, not relying on colour alone, and motion.
---

Many barriers are decided before any code is written: in the colours of the palette, the size of a button, the look of the focus state or an animation that cannot be stopped. Fixing them in the design costs far less than fixing them later in every component. This guide covers what to settle in the design and hand over in the specification. Each section links to the rules that check it and to the success criteria behind them.

## Give text and controls enough contrast

Text needs a contrast ratio of at least 4.5:1 against its background; large text (24 px, or about 18.7 px bold) needs 3:1. The borders of fields and buttons, icons that carry meaning and the focus indicator need 3:1 against what is next to them. Light grey placeholder text and white text on a bright brand colour are the most common failures.

- Check every pair of text and background colours in the palette, in each theme, before the palette is final. Eqlio's colour contrast tool checks a whole palette at once.
- Check text on images and gradients at the lightest point behind it, or put it on a solid background.
- Disabled controls are exempt, but they still need to be recognisable as controls.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Make targets big enough to hit

Small, tightly packed controls are hard to hit for people with tremors, with limited dexterity or on a phone. Every target needs at least 24 by 24 CSS pixels, or enough space around it that a 24 pixel circle centred on it does not touch another target. Aim for 44 by 44 on touch screens where you can.

- Make the whole row, card or label clickable, not only the small icon or the text in it.
- Leave space between icon buttons in toolbars and between links in dense lists.
- Links inside running text are exempt, but avoid stacking several short links on one line.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Design a focus indicator people can see

Keyboard users follow the focus the way mouse users follow the pointer. If the focus state is removed or barely changes, they get lost. Design the focus state together with the hover state, for every interactive component, and make sure fixed headers and banners never cover it.

- Use a solid outline at least 2 px thick with 3:1 contrast against the background, with a small offset so it does not touch the element.
- Do not rely only on a change of colour or a faint shadow.
- Show it for keyboard focus at least; `:focus-visible` lets you leave it off for mouse clicks.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## Do not rely on colour alone

About one man in twelve does not see some colours the way most people do, and colour is lost entirely in forced colour modes and on some screens. Whatever colour says, something else must say too: text, an icon, a pattern or a shape.

- Underline links in running text, or make them differ from the text around them by more than colour.
- Mark errors, required fields and statuses with text or an icon as well as a colour.
- In charts, label the lines and segments directly or use patterns, not only a colour legend.

```html incorrect
<p>Read our <a href="/terms" style="color: #2563eb; text-decoration: none">terms</a> first.</p>
<span style="color: #dc2626">Failed</span>
```

```html correct
<p>Read our <a href="/terms" style="color: #2563eb; text-decoration: underline">terms</a> first.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Failed</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Let layouts reflow and text grow

People zoom to 200 % and more, enlarge the text, or widen its spacing so they can read it. A design that only works at one size hides content or overlaps it. Design for a 320 px wide view, and let containers grow with their text instead of fixing their height.

- At 320 px, content scrolls in one direction only; data tables, maps and diagrams may scroll sideways within their own box.
- Leave room for translated text, which can be a third longer than English.
- Do not disable zooming on mobile.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Keep motion calm and under the user's control

Moving, blinking or scrolling content draws the eye away from the task, makes reading hard for people with attention or reading difficulties, and large movements can make people with vestibular disorders feel sick. Anything that moves for more than five seconds on its own needs a way to pause, stop or hide it, and nothing may flash more than three times a second.

- Give carousels and auto-playing videos a visible pause button, and do not start them with sound.
- Respect the reduced motion setting with a calmer alternative, not just a shorter animation.
- Use motion to explain a change, not to decorate.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
