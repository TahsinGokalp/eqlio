---
title: Zet alleen lijstitems direct in lijsten
criteria: 1.3.1
---

## Wat het betekent

Een `<ul>`- of `<ol>`-element heeft een direct kindelement dat geen `<li>` is. Lijsten mogen alleen `<li>`-elementen bevatten, plus de niet-weergegeven elementen `<script>` en `<template>`. Al het andere, zoals een `<div>`, een `<p>`, losse tekst of een `<li>` waarvan de rol met ARIA is veranderd, breekt de structuur.

Schermlezers melden een lijst met het aantal items ("lijst, 5 items") en laten mensen van item naar item gaan. Is de structuur gebroken, dan kan het aantal verkeerd zijn, kan sommige content worden overgeslagen of buiten de lijst worden voorgelezen, en werkt het springen tussen items niet meer zoals verwacht.

De controle kijkt alleen naar de opmaakcode. Ze kan niet zien of de content wel een lijst hoort te zijn, dus een persoon moet bevestigen dat de lijststructuur past bij wat er wordt getoond.

## Wie het treft

- Gebruikers van een schermlezer, die op meldingen van lijsten en het aantal items vertrouwen om groepen samenhangende content te begrijpen.
- Gebruikers van een brailleleesregel, voor wie de lijststructuur bepaalt hoe content wordt weergegeven.
- Mensen die een leesmodus of eigen stylesheets gebruiken, die van correcte opmaakcode afhangen.

## Hoe je het oplost

1. Zorg dat elk direct kindelement van `<ul>` en `<ol>` een `<li>` is.
2. Zet omhullende elementen zoals `<div>` binnen het `<li>` in plaats van eromheen.
3. Hoort een kop of opmerking bij de lijst als geheel, zet die dan voor de lijst, niet erin.
4. Verander de rol van een `<li>` of van de lijst zelf niet met `role="presentation"` of een andere rol, tenzij je de betekenis als lijst bewust weghaalt.
5. Zet een framework omhullende elementen rond elk item, stel het dan zo in dat het `<li>` direct wordt weergegeven, of zet de omhulling binnen het item.
6. Is de content niet echt een lijst, gebruik dan andere elementen in plaats van haar in een lijst te dwingen.

## Voorbeelden

```html incorrect
<ul>
  <h3>Openingstijden</h3>
  <div><li>Maandag tot en met vrijdag: 9.00 tot 18.00 uur</li></div>
  <li>Zaterdag: 10.00 tot 14.00 uur</li>
</ul>
```

```html correct
<h3>Openingstijden</h3>
<ul>
  <li>Maandag tot en met vrijdag: 9.00 tot 18.00 uur</li>
  <li>Zaterdag: 10.00 tot 14.00 uur</li>
</ul>
```
