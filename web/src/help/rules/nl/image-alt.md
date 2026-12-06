---
title: Geef elke afbeelding een tekstalternatief
criteria: 1.1.1
---

## Wat het betekent

Een `<img>`-element heeft geen tekstalternatief dat hulptechnologie kan lezen: het heeft geen `alt`-attribuut, en ook geen `aria-label`, `aria-labelledby` of `title`. Zonder alternatief valt een schermlezer terug op de bestandsnaam, of slaat hij de afbeelding over en laat hij een gat achter dat de gebruiker niet kan zien.

Elke afbeelding vraagt om een keuze. Draagt ze informatie, dan zegt het alternatief wat die informatie is. Is ze alleen decoratie, dan vertelt een lege `alt=""` hulptechnologie dat ze die mag overslaan.

## Wie het treft

- Blinde en slechtziende mensen die een schermlezer of brailleleesregel gebruiken.
- Mensen die surfen met afbeeldingen uitgeschakeld, of met een trage verbinding waarbij afbeeldingen niet laden.
- Gebruikers van spraakbesturing, die een naam nodig hebben om uit te spreken wanneer een afbeelding een link of knop is.

## Hoe je het oplost

1. Voeg een `alt`-attribuut toe aan elke `<img>`.
2. Beschrijf bij een informatieve afbeelding in een korte zin het doel, niet het uiterlijk: "Bedrijfslogo" is minder nuttig dan de naam van het bedrijf.
3. Beschrijf bij een afbeelding in een link of knop zonder andere tekst waar de link heen gaat of wat de knop doet.
4. Gebruik bij een puur decoratieve afbeelding `alt=""` (zonder spatie tussen de aanhalingstekens), of verplaats de afbeelding naar CSS.
5. Begin niet met "Afbeelding van" of "Foto van"; schermlezers melden al dat het een afbeelding is.
6. Heeft een grafiek of diagram meer dan een zin nodig, houd `alt` dan kort en geef de volledige beschrijving in de tekst ernaast.

## Voorbeelden

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Bakkerij Northwind">
<a href="/cart"><img src="/icons/cart.svg" alt="Winkelwagen"></a>
<img src="/images/divider.png" alt="">
```
