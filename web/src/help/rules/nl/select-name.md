---
title: Geef elke vervolgkeuzelijst een label
criteria: 4.1.2
---

## Wat het betekent

Een `<select>`-element heeft geen toegankelijke naam. Er is geen `<label>` aan gekoppeld, en het heeft geen `aria-label` of `aria-labelledby`. Een schermlezer meldt een keuzelijst en de geselecteerde optie, maar niet waar de keuze voor is.

Een ziende gebruiker raadt het doel misschien uit tekst in de buurt of uit de eerste optie, zoals "Kies…". Hulptechnologie legt dat verband niet, en de eerste optie verdwijnt uit beeld zodra er iets anders is geselecteerd.

## Wie het treft

- Gebruikers van een schermlezer, die een lijst horen zonder uitleg waar die voor is.
- Gebruikers van spraakbesturing, die een zichtbaar label nodig hebben om uit te spreken om het veld te selecteren.
- Mensen met een cognitieve beperking, die baat hebben bij een duidelijk label dat blijft staan.
- Muis- en aanraakgebruikers, die op een echt `<label>` kunnen klikken om het veld de focus te geven.

## Hoe je het oplost

1. Voeg een zichtbaar `<label>` toe met een `for`-attribuut dat overeenkomt met de `id` van de `<select>`, of zet de `<select>` binnen het `<label>`.
2. Heeft het ontwerp zichtbare tekst die als label dient, zoals een kolomkop van een tabel, laat `aria-labelledby` daar dan naar verwijzen.
3. Gebruik `aria-label` alleen wanneer er echt geen ruimte is voor zichtbare tekst, en maak het doel uit de context duidelijk.
4. Vertrouw niet op een plaatshouderoptie zoals "Selecteer…" of op `title` als enige label.
5. Houd de labeltekst kort en laat hem overeenkomen met wat mensen zien, zodat gebruikers van spraakbesturing hem kunnen uitspreken.

De controle kan zien of er een naam is. Ze kan niet zien of de naam duidelijk is; een persoon moet dat beoordelen.

## Voorbeelden

```html incorrect
<p>Land</p>
<select id="country">
  <option value="">Kies…</option>
  <option value="de">Duitsland</option>
</select>
```

```html correct
<label for="country">Land</label>
<select id="country">
  <option value="">Kies…</option>
  <option value="de">Duitsland</option>
</select>
```
