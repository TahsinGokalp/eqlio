---
title: Do not play sound automatically without a way to stop it
criteria: 1.4.2
---

## What it means

A `<video>` or `<audio>` element has the `autoplay` attribute and plays sound for more than three seconds when the page opens, and there is no control on the element to pause it or turn the sound down.

Sound that starts by itself competes with everything else the user is listening to. For screen reader users it can drown out the speech they rely on to find the very control that would stop it.

## Who it affects

- Screen reader users, whose speech output is masked by the page's sound.
- People with attention or cognitive disabilities, who are easily distracted by unexpected sound.
- People with hearing aids or sensitivity to noise.
- Anyone in a quiet place, at work or in a public space.

## How to fix it

1. Remove `autoplay` and let the user start playback.
2. If the media must start by itself, add the `muted` attribute so it plays without sound until the user turns it on.
3. Add the `controls` attribute, or your own clearly labeled pause and volume buttons placed before the media, so they are easy to find.
4. If the sound is short, keep it under three seconds and do not loop it.
5. Make sure the control stops only the page's sound, not the volume of the whole device.

The check looks at the element's attributes and, where it can, the length of the media. It cannot always tell the length in advance, or whether a custom control elsewhere on the page stops the sound, so it may ask you to confirm by hand.

## Examples

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
