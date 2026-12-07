---
title: Houd tekst volledig wanneer de pagina naar 200 % is gezoomd
criteria: 1.4.4
---

## Wat het betekent

Slechtziende mensen zoomen pagina's in om de tekst groter te maken. Bij 200 % zoom moet alle tekst er nog zijn: niets ervan mag worden afgesneden, achter andere content verdwijnen of over andere tekst heen lopen.

Tijdens de scan zet een echte browser de pagina op zoals bij 200 % zoom, met een viewport die in CSS-pixels half zo breed en half zo hoog is, zoals een browser dat doet. De controle vergelijkt de tekst ervoor en erna. Ze meldt een fout voor elk vak met verborgen overflow dat nu tekst afsnijdt die het eerst volledig toonde, meestal een vak met een vaste hoogte of breedte waar de tekst niet meer in past.

Tekst die met een beletselteken of een regelbegrenzing (line clamp) is ingekort, en tekst die nu over andere tekst heen loopt, blijven ter beoordeling. Is de eerste schermgrootte van de scan smaller dan 640 pixels, dan draait de controle niet: de helft daarvan zou smaller zijn dan de 320 pixels die de reflow-controle al dekt. De controle test niet het zoomen van alleen de tekst, wat sommige browsers bieden; probeer dat met de hand.

## Wie het treft

- Slechtziende mensen die de pagina inzoomen om te lezen.
- Oudere mensen die liever grotere tekst hebben.
- Mensen die op kleine of verre schermen lezen.

## Hoe je het oplost

1. Gebruik relatieve eenheden (`rem`, `em`, `%`) voor lettergroottes en voor de vakken waar tekst in staat.
2. Geef vakken met tekst geen vaste `height` of `width` met `overflow: hidden`.
3. Laat navigatie en werkbalken bij smalle breedtes doorlopen op een nieuwe regel of inklappen tot een menu.
4. Voorkom zoomen niet met `maximum-scale` of `user-scalable=no` in het viewport-meta-element.
5. Zoom de pagina in een browser naar 200 % en controleer of alle tekst volledig wordt getoond.

## Voorbeelden

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
