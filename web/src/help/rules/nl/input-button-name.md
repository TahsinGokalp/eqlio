---
title: Geef invoerknoppen een tekstlabel
criteria: 4.1.2
---

## Wat het betekent

Een `<input>` van het type `button`, `submit` of `reset` heeft geen toegankelijke naam. Bij deze knoppen komt het zichtbare label uit het `value`-attribuut. Een input met `type="button"` zonder `value`, of met een lege, verschijnt als een lege knop, en hulptechnologie meldt alleen "knop", zonder te zeggen wat die doet.

Submit- en reset-inputs krijgen een standaardlabel van de browser ("Verzenden", "Opnieuw instellen") als `value` ontbreekt, dus die slagen meestal. De regel meldt ze toch wanneer `value=""` uitdrukkelijk is ingesteld, want dat verwijdert dat standaardlabel.

De controle kan zien of er een naam is. Ze kan niet zien of "Ga" of "OK" in de context duidelijk genoeg is; een persoon moet het label lezen naast het formulier waar het bij hoort.

## Wie het treft

- Gebruikers van een schermlezer, die "knop" horen zonder aanwijzing wat die gaat doen.
- Gebruikers van spraakbesturing, die een naam nodig hebben om uit te spreken om de knop in te drukken.
- Ziende gebruikers, die een leeg of onduidelijk bedieningselement zien als de `value` ontbreekt.
- Mensen met een cognitieve beperking, die op duidelijke, specifieke labels vertrouwen.

## Hoe je het oplost

1. Voeg een `value`-attribuut toe dat zegt wat de knop doet: `value="Zoeken"`, `value="In winkelwagen"`.
2. Kies liever een specifiek werkwoord dan een algemeen; "Bericht verzenden" is duidelijker dan "Verzenden".
3. Heb je een pictogram of complexere inhoud nodig, gebruik dan een `<button>`-element, dat tekst en afbeeldingen kan bevatten.
4. Gebruik `aria-label` alleen als er geen manier is om de knop zichtbare tekst te geven, en houd het in lijn met een getoond pictogram.
5. Verwijder `value=""` van submit- en reset-inputs, tenzij je het door echte tekst vervangt.
6. Vermijd `type="reset"` waar het kan; die knop is makkelijk per ongeluk in te drukken en wist de invoer van de gebruiker.

## Voorbeelden

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Filters toepassen" onclick="applyFilters()">
<input type="submit" value="Bericht verzenden">
```
