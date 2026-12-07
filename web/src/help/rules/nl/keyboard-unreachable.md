---
title: Maak klikbare elementen bereikbaar met het toetsenbord
criteria: 2.1.1
---

## Wat het betekent

Alles wat met een muis kan, moet ook met het toetsenbord kunnen. Een `<div>` of `<span>` die op klikken reageert, ziet eruit als een knop, maar de browser laat de toetsenbordfocus er niet bij, dus toetsenbordgebruikers kunnen hem niet gebruiken.

De controle meldt elementen ter beoordeling die klikbaar lijken, omdat ze een aanwijzercursor of een `onclick`-attribuut hebben, maar geen toetsenbordfocus kunnen krijgen en niets bevatten wat dat wel kan. Ze meldt nooit een fout: een aanwijzercursor alleen bewijst niet dat het element iets doet, en dezelfde actie kan ook op een andere manier beschikbaar zijn.

Klikhandlers die met scripts zijn toegevoegd, zijn vanaf de pagina niet te zien, dus de controle kan elementen missen. Probeer de pagina met het toetsenbord om ze te vinden.

## Wie het treft

- Toetsenbordgebruikers, die het bedieningselement niet kunnen bereiken of activeren.
- Mensen die een schakelaar of andere invoer gebruiken die als een toetsenbord werkt.
- Gebruikers van een schermlezer, die niet te horen krijgen dat het element een bedieningselement is.
- Gebruikers van spraakbesturing, die het element misschien niet kunnen benoemen.

## Hoe je het oplost

1. Gebruik een `<button>` voor acties en een `<a href>` voor links. Die kunnen de focus krijgen en werken zonder extra code met Enter en spatie.
2. Moet je een eigen bedieningselement bouwen, geef het dan `tabindex="0"`, een passende `role` (zoals `role="button"`) en toetsafhandeling voor Enter en spatie.
3. Geef het bedieningselement een zichtbare focusindicator en een toegankelijke naam.
4. Haal de aanwijzercursor weg bij elementen die niets doen als je erop klikt.

## Voorbeelden

```html incorrect
<div class="add-to-cart" onclick="addToCart()">In winkelwagen</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">In winkelwagen</button>
```
