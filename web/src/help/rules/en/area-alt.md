---
title: Give every clickable image map area a text alternative
criteria: 2.4.4, 4.1.2
---

## What it means

An image map splits one picture into several clickable regions, each defined by an `<area>` element with an `href`. At least one of those regions has no text that assistive technology can use as its name: it has no `alt` attribute, or the `alt` is empty, and there is no `aria-label` or `aria-labelledby` to fill the gap.

Each `<area>` behaves like a link. When it has no name, a screen reader may read out the file name or the URL, or announce only "link", so the user cannot tell where it leads. The `alt` on the parent `<img>` does not name the regions; each one needs its own.

The check can find an area with no name at all. It cannot tell whether the text you wrote actually matches the region it describes, so read the alternatives back against the picture.

## Who it affects

- Screen reader and braille users, who hear each area as a link and rely on its name to choose one.
- Voice control users, who need a visible or spoken name to activate the right region.
- People who browse with images turned off, who may see only the link text in place of the picture.

## How to fix it

1. Find every `<area>` that has an `href` inside the `<map>`.
2. Give each one an `alt` that says where the link goes or what it does, such as the name of the region or the page it opens.
3. Make each name unique enough to tell the areas apart when they are listed out of context.
4. Keep the `alt` on the `<img>` as well; it should describe the picture as a whole, for example "Map of the store's departments".
5. If the regions are simple shapes, consider replacing the image map with ordinary links laid over the picture, or with a plain list of links next to it. That is often easier to style and to make work on small screens.
6. An `<area>` without `href` is not a link and is not checked by this rule.

## Examples

```html incorrect
<img src="/images/floor-plan.png" alt="Store floor plan" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Store floor plan" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Garden department">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Kitchen department">
</map>
```
