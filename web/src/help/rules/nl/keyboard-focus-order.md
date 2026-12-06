---
title: Laat de tabvolgorde de visuele volgorde volgen
criteria: 2.4.3
---

## Wat het betekent

Wanneer iemand op Tab drukt, moet de focus door de pagina gaan in een volgorde die bij de betekenis past, meestal de volgorde waarin de content wordt gelezen. Springt de focus heen en weer, dan raken mensen kwijt waar ze zijn en missen ze misschien delen van de pagina.

Tijdens de scan drukt een echte browser met Tab door de pagina. De controle meldt nooit een fout, alleen elementen ter beoordeling: wanneer de focus meer dan een halve schermhoogte terug omhoog springt, en wanneer een element een positieve `tabindex` heeft. Stops in vaste of sticky elementen, zoals een sticky header, tellen niet mee voor de sprongen.

Niet elke sprong is een probleem: de focus kan terecht terug omhoog gaan naar een zijbalk, of naar de volgende kolom van een lay-out. Een persoon moet beslissen of de volgorde nog logisch is, dus druk zelf met Tab door de gemelde plekken.

## Wie het treft

- Toetsenbordgebruikers, die verwachten dat de focus in leesvolgorde beweegt.
- Gebruikers van een schermvergroter, die maar een deel van het scherm zien en kwijtraken waar ze zijn als de focus springt.
- Gebruikers van een schermlezer, voor wie de volgorde van de code bepaalt in welke volgorde de pagina wordt voorgelezen.
- Mensen met aandachts- of geheugenproblemen.

## Hoe je het oplost

1. Zet de elementen in de code in dezelfde volgorde als waarin ze op het scherm verschijnen.
2. Gebruik geen positieve `tabindex` (zoals `tabindex="1"`). Gebruik `tabindex="0"` of helemaal geen `tabindex`, en verander in plaats daarvan de volgorde van de code.
3. Vermijd CSS die de visuele volgorde zo verandert dat de betekenis verandert, zoals `order`, `flex-direction: row-reverse` of absolute positionering.
4. Druk met Tab door de pagina en controleer of de volgorde logisch is.

## Voorbeelden

```html incorrect
<form>
  <label for="name">Naam</label>
  <input id="name" tabindex="2">
  <label for="email">E-mail</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Verzenden</button>
</form>
```

```html correct
<form>
  <label for="name">Naam</label>
  <input id="name">
  <label for="email">E-mail</label>
  <input id="email">
  <button>Verzenden</button>
</form>
```
