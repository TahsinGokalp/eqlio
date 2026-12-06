---
title: Maak bedieningselementen minstens 44 bij 44 CSS-pixels
criteria: 2.5.5
---

## Wat het betekent

Niveau AAA vraagt om klik- en aanraakdoelen van minstens 44 bij 44 CSS-pixels. Anders dan bij het succescriterium van niveau AA (24 bij 24 pixels) is er geen uitzondering voor tussenruimte: een klein bedieningselement wordt gemeld, ook als er ruimte omheen is.

De controle meet elk klikbaar element op de pagina zoals die is geladen: links, knoppen, formuliervelden, elementen met een rol van een bedieningselement, een klikhandler of een tabindex, en elementen die een aanwijzercursor instellen. Ze meldt geen links in een zin, waarvan de regel tekst de grootte bepaalt. Ter beoordeling blijven een formulierveld dat de browser zelf tekent, een veld met een label waarop je in plaats daarvan kunt klikken, en een element dat alleen aan zijn aanwijzercursor als klikbaar te herkennen is. Of een ander bedieningselement op de pagina hetzelfde doet in een voldoende grootte, of dat een grootte essentieel is, moet een persoon beslissen.

Dit is een succescriterium van niveau AAA. WCAG raadt niet aan om AAA als algemeen beleid voor hele sites te eisen, en bevindingen van deze regel veranderen de score niet.

## Wie het treft

- Mensen met een tremor, beperkte fijne motoriek of een andere motorische beperking.
- Mensen die een touchscreen, een hoofdmuis of andere aanwijsapparaten gebruiken.
- Slechtziende mensen die inzoomen en een aanwijzer minder precies gebruiken.
- Iedereen die onderweg een apparaat gebruikt.

## Hoe je het oplost

1. Geef het bedieningselement een grootte van minstens 44 bij 44 CSS-pixels, met `min-width`, `min-height` of padding.
2. Is er een klein visueel pictogram nodig, houd het pictogram dan klein maar vergroot het klikbare gebied eromheen met padding.
3. Kan een klein bedieningselement niet groeien, bied dan op dezelfde pagina een ander bedieningselement aan dat hetzelfde doet en groot genoeg is.

## Voorbeelden

```html incorrect
<button type="button" aria-label="Sluiten" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Sluiten" style="min-width: 44px; min-height: 44px">×</button>
```
