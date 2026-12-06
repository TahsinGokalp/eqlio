---
title: Vervang verouderde ARIA-rollen door actuele
criteria: 4.1.2
---

## Wat het betekent

Een element gebruikt een `role`-waarde die de ARIA-specificaties als verouderd hebben aangemerkt. Verouderde rollen staan nog in de lijst voor achterwaartse compatibiliteit, maar auteurs wordt aangeraden ze niet te gebruiken, en browsers en hulptechnologie kunnen de ondersteuning ervan stoppen of hebben ze nooit goed ondersteund. Voorbeelden zijn `directory` en de rollen voor digitale publicaties `doc-biblioentry` en `doc-endnote`.

Een verouderde rol wordt misschien als iets vaags aangekondigd, of genegeerd, zodat het element wordt behandeld alsof het geen rol heeft. In beide gevallen komt de structuur die de auteur bedoelde, zoals een lijst met items, niet betrouwbaar over.

De controle herkent rollen die verouderd zijn in de specificaties die ze kent. Een rol kan in een latere versie verouderd raken, dus het loont om de actuele specificatie te raadplegen als je nieuwe componenten bouwt.

## Wie het treft

- Gebruikers van een schermlezer, die misschien niet horen dat een reeks items een lijst is of hoeveel items erin staan.
- Gebruikers van een brailleleesregel, die dezelfde structurele aanwijzingen verliezen.
- Mensen die per type element navigeren, bijvoorbeeld van lijst naar lijst springen.

## Hoe je het oplost

1. Gebruik voor `role="directory"` een gewone lijst: een `<ul>` of `<ol>` met `<li>`-items, of `role="list"` en `role="listitem"` als je geen native elementen kunt gebruiken.
2. Verwijder bij `doc-endnote`-items de rol van elke noot en zet de noten als lijstitems in een lijst binnen de container met `role="doc-endnotes"`.
3. Doe bij `doc-biblioentry`-items hetzelfde binnen een container met `role="doc-bibliography"`: lijstitems in een lijst.
4. Als een rol alleen is toegevoegd als haakje voor opmaak of scripts, gebruik dan een class of een data-attribuut.
5. Controleer het resultaat met een schermlezer om te bevestigen dat de lijst en het aantal items worden aangekondigd.

## Voorbeelden

```html incorrect
<ul role="directory">
  <li><a href="#intro">Inleiding</a></li>
  <li><a href="#setup">Installatie</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Inleiding</a></li>
  <li><a href="#setup">Installatie</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">Enquêtegegevens uit 2024.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">Enquêtegegevens uit 2024.</li>
  </ol>
</section>
```
