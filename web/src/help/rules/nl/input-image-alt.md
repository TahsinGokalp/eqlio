---
title: Geef afbeeldingsknoppen een alt-tekst die zegt wat ze doen
criteria: 1.1.1, 4.1.2
---

## Wat het betekent

Een `<input type="image">` heeft geen tekstalternatief. Dit soort input is een verzendknop die met een afbeelding wordt getekend, dus de afbeelding is het enige label dat hij heeft. Zonder `alt`-attribuut (of `aria-label` of `aria-labelledby`) heeft hulptechnologie niets te melden behalve "knop", of leest ze de bestandsnaam van de afbeelding voor.

Omdat de afbeelding als knop werkt, moet de alt-tekst de actie beschrijven, niet de afbeelding. Een vergrootglaspictogram moet worden gemeld als "Zoeken", niet als "Vergrootglas".

De controle kan een ontbrekend of leeg alternatief vinden. Ze kan niet beoordelen of de tekst past bij wat de knop echt doet, dus een persoon moet die nakijken.

## Wie het treft

- Blinde en slechtziende mensen die een schermlezer of brailleleesregel gebruiken.
- Gebruikers van spraakbesturing, die een naam nodig hebben om uit te spreken om de knop te activeren.
- Mensen die surfen met afbeeldingen uitgeschakeld, of bij wie afbeeldingen niet laden, die anders een leeg bedieningselement zien.
- Mensen met een cognitieve beperking, die baat hebben bij een duidelijk actiewoord.

## Hoe je het oplost

1. Voeg een `alt`-attribuut toe aan elke `<input type="image">`.
2. Beschrijf de actie die de knop uitvoert: "Zoeken", "Inloggen", "Naar afrekenen".
3. Bevat de afbeelding tekst, neem die tekst dan op in `alt`.
4. Gebruik geen `alt=""`. Anders dan een decoratieve afbeelding heeft een afbeeldingsknop altijd een naam nodig, omdat het een bedieningselement is.
5. Overweeg een `<button type="submit">` met een `<img>` of inline SVG erin; die is makkelijker op te maken en te labelen.

## Voorbeelden

```html incorrect
<form action="/search">
  <input type="search" name="q" aria-label="Zoektermen">
  <input type="image" src="/icons/magnifier.svg">
</form>
```

```html correct
<form action="/search">
  <input type="search" name="q" aria-label="Zoektermen">
  <input type="image" src="/icons/magnifier.svg" alt="Zoeken">
</form>
```
