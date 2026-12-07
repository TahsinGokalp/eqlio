---
title: Maak klik- en aanraakdoelen groot genoeg of goed uit elkaar
criteria: 2.5.8
---

## Wat het betekent

Een link, knop of ander bedieningselement is kleiner dan 24 bij 24 CSS-pixels, en staat zo dicht bij een ander bedieningselement dat er niet genoeg ruimte omheen is. Kleine doelen dicht op elkaar zijn makkelijk te missen, en een kleine misser met vinger of aanwijzer activeert het verkeerde.

Een klein doel is acceptabel als het genoeg ruimte heeft: stel je een cirkel van 24 pixels doorsnee voor met het doel als middelpunt; die cirkel mag geen ander doel raken, en ook niet de cirkel van een ander klein doel. Er zijn ook uitzonderingen, bijvoorbeeld links in een zin tekst, bedieningselementen waarvan de browser de grootte bepaalt en niet de pagina, en gevallen waarin een ander bedieningselement op de pagina hetzelfde doet in een voldoende grootte.

## Wie het treft

- Mensen met een tremor, beperkte fijne motoriek of een andere motorische beperking.
- Mensen die een touchscreen gebruiken, vooral met grotere vingers of onderweg.
- Slechtziende mensen die inzoomen en een aanwijzer minder precies gebruiken.
- Oudere mensen en iedereen die een apparaat met een minder precieze aanwijzer gebruikt.

## Hoe je het oplost

1. Geef het bedieningselement een grootte van minstens 24 bij 24 CSS-pixels, met `min-width`, `min-height` of padding; maak hoofdacties groter.
2. Is er een klein visueel pictogram nodig, houd het pictogram dan klein maar vergroot het klikbare gebied eromheen met padding.
3. Laat anders genoeg ruimte tussen naburige doelen, zodat hun cirkels van 24 pixels niet overlappen.
4. Kijk of een uitzondering geldt, zoals een link in lopende tekst; zo ja, dan kan het doel blijven zoals het is.

De controle meet de grootte en de tussenruimte van doelen zoals ze worden getekend. Ze kan de uitzonderingen niet altijd beoordelen, en doelen die andere content overlappen, moet je misschien met de hand bekijken.

## Voorbeelden

```html incorrect
<button type="button" aria-label="Vorige" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Volgende" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Vorige" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Volgende" style="min-width: 24px; min-height: 24px">›</button>
```
