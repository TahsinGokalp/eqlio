---
title: Geef eigen knoppen, links en menu-items een naam
criteria: 4.1.2
---

## Wat het betekent

Een element met `role="button"`, `role="link"` of `role="menuitem"` heeft geen toegankelijke naam. Dit zijn eigen bedieningselementen, gebouwd van elementen zoals `<div>` of `<span>`. Omdat het geen native knoppen of links zijn, krijgen ze alleen een naam uit hun tekstinhoud, `aria-label`, `aria-labelledby` of `title`, en hier levert geen daarvan iets bruikbaars op.

Een veelvoorkomende oorzaak is een bedieningselement met alleen een pictogram: de zichtbare inhoud is een SVG of een teken uit een pictogramlettertype, dus er is geen tekst die hulptechnologie kan voorlezen. Een schermlezer kondigt dan alleen "knop" of "link" aan, en de gebruiker moet raden wat het doet.

De controle vindt een bedieningselement zonder naam. Ze kan niet beoordelen of een gevonden naam duidelijk en juist is, dus daar moet nog een mens naar kijken.

## Wie het treft

- Gebruikers van een schermlezer, die de rol horen zonder enige aanwijzing over wat het bedieningselement doet.
- Gebruikers van spraakbesturing, die een bedieningselement dat ze niet kunnen noemen niet kunnen activeren.
- Mensen die de lijst met links en knoppen van de browser of hulptechnologie gebruiken om door een pagina te navigeren.

## Hoe je het oplost

1. Vervang het eigen bedieningselement waar mogelijk door een native `<button>` of `<a href>`. Die krijgen toetsenbordondersteuning en de juiste rol vanzelf, al hebben ze nog steeds een naam nodig.
2. Als het bedieningselement zichtbare tekst heeft, zorg dan dat het echte tekst in het element is en niet verborgen voor hulptechnologie.
3. Voeg bij een bedieningselement met alleen een pictogram een `aria-label` toe die zegt wat het doet ("Sluiten", "Volgende pagina"), of zet er visueel verborgen tekst in.
4. Als er elders al een zichtbaar label is, verwijs er dan naar met `aria-labelledby`.
5. Markeer het decoratieve pictogram zelf met `aria-hidden="true"`, zodat het geen ruis toevoegt.
6. Gebruik de actie of de bestemming als naam, niet een beschrijving van het pictogram: "Zoeken", niet "Vergrootglas".

## Voorbeelden

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Sluiten">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Help</span>
```
