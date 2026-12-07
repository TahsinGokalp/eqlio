---
title: Geef elke pagina een titel
criteria: 2.4.2
---

## Wat het betekent

De pagina heeft geen `<title>`-element in de `<head>`, of de titel is leeg. De titel is het eerste wat een schermlezer aankondigt als een pagina laadt, en het is de tekst die in browsertabbladen, de geschiedenis, bladwijzers en zoekresultaten staat.

Zonder titel weten mensen niet op welke pagina ze zijn beland en kunnen ze open tabbladen niet uit elkaar houden. Browsers vallen terug op het adres, wat zelden helpt.

De automatische controle bevestigt dat er een niet-lege titel is. Ze kan niet beoordelen of de titel de pagina beschrijft. Een titel zoals "Naamloos", "Home" op elke pagina of overal dezelfde sitenaam komt door de controle, maar laat gebruikers nog steeds raden. Controleer in single-page-applicaties ook of de titel verandert als de weergave verandert.

## Wie het treft

- Gebruikers van een schermlezer, die de titel als eerste horen en hem gebruiken om te bevestigen waar ze zijn.
- Mensen met een cognitieve beperking of geheugenproblemen, die duidelijke titels nodig hebben om tabbladen en pagina's bij te houden.
- Mensen met veel open tabbladen, onder wie toetsenbordgebruikers en gebruikers van een schermvergroter, die op titel tussen tabbladen wisselen.

## Hoe je het oplost

1. Zet op elke pagina één `<title>`-element in de `<head>`.
2. Beschrijf eerst de eigen inhoud van de pagina en dan de sitenaam: "Bestelgeschiedenis – Bakkerij Northwind".
3. Maak elke titel uniek binnen de site, zodat pagina's in de geschiedenis en bladwijzers uit elkaar te houden zijn.
4. Neem een belangrijke toestand op waar dat helpt, zoals "Fout: Afrekenen" na een mislukte verzending, of het stapnummer in een formulier met meerdere stappen.
5. Werk in een single-page-applicatie `document.title` bij telkens als de weergave verandert.
6. Houd titels beknopt; tabbladen en zoekresultaten korten lange titels in.

## Voorbeelden

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Bestelgeschiedenis – Bakkerij Northwind</title>
</head>
```
