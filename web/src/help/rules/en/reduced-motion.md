---
title: Stop animations when people ask for reduced motion
criteria: 2.2.2, 2.3.3
---

## What it means

Many people turn on a reduced motion setting in their operating system or browser, because moving content distracts them or makes them feel ill. Pages can read this setting with the `prefers-reduced-motion` media feature. Content that moves by itself for more than five seconds must be possible to pause, stop or hide, and motion that an interaction starts should be possible to turn off.

This check runs only when the project turns on the reduced motion mode. During the scan a real browser loads the page, then switches on `prefers-reduced-motion: reduce` without reloading it. It reports CSS animations and Web Animations that still run forever or for more than five more seconds. It also watches the page for about 1.5 seconds and reports elements that still move inside a parent that stays still, or that fade in and out, such as a ticker or a carousel moved by a script.

Every result is left for review, never reported as a failure. A pause or stop button also meets success criterion 2.2.2 when the page ignores the setting, and 2.3.3 is a Level AAA criterion. Because the setting is switched on after the page has loaded, a script that reads it only when the page loads is seen as ignoring it. Video is checked by the media checks, not by this rule.

## Who it affects

- People with vestibular disorders, who can feel dizzy or sick when content moves, zooms or slides.
- People with attention or reading difficulties, who cannot concentrate on the text while something moves next to it.
- People with migraine, for whom motion can bring on an attack.

## How to fix it

1. Put animations that are not essential inside `@media (prefers-reduced-motion: no-preference)`, or turn them off inside `@media (prefers-reduced-motion: reduce)`.
2. In scripts, check `matchMedia('(prefers-reduced-motion: reduce)')` before starting motion, and listen for its `change` event so motion also stops when the setting changes later.
3. Give carousels, tickers and other content that moves for more than five seconds a visible button to pause or stop it.
4. Turn on the reduced motion setting yourself and check that nothing on the page keeps moving.

## Examples

```css incorrect
.ticker {
  animation: scroll 20s linear infinite;
}
```

```css correct
@media (prefers-reduced-motion: no-preference) {
  .ticker {
    animation: scroll 20s linear infinite;
  }
}
```

```js incorrect
setInterval(showNextSlide, 4000);
```

```js correct
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let timer;

function update() {
  clearInterval(timer);
  if (!reduce.matches) {
    timer = setInterval(showNextSlide, 4000);
  }
}

reduce.addEventListener('change', update);
update();
```
