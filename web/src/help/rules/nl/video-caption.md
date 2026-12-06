---
title: Voorzie video's van ondertitels
criteria: 1.2.2
---

## Wat het betekent

Een `<video>`-element heeft geen `<track>`-element met `kind="captions"`. Bevat de video spraak of belangrijke geluiden, dan kunnen mensen die het geluid niet horen hem op geen enkele manier volgen.

Ondertitels voor doven en slechthorenden tonen de gesproken woorden als tekst, gelijk met de video, en noemen ook geluiden die ertoe doen, zoals muziek, gelach of een deurbel. Ondertitels die alleen de dialoog vertalen, zijn niet hetzelfde, want die gaan ervan uit dat de kijker de andere geluiden kan horen.

## Wie het treft

- Dove en slechthorende mensen.
- Mensen die zonder geluid kijken, bijvoorbeeld in een bibliotheek, in het openbaar vervoer of met een kapotte luidspreker.
- Mensen die de gesproken taal niet goed beheersen, of die beter begrijpen door te lezen.
- Mensen met bepaalde cognitieve of aandachtsbeperkingen, die baat hebben bij het zien en horen van de woorden.

## Hoe je het oplost

1. Maak een ondertitelbestand, meestal in WebVTT-formaat, dat alle spraak, wisselingen van spreker en belangrijke geluiden bevat.
2. Voeg het aan de video toe met `<track kind="captions" src="…" srclang="…" label="…">`. Voeg `default` toe als de ondertitels vanaf het begin aan moeten staan.
3. Controleer de ondertitels tegen het geluid: automatische ondertitels bevatten vaak fouten en moeten worden bewerkt.
4. Heeft de video geen geluid, of geen betekenisvol geluid, dan zijn ondertitels niet nodig; markeer hem als gedempt of vermeld dat hij geen geluid heeft.
5. Is de video zelf een media-alternatief voor tekst die al op de pagina staat, en is hij duidelijk zo gelabeld, dan zijn ondertitels niet vereist.

De controle zoekt alleen naar een ondertitelspoor. Ze kan niet zien of de ondertitels juist, volledig of synchroon zijn, en ze ziet geen ondertitels die in het beeld zijn ingebrand. Een persoon moet die nakijken.

## Voorbeelden

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.nl.vtt" srclang="nl" label="Nederlands" default>
</video>
```
