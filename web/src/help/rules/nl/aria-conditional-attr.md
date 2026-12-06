---
title: Gebruik ARIA-attributen alleen waar de rol van het element ze toestaat
criteria: 4.1.2
---

## Wat het betekent

Sommige ARIA-attributen zijn op een element alleen onder bepaalde voorwaarden toegestaan. Deze regel kijkt naar twee veelvoorkomende gevallen:

- Een native selectievakje, `<input type="checkbox">`, heeft een `aria-checked`-waarde die niet overeenkomt met de werkelijke aangevinkte toestand. De browser meldt al of het vakje is aangevinkt, dus `aria-checked` voegt niets toe en geeft hulptechnologie tegenstrijdige informatie als het niet is bijgewerkt.
- Een tabelrij (`<tr>`) in een gewone tabel gebruikt attributen die alleen bij rijen in een boomraster horen, zoals `aria-expanded`, `aria-level`, `aria-posinset` of `aria-setsize`. Rijen in een gewone tabel kunnen niet worden uitgevouwen of genest, dus deze attributen worden daar niet ondersteund.

In beide gevallen kondigt een schermlezer misschien de verkeerde toestand aan, of negeert hij het attribuut, zodat de informatie die de auteur wilde delen nooit aankomt.

## Wie het treft

- Gebruikers van een schermlezer, die misschien "niet aangevinkt" horen bij een vakje dat wel is aangevinkt, of niet merken dat een rij kan worden uitgevouwen.
- Gebruikers van een brailleleesregel, die dezelfde verkeerde of ontbrekende toestand krijgen.
- Gebruikers van spraakbesturing, wier hulpmiddelen bedieningselementen beschrijven op basis van dezelfde informatie.

## Hoe je het oplost

1. Verwijder `aria-checked` van native selectievakjes en laat het `checked`-attribuut en de bijbehorende eigenschap de toestand dragen. Zet voor een "gedeeltelijk aangevinkte" toestand de eigenschap `indeterminate` van het element via script.
2. Als je `aria-checked` om een of andere reden wilt houden, zorg dan dat een script het bijwerkt telkens als het vakje verandert, zodat de twee nooit van elkaar afwijken. Verwijderen is eenvoudiger en veiliger.
3. Bepaal bij tabelrijen die uitvouwen, samenvouwen of genest zijn of de tabel echt een boomraster is. Is dat zo, zet dan `role="treegrid"` op de `<table>` en bied het toetsenbordgedrag dat een boomraster nodig heeft.
4. Is de tabel een gewone datatabel, verwijder dan de attributen voor boomrasters van de rijen en bied het tonen/verbergen aan als knop in een cel, met `aria-expanded` op die knop.
5. De controle meldt de tegenstrijdigheid; een mens moet nog bevestigen dat de overgebleven toestand overeenkomt met wat op het scherm staat.

## Voorbeelden

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">Stuur me de nieuwsbrief</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">Stuur me de nieuwsbrief</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>Facturen 2025</td><td>12 bestanden</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">Facturen 2025</button></td>
    <td>12 bestanden</td>
  </tr>
</table>
```
