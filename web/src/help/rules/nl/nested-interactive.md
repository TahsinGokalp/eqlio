---
title: Zet geen bedieningselement in een ander bedieningselement
criteria: 4.1.2
---

## Wat het betekent

Een interactief element, zoals een knop, bevat een ander element dat toetsenbordfocus kan krijgen, zoals een link, een formulierveld of iets met `tabindex`. Sommige rollen, waaronder `button`, `checkbox`, `tab`, `switch` en `img`, behandelen hun inhoud als gewone tekst. Hulptechnologie leest ze als één geheel, dus het bedieningselement erin is voor haar verborgen.

Het gevolg is een focusstop die een schermlezer zonder naam of met een verwarrende naam meldt, of een bedieningselement dat helemaal niet te bereiken of te gebruiken is. Een klik kan ook beide bedieningselementen tegelijk activeren, zodat de uitkomst moeilijk te voorspellen is.

## Wie het treft

- Gebruikers van een schermlezer, die misschien een bedieningselement zonder naam horen of het binnenste bedieningselement helemaal niet horen.
- Toetsenbordgebruikers, die extra of onverwachte tabstops tegenkomen.
- Gebruikers van spraakbesturing, die het binnenste bedieningselement niet bij naam kunnen aanspreken.
- Mensen die een schakelaar gebruiken en elke focusstop langs moeten.

## Hoe je het oplost

1. Zoek het buitenste bedieningselement en het focusbare element erin.
2. Haal het binnenste bedieningselement eruit, zodat de twee naast elkaar staan, elk met een eigen naam.
3. Moet het hele gebied als één bedieningselement werken, houd dan één bedieningselement en maak van het binnenste element gewone inhoud (vervang bijvoorbeeld een geneste link door tekst).
4. Hoeft het binnenste element alleen met de muis klikbaar te zijn, verwijder dan de `tabindex` en handel de klik af op het buitenste bedieningselement.
5. Is een kaart een link maar bevat ze ook knoppen, maak dan alleen de kop een link en zet de andere bedieningselementen ernaast.

De controle vindt nesting in de opmaakcode. Een persoon moet nog beslissen welk van de twee bedieningselementen het ontwerp echt nodig heeft.

## Voorbeelden

```html incorrect
<button type="button">
  Rapport downloaden
  <a href="/help/reports">Wat is dit?</a>
</button>
```

```html correct
<button type="button">Rapport downloaden</button>
<a href="/help/reports">Wat is dit?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  Ik ga akkoord met de <a href="/terms">voorwaarden</a>
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Ik ga akkoord met de voorwaarden</label>
<a href="/terms">Lees de voorwaarden</a>
```
