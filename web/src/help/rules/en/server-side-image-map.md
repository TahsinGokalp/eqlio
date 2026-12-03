---
title: Replace server-side image maps with real links
criteria: 2.1.1
---

## What it means

An image has the `ismap` attribute inside a link. This is a server-side image map: when someone clicks the image, the browser sends the click coordinates to the server, which then decides where to go.

Because the destination depends on where the mouse pointer lands, the regions of the image cannot be reached or chosen with a keyboard. Assistive technology also cannot list the regions, because the page does not say what they are or where they lead.

## Who it affects

- Keyboard users, who can only follow the link as a whole, without choosing a region.
- Screen reader users, who do not know the regions exist.
- Voice control and switch users, who cannot point at an exact position.
- People with tremors or limited fine motor control, who find small click areas hard to hit.

## How to fix it

1. Remove the `ismap` attribute and the link that relies on it.
2. Replace it with a client-side image map: a `<map>` element with one `<area>` per region, each with an `href` and an `alt` that names the destination. Connect it to the image with `usemap`.
3. Better still, offer the choices as an ordinary list of links next to the image, or build the picture from separate linked elements. This works on every device.
4. Give the image itself a text alternative that describes what it shows.

The check finds the `ismap` attribute. It does not test whether the replacement links cover every destination the old map offered, so compare them by hand.

## Examples

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Sales regions" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Sales regions" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="North region">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="South region">
</map>
```
