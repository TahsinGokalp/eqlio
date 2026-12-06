---
title: Zet in beschrijvingslijsten alleen termen en beschrijvingen
criteria: 1.3.1
---

## Wat het betekent

Een `<dl>`-element bevat iets anders dan wat een beschrijvingslijst mag bevatten. Een `<dl>` is een lijst van groepen met naam en waarde: elke groep heeft een of meer `<dt>`-termen, gevolgd door een of meer `<dd>`-beschrijvingen. Direct binnen een `<dl>` mogen alleen `<dt>`- en `<dd>`-elementen staan, `<div>`-elementen die elk één volledige groep omvatten, en `<script>` of `<template>`.

Als een `<p>`, `<span>`, kop of losse tekst direct in de lijst staat, of als een `<dd>` vóór elke `<dt>` komt, is de structuur kapot. Hulptechnologie meldt dan misschien het verkeerde aantal items, slaat content over of kan termen niet aan hun beschrijvingen koppelen.

De automatische controle kijkt naar de structuur van de markup. Ze kan niet beoordelen of een beschrijvingslijst überhaupt de juiste keuze is; een mens moet bepalen of de content echt een reeks termen en waarden is.

## Wie het treft

- Gebruikers van een schermlezer, die de structuur van de lijst nodig hebben om te horen hoeveel items er zijn en welke beschrijving bij welke term hoort.
- Gebruikers van een brailleleesregel, die dezelfde structuur in een andere vorm krijgen.
- Mensen die lees- of herformatteringshulpmiddelen gebruiken die van correcte markup afhangen.

## Hoe je het oplost

1. Zorg dat elk kind van de `<dl>` een `<dt>`, een `<dd>`, een `<div>`, een `<script>` of een `<template>` is.
2. Zet elke groep in de juiste volgorde: eerst de `<dt>`-term of -termen, dan de `<dd>`-beschrijving of -beschrijvingen.
3. Zet koppen, alinea's en andere content buiten de `<dl>`, of binnen een `<dd>`.
4. Als je een wrapper nodig hebt voor de opmaak, gebruik dan een `<div>` rond precies één groep, en zet daar alleen `<dt>`- en `<dd>`-elementen in.
5. Als de content geen reeks termen en waarden is, gebruik dan een gewone lijst of alinea's.

## Voorbeelden

```html incorrect
<dl>
  <h3>Verzending</h3>
  <dd>2 tot 4 werkdagen</dd>
  <dt>Levertijd</dt>
  <span>Retourneren: 30 dagen</span>
</dl>
```

```html correct
<h3>Verzending</h3>
<dl>
  <dt>Levertijd</dt>
  <dd>2 tot 4 werkdagen</dd>
  <div><dt>Retourneren</dt><dd>30 dagen</dd></div>
</dl>
```
