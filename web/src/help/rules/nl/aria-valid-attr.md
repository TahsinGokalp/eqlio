---
title: Gebruik alleen echte namen van ARIA-attributen
criteria: 4.1.2
---

## Wat het betekent

Een element heeft een attribuut dat met `aria-` begint, maar dat niet in de ARIA-specificatie is gedefinieerd. Browsers geven alleen de attributen door die ze kennen, dus een verkeerd gespeld of verzonnen attribuut wordt stilzwijgend genegeerd. De toestand of relatie die het moest beschrijven, bereikt hulptechnologie nooit.

Meestal gaat het om tikfouten (`aria-lable`, `aria-labeledby` met één "l"), verzonnen namen die van project naar project zijn gekopieerd, of attributen uit een oud concept van de specificatie. Soms gebruikt een componentenbibliotheek het voorvoegsel `aria-` voor eigen instellingen, wat hetzelfde effect heeft.

De automatische controle vergelijkt de naam van elk `aria-`-attribuut met de lijst in de specificatie. Ze kan niet weten wat je wilde schrijven, dus moet je zelf bepalen welk echt attribuut het eventueel moet vervangen.

## Wie het treft

- Gebruikers van een schermlezer, die de naam, toestand of beschrijving missen die het attribuut moest leveren.
- Gebruikers van spraakbesturing, als het kapotte attribuut een bedieningselement zijn naam moest geven.
- Ontwikkelaars die de pagina onderhouden, die misschien denken dat het element toegankelijk is omdat er een ARIA-attribuut op staat.

## Hoe je het oplost

1. Bekijk elk gemeld attribuut en zoek de juiste naam. Veelvoorkomende correcties zijn `aria-label`, `aria-labelledby` (twee keer "l"), `aria-describedby` en `aria-expanded`.
2. Als het attribuut helemaal niet voor hulptechnologie bedoeld is, hernoem het dan naar een `data-`-attribuut, bijvoorbeeld `data-tooltip-position`.
3. Als geen echt attribuut past bij wat je nodig hebt, zoek dan een native HTML-element of een andere ARIA-rol in plaats van er zelf een te verzinnen.
4. Controleer na het hernoemen of de waarde geldig is voor het verbeterde attribuut en of het attribuut op de rol van het element is toegestaan.
5. Let op het probleem in templates en gedeelde componenten, waar één tikfout zich over veel pagina's kan herhalen.

## Voorbeelden

```html incorrect
<input type="search" aria-lable="Producten zoeken">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>Dialoogvenster sluiten</span>
```

```html correct
<input type="search" aria-label="Producten zoeken">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>Dialoogvenster sluiten</span>
```
