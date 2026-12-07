---
title: Plaats widget-items in de container waar ze bij horen
criteria: 1.3.1
---

## Wat het betekent

Een element heeft een `role` die alleen zin heeft binnen een bepaald soort container, maar het staat niet in zo'n container. Zo moet een `tab` in een `tablist` staan, een `option` in een `listbox` of in een `group` daarbinnen, een `listitem` in een `list`, een `menuitem` in een `menu` of `menubar`, een `treeitem` in een `tree`, en een `row` in een `table`, `grid`, `treegrid` of `rowgroup`.

Het item en zijn container werken als één geheel. Hulptechnologie gebruikt de container om te melden hoeveel items er zijn, waar het huidige item in de reeks staat en met welke toetsen je ertussen beweegt. Een los item wordt misschien zonder die context aangekondigd, met de verkeerde rol, of helemaal niet als interactief element.

De controle zoekt de vereiste container tussen de voorouders van het item. Ze kan niet beoordelen of de widget als geheel zich gedraagt zoals de rollen beloven, dus testen met toetsenbord en schermlezer blijft nodig.

## Wie het treft

- Gebruikers van een schermlezer, die posities zoals "tabblad 2 van 4" missen en de items misschien niet herkennen als delen van één bedieningselement.
- Gebruikers van een brailleleesregel, om dezelfde reden.
- Toetsenbordgebruikers, als het verwachte gedrag van de pijltoetsen aan de container is gekoppeld.

## Hoe je het oplost

1. Zet de items in een element met de vereiste containerrol, zoals `role="tablist"` rond een reeks tabbladen.
2. Kijk of er elementen tussen staan die een eigen rol toevoegen, zoals een `<ul>` of `<li>`, en verwijder die rol of geef ze `role="none"`, zodat de relatie niet wordt verbroken.
3. Als items in een andere component worden weergegeven dan hun container, zorg dan dat ze in de uiteindelijke markup nog correct genest zijn.
4. Als het element niet echt deel uitmaakt van zo'n widget, verwijder dan de rol en gebruik gewone HTML.
5. Geef de container een naam, bijvoorbeeld met `aria-label`, als er meer dan één vergelijkbare widget op de pagina staat.

## Voorbeelden

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Overzicht</button>
  <button role="tab" aria-selected="false">Recensies</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Productgegevens">
  <button role="tab" aria-selected="true">Overzicht</button>
  <button role="tab" aria-selected="false">Recensies</button>
</div>
```
