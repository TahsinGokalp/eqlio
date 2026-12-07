---
title: Laat content op een smal scherm passen zonder zijwaarts scrollen
criteria: 1.4.10
---

## Wat het betekent

Mensen die een desktopbrowser naar 400 % zoomen, zien de pagina in een viewport van maar 320 CSS-pixels breed, de breedte van een kleine telefoon. De content moet dan opnieuw schikken in één kolom die alleen op en neer scrolt. Moeten ze zijwaarts scrollen om elke regel te lezen, of wordt een deel van de content aan de rand afgesneden, dan is de pagina moeilijk of niet te gebruiken.

Tijdens de scan maakt een echte browser de pagina 320 CSS-pixels smal. De controle meldt een fout voor elk element dat buiten de zijkant van het scherm uitsteekt, en meldt daarbij het buitenste. Datatabellen, code, kaarten, video, frames en andere content die twee dimensies nodig heeft, mogen zijwaarts scrollen, zoals het succescriterium toestaat, en worden niet gemeld. Ze meldt ook tekst die bij die breedte nieuw wordt afgesneden door een vak met verborgen overflow.

Sommige resultaten blijven ter beoordeling: een afbeelding of tekening die breder is dan het scherm, een deel van de pagina dat in een eigen vak zijwaarts scrolt, een vak dat zijwaartse content zoals een carrousel afsnijdt, tekst die met een beletselteken is ingekort, en tekst die nieuw over andere tekst heen loopt. Dat kan bedoeld zijn, of twee dimensies nodig hebben; een persoon beslist. De controle bekijkt de pagina zoals die laadt; menu's, dialoogvensters en andere toestanden moet je met de hand controleren.

## Wie het treft

- Slechtziende mensen die de pagina inzoomen om te lezen.
- Mensen die een telefoon of een smal browservenster gebruiken.
- Mensen met lees- of aandachtsproblemen, die kwijtraken waar ze zijn als ze voor elke regel heen en weer scrollen.

## Hoe je het oplost

1. Gebruik flexibele lay-outs (flexbox, grid) en relatieve breedtes in plaats van vaste breedtes in pixels.
2. Laat afbeeldingen en media meeschalen met `max-width: 100%` en `height: auto`.
3. Gebruik media queries om kolommen, werkbalken en navigatie bij smalle breedtes onder elkaar te zetten.
4. Laat lange woorden en adressen afbreken met `overflow-wrap: anywhere`.
5. Zet brede datatabellen en code in een container die zelf zijwaarts scrolt, zodat de rest van de pagina dat niet doet.
6. Zoom de pagina naar 400 % in een desktopbrowser van 1280 pixels breed en controleer of niets zijwaarts scrollen nodig heeft.

## Voorbeelden

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
