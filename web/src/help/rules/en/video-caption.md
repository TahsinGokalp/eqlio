---
title: Provide captions for videos
criteria: 1.2.2
---

## What it means

A `<video>` element has no `<track>` element with `kind="captions"`. If the video has speech or important sounds, people who cannot hear the audio have no way to follow it.

Captions show the spoken words as text in time with the video, and also note sounds that matter, such as music, laughter or a doorbell. Subtitles that only translate the dialogue are not the same thing, because they assume the viewer can hear the other sounds.

## Who it affects

- Deaf and hard-of-hearing people.
- People watching without sound, for example in a library, on public transport or with a broken speaker.
- People who are not fluent in the spoken language, or who understand better by reading.
- People with some cognitive or attention disabilities, who benefit from seeing and hearing the words.

## How to fix it

1. Create a caption file, usually in WebVTT format, that covers all speech, speaker changes and important sounds.
2. Add it to the video with `<track kind="captions" src="…" srclang="…" label="…">`. Add `default` if captions should be on from the start.
3. Check the captions against the audio: automatic captions often contain errors and need editing.
4. If the video has no audio, or no meaningful sound, captions are not needed; mark it as muted or state that it has no sound.
5. If the video is itself a media alternative to text already on the page, and is clearly labeled as such, captions are not required.

The check only looks for a captions track. It cannot tell whether the captions are accurate, complete or in sync, and it does not see captions that are burned into the picture. A person has to review those.

## Examples

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.en.vtt" srclang="en" label="English" default>
</video>
```
