---
title: Geef elke knop een toegankelijke naam
criteria: 4.1.2
---

## Wat het betekent

Een `<button>`-element, of een element met `role="button"`, heeft geen toegankelijke naam. Hulptechnologie kondigt het alleen aan als "knop", dus mensen weten niet wat het doet voordat ze erop drukken.

Dit komt vaak voor bij pictogramknoppen: een sluitkruisje dat met een SVG is getekend, een hamburgermenu-pictogram, of een knop waarvan de enige inhoud een afbeelding zonder `alt`-tekst is. Het gebeurt ook als het label er wel is, maar verborgen is met `aria-hidden="true"` of `display: none`.

De automatische controle vindt knoppen zonder enige naam. Ze kan niet beoordelen of een naam betekenisvol is; "Klik", "Knop" of "Pictogram" komen door de controle, maar vertellen gebruikers niets. Lees de namen zelf na.

## Wie het treft

- Gebruikers van een schermlezer, die "knop" horen zonder aanwijzing over de actie.
- Gebruikers van spraakbesturing, die een naam nodig hebben om uit te spreken om op de knop te drukken.
- Mensen die de lijst met bedieningselementen van de browser gebruiken om door een pagina te navigeren, waar knoppen zonder naam er allemaal hetzelfde uitzien.

## Hoe je het oplost

1. Zet waar het kan zichtbare tekst in de knop. Dat helpt iedereen, niet alleen gebruikers van hulptechnologie.
2. Voeg bij een knop met alleen een pictogram een `aria-label` met de actie toe ("Sluiten", "Menu openen"), of zet er visueel verborgen tekst in, en zet `aria-hidden="true"` op het decoratieve pictogram.
3. Als de knop een `<img>` bevat, geef de afbeelding dan een `alt` die de actie beschrijft.
4. Stel bij `<input type="button">` of `<input type="submit">` het `value`-attribuut in.
5. Benoem de actie, niet het pictogram: "Zoeken", niet "Vergrootglas".
6. Als meerdere knoppen vergelijkbare dingen doen, maak dan elke naam onderscheidend, bijvoorbeeld "Blauwe mok verwijderen" in plaats van vijf knoppen "Verwijderen".

## Voorbeelden

```html incorrect
<button class="close"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg"></button>
```

```html correct
<button class="close" aria-label="Sluiten"><svg aria-hidden="true" viewBox="0 0 16 16"><path d="M2 2l12 12M14 2L2 14"/></svg></button>
<button><img src="/icons/search.svg" alt="Zoeken"></button>
```
