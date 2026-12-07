---
title: Geef elke voortgangsbalk een naam
criteria: 1.1.1
---

## Wat het betekent

Een element met `role="progressbar"` heeft geen toegankelijke naam. Een voortgangsbalk laat zien hoe ver een taak is, zoals een upload, een installatie of een formulier met meerdere stappen. Ziende gebruikers begrijpen hem uit zijn positie en de tekst eromheen. Hulptechnologie kan de waarde melden, maar zonder naam zegt een schermlezer alleen "voortgangsbalk, 45 procent", en de gebruiker weet niet bij welke taak die hoort.

Dit doet er vooral toe als er meerdere dingen tegelijk laden, of als de voortgangsbalk na een actie verschijnt en de gebruiker moet weten dat hij hoort bij wat hij net deed.

De controle vindt voortgangsbalken zonder naam. Ze kan niet beoordelen of de naam de taak duidelijk beschrijft, of dat de waarde wordt bijgewerkt terwijl de taak vordert.

## Wie het treft

- Gebruikers van een schermlezer, die een percentage horen zonder context.
- Gebruikers van een brailleleesregel, die dezelfde waarde zonder label zien.
- Mensen met een cognitieve beperking die duidelijke labels nodig hebben om te begrijpen wat er op de pagina gebeurt.

## Hoe je het oplost

1. Als er zichtbare tekst is die de taak beschrijft, geef die dan een `id` en verwijs ernaar met `aria-labelledby` op de voortgangsbalk.
2. Als er geen zichtbare tekst is, voeg dan een `aria-label` toe, zoals "report.pdf uploaden".
3. Overweeg het native `<progress>`-element, gelabeld met een `<label for>`.
4. Houd `aria-valuenow` bijgewerkt terwijl de taak vordert. Als de voortgang niet te meten is, laat `aria-valuenow` dan weg, zodat de balk als onbepaald wordt gemeld.
5. Gebruik `aria-valuetext` als een kaal getal niet duidelijk is, bijvoorbeeld "Stap 2 van 4".
6. Laat de gebruiker weten wanneer de taak klaar is, bijvoorbeeld met een statusbericht, in plaats van de balk stil te laten verdwijnen.

## Voorbeelden

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="report.pdf uploaden">
  <div class="bar" style="width: 45%"></div>
</div>
```
