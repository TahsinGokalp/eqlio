---
title: Zet het juiste soort items in samengestelde widgets en lijsten
criteria: 1.3.1
---

## Wat het betekent

Een element heeft een `role` die bepaalde kindrollen verwacht, maar de inhoud komt daar niet mee overeen. Sommige rollen hebben alleen zin als container voor specifieke items: een `list` bevat `listitem`-elementen, een `listbox` bevat `option`-elementen, een `tablist` bevat `tab`-elementen, een `menu` bevat menu-items, een `tree` bevat `treeitem`-elementen, en een `table` of `grid` bevat rijen. Hier bevat de container geen van de verwachte items, of staan er direct elementen met andere rollen in.

Hulptechnologie gebruikt deze structuur om te zeggen hoeveel items er zijn, welk item is geselecteerd en hoe je ertussen beweegt. Als de structuur kapot is, kondigt een schermlezer misschien "lijst, 0 items" aan, vindt hij de opties helemaal niet, of werkt het toetsenbordgedrag dat gebruikers verwachten niet.

De controle onderzoekt de rollen in de markup. Ze kan niet beoordelen of items die later via script worden toegevoegd de container correct vullen, dus test de widget in elke toestand.

## Wie het treft

- Gebruikers van een schermlezer, die het aantal items, de positie en de selectie niet meer horen.
- Gebruikers van een brailleleesregel, om dezelfde reden.
- Toetsenbordgebruikers van hulptechnologie die de structuur gebruikt om tussen items te bewegen.

## Hoe je het oplost

1. Zoek op welke kindrollen de rol van de container vereist, en geef elk item die rol, zoals `role="option"` binnen een `listbox`.
2. Verwijder elk element tussen de container en zijn items dat een eigen rol toevoegt. Een veelvoorkomend geval is een `<li>` binnen `role="tablist"`: de `<li>` houdt zijn rol als lijstitem, dus markeer hem met `role="none"` of herstructureer de markup.
3. Zet koppen, knoppen en andere content die er niet bij hoort buiten de container.
4. Als de container bewust leeg is terwijl content laadt, overweeg dan `aria-busy="true"` toe te voegen en hem te vullen voordat hij wordt getoond.
5. Als het element zich niet echt als die widget gedraagt, verwijder dan de rol en gebruik gewone HTML.

## Voorbeelden

```html incorrect
<div role="listbox" tabindex="0" aria-label="Maat">
  <div>Klein</div>
  <div>Middel</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Maat">
  <div role="option" aria-selected="true">Klein</div>
  <div role="option" aria-selected="false">Middel</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Overzicht</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Overzicht</button></li>
</ul>
```
