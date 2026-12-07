---
title: Plaats termen en beschrijvingen in een beschrijvingslijst
criteria: 1.3.1
---

## Wat het betekent

Een `<dt>`- of `<dd>`-element staat niet in een `<dl>`. Deze elementen hebben alleen betekenis als onderdelen van een beschrijvingslijst: `<dt>` benoemt een term en `<dd>` geeft de beschrijving of waarde ervan. Buiten een `<dl>` zijn ze ongeldig, en browsers stellen ze niet beschikbaar als lijstitems, dus de koppeling tussen elke term en zijn beschrijving gaat verloren.

Een `<div>` rond een term en zijn beschrijving is toegestaan, maar alleen als die `<div>` zelf een direct kind van een `<dl>` is. Dit probleem ontstaat vaak als een component `<dt>`- en `<dd>`-paren uitvoert en de omringende `<dl>` ontbreekt of door een ander element is vervangen.

De automatische controle vindt de verkeerd geplaatste elementen. Ze kan niet beslissen of je een beschrijvingslijst of iets anders bedoelde; dat is een oordeel over de content.

## Wie het treft

- Gebruikers van een schermlezer, die niet meer horen dat de content een lijst is, hoeveel items die heeft of welke waarde bij welke term hoort.
- Gebruikers van een brailleleesregel, die dezelfde structuur verliezen.
- Mensen die hulpmiddelen gebruiken die pagina's anders opmaken of vereenvoudigen, en die van geldige markup afhangen.

## Hoe je het oplost

1. Zet de `<dt>`- en `<dd>`-elementen in een `<dl>`.
2. Als je een `<div>` gebruikt om een paar te groeperen voor de opmaak, zorg dan dat die `<div>` direct in de `<dl>` staat en alleen `<dt>`- en `<dd>`-elementen bevat.
3. Controleer templates en componenten die paren los uitvoeren, en voeg de `<dl>` toe in het bovenliggende element dat ze weergeeft.
4. Als de content niet echt een reeks termen en beschrijvingen is, vervang `<dt>` en `<dd>` dan door koppen en alinea's, of door een gewone lijst.

## Voorbeelden

```html incorrect
<div class="specs">
  <dt>Gewicht</dt>
  <dd>1,2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Gewicht</dt>
  <dd>1,2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Kleur</dt><dd>Bosgroen</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Kleur</dt><dd>Bosgroen</dd></div>
</dl>
```
