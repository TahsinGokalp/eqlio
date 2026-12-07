---
title: Maak scrollbare gebieden bereikbaar met het toetsenbord
criteria: 2.1.1, 2.1.3
---

## Wat het betekent

Een element op de pagina heeft een eigen schuifbalk, omdat de inhoud groter is dan het vak en de `overflow` op `auto` of `scroll` staat. Maar het element zelf en alles erin kunnen geen toetsenbordfocus krijgen.

Muis- en aanraakgebruikers kunnen in het gebied scrollen, maar toetsenbordgebruikers kunnen de focus er niet in zetten, dus de pijltoetsen en Page Down scrollen in plaats daarvan de hele pagina. Content die is afgesneden, kan dan nooit worden gelezen. Sommige browsers maken zulke gebieden inmiddels zelf focusbaar, maar niet allemaal, dus de pagina mag daar niet op rekenen.

## Wie het treft

- Toetsenbordgebruikers, die niet in het gebied kunnen scrollen om de verborgen content te zien.
- Mensen met een motorische beperking die een schakelaar of andere invoer gebruiken die als een toetsenbord werkt.
- Gebruikers van een schermlezer, die misschien niet weten dat het gebied scrolt of wat erin staat.

## Hoe je het oplost

1. Voeg `tabindex="0"` toe aan het scrollende element, zodat toetsenbordgebruikers het de focus kunnen geven en met de pijltoetsen kunnen scrollen.
2. Geef het een naam en een rol, zodat schermlezers melden wat het is, bijvoorbeeld `role="region"` met `aria-label` of met `aria-labelledby` die naar de kop verwijst.
3. Zorg dat de focus-outline op het element duidelijk zichtbaar is.
4. Bevat het gebied links of formuliervelden, controleer dan of het verborgen deel in beeld scrolt wanneer die de focus krijgen; is alle content zo te bereiken, dan is er geen extra tabstop nodig.
5. Vraag je af of het scrollen binnen het gebied wel nodig is. De content met de pagina laten meegroeien, is vaak voor iedereen eenvoudiger.

De controle vindt scrollende gebieden zonder focusbaar element. Ze kan niet zien of elk deel van de content te bereiken is, dus test met het toetsenbord.

## Voorbeelden

```html incorrect
<div style="height: 200px; overflow: auto">
  <p>Algemene voorwaarden …</p>
  <p>Meer tekst die niet past …</p>
</div>
```

```html correct
<h2 id="terms-heading">Algemene voorwaarden</h2>
<div style="height: 200px; overflow: auto" tabindex="0"
     role="region" aria-labelledby="terms-heading">
  <p>Algemene voorwaarden …</p>
  <p>Meer tekst die niet past …</p>
</div>
```
