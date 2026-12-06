---
title: Zet lijstitems in een lijst
criteria: 1.3.1
---

## Wat het betekent

Een `<li>`-element staat niet in een `<ul>`-, `<ol>`- of `<menu>`-element (of in een element met `role="list"`). Een lijstitem heeft alleen betekenis als deel van een lijst. Los kan de browser nog wel een opsommingsteken tekenen, maar hulptechnologie weet niet bij welke lijst het hoort, hoeveel items er zijn, of waar de lijst begint en eindigt.

Dit gebeurt vaak wanneer lijstitems over componenten zijn verdeeld, wanneer een omhullende `<div>` het lijstelement vervangt, of wanneer de rol van de bovenliggende lijst met ARIA is veranderd, bijvoorbeeld `<ul role="navigation">`.

De controle bevestigt het bovenliggende element. Ze kan niet zien of een reeks items zo is gegroepeerd als het visuele ontwerp suggereert, dus een persoon moet bekijken hoe de items worden getoond.

## Wie het treft

- Gebruikers van een schermlezer, die anders "lijst, 4 items" zouden horen en van item naar item zouden kunnen gaan.
- Gebruikers van een brailleleesregel, bij wie de uitvoer op de lijststructuur steunt.
- Mensen die een leesmodus of eigen stylesheets gebruiken, die op correcte opmaakcode steunen om content in te delen.

## Hoe je het oplost

1. Zet de `<li>`-elementen in een `<ul>` (voor items zonder volgorde) of een `<ol>` (wanneer de volgorde ertoe doet).
2. Geeft een component losse `<li>`-elementen weer, zorg dan dat de bovenliggende component het lijstelement eromheen weergeeft.
3. Overschrijf de rol van de bovenliggende lijst niet. Heb je een navigatie-landmark nodig, zet de lijst dan in een `<nav>`-element in plaats van de lijst `role="navigation"` te geven.
4. Hoort het item helemaal niet bij een lijst, vervang het `<li>` dan door een passender element, zoals een `<p>` of `<div>`.
5. Haal je opsommingstekens met CSS weg, houd dan de opmaakcode van de lijst; sommige browsers laten de lijstbetekenis vallen bij `list-style: none`, dus `role="list"` op de `<ul>` kan helpen.

## Voorbeelden

```html incorrect
<div class="menu">
  <li><a href="/">Home</a></li>
  <li><a href="/contact">Contact</a></li>
</div>
```

```html correct
<nav aria-label="Hoofdmenu">
  <ul class="menu">
    <li><a href="/">Home</a></li>
    <li><a href="/contact">Contact</a></li>
  </ul>
</nav>
```
