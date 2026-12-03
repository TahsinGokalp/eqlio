---
title: Give each frame a title that sets it apart from the others
criteria: 4.1.2
---

## What it means

Two or more `<iframe>` or `<frame>` elements on the page share the same accessible name, usually the same `title` attribute. Screen readers can list all frames on a page and let people jump straight to one. When several entries in that list read the same, for example "Embedded content" three times, a person has to enter each one to find out what it holds.

A frame's name works like a label on a door. It only helps if the labels on different doors are different. The check compares names and flags exact duplicates. It cannot tell whether two different names are still too vague to tell apart, such as "Video" and "Video player"; that needs a person's judgement.

If two frames really do load the same content, giving them the same name can be correct. In that case, ask whether both frames need to be on the page at all.

## Who it affects

- Screen reader users who browse a list of frames or move from frame to frame.
- Voice control users, who may say a frame's name to move focus to it.
- People with cognitive disabilities, who benefit from clear, distinct labels for each region of a page.

## How to fix it

1. Find the frames that share a name and work out what each one actually contains.
2. Rewrite each `title` so it describes that particular frame: "Map of our Berlin office" and "Map of our Munich office" rather than "Map" twice.
3. Keep titles short and put the distinguishing word first, so people hear the difference quickly.
4. If the frames are generated from a template, pass the specific subject into the template rather than a fixed string.
5. If an `aria-label` or `aria-labelledby` is also present, remember that it overrides `title`; make that name unique too.

## Examples

```html incorrect
<iframe src="https://video.example/v/123" title="Video"></iframe>
<iframe src="https://video.example/v/456" title="Video"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Video: setting up your account"></iframe>
<iframe src="https://video.example/v/456" title="Video: inviting your team"></iframe>
```
