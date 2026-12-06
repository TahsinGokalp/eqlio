---
title: Gebruik alleen geldige waarden voor ARIA-rollen
criteria: 4.1.2
---

## Wat het betekent

Een element heeft een `role`-attribuut waarvan de waarde geen echte, bruikbare ARIA-rol is. Dat kan een tikfout zijn (`navgation`), een verzonnen waarde (`nav`, `card`, `tooltip-trigger`) of een abstracte rol. Abstracte rollen zoals `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` en `composite` bestaan alleen om de specificatie te ordenen; auteurs mogen ze niet op elementen zetten.

Browsers negeren rolwaarden die ze niet herkennen. Als geen van de waarden in het attribuut geldig is, valt het element terug op zijn native rol, of bij een `<div>` of `<span>` op helemaal geen betekenisvolle rol. De auteur wilde waarschijnlijk een landmark, een widget of een andere structuur, en gebruikers van hulptechnologie krijgen die nooit.

De controle bevestigt dat elke rolwaarde een geldige, niet-abstracte rol is. Ze kan niet beoordelen of de rol die je kiest de juiste is voor het element, dus daar blijft je eigen oordeel nodig.

## Wie het treft

- Gebruikers van een schermlezer, die landmarks voor navigatie verliezen of bedieningselementen zonder de bedoelde rol horen.
- Gebruikers van een brailleleesregel, die dezelfde ontbrekende informatie krijgen.
- Gebruikers van spraakbesturing, wier opdrachten ervan afhangen dat bekend is wat voor bedieningselement een element is.

## Hoe je het oplost

1. Controleer de spelling aan de hand van de lijst met rollen in de ARIA-specificatie. Rolwaarden zijn in kleine letters.
2. Vervang verzonnen of abstracte waarden door de concrete rol die je nodig hebt, zoals `navigation`, `button` of `tabpanel`.
3. Nog beter: gebruik het native element dat de rol al heeft: `<nav>`, `<button>`, `<main>`, `<header>` enzovoort.
4. Als de waarde alleen een haakje voor opmaak of scripts was, verplaats die dan naar een class of een data-attribuut.
5. Als je meerdere rollen als terugvaloptie opgeeft, zorg dan dat in elk geval de eerste geldig is en breed wordt ondersteund.

## Voorbeelden

```html incorrect
<div role="nav">
  <a href="/">Home</a>
  <a href="/blog">Blog</a>
</div>
<div role="input" contenteditable="true" aria-label="Reactie"></div>
```

```html correct
<nav>
  <a href="/">Home</a>
  <a href="/blog">Blog</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Reactie"></div>
```
