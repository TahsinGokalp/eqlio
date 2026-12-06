---
title: Gebruik één label-element per formulierveld
criteria: 3.3.2
---

## Wat het betekent

Een formulierveld is verbonden met meer dan één `<label>`-element, via meerdere `<label for>`-elementen met hetzelfde doel of via een combinatie van een omringend `<label>` en een `<label for>`. Browsers en hulptechnologieën gaan hier niet consequent mee om: sommige lezen alle labels voor, sommige alleen het eerste en sommige alleen het laatste. Gebruikers horen dan misschien een onvolledige of verwarrende naam voor het veld.

Dit gebeurt vaak als een hint of foutmelding als tweede `<label>` is opgemaakt, of als een ontwerp het label herhaalt voor kleine schermen.

De automatische controle telt de labels die naar een veld verwijzen. Ze kan niet bepalen welk label de echte naam draagt, of dat de extra tekst een hint is die ergens anders hoort; bepaal dat aan de hand van de content.

## Wie het treft

- Gebruikers van een schermlezer, die misschien maar een deel van het label horen, of een hint horen waar ze de naam van het veld verwachten.
- Gebruikers van spraakbesturing, die misschien niet weten welke labeltekst ze moeten uitspreken om bij het veld te komen.
- Mensen met een cognitieve beperking, die baat hebben bij één duidelijk, consequent label per veld.

## Hoe je het oplost

1. Houd per veld één `<label>` die de naam van het veld bevat.
2. Maak van hintteksten, voorbeelden van het formaat en foutmeldingen gewone elementen, zoals een `<span>` of `<p>`, en verbind ze met `aria-describedby` op het veld.
3. Als een label echt meerdere stukken zichtbare tekst moet combineren, gebruik dan `aria-labelledby` met een lijst `id`-waarden in plaats van extra `<label>`-elementen.
4. Combineer geen omringend `<label>` met een apart `<label for>` voor hetzelfde veld.
5. Als er een dubbel label bestaat voor een andere schermgrootte, toon of verberg dan één element met CSS in plaats van er twee te hebben.

## Voorbeelden

```html incorrect
<label for="dob">Geboortedatum</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">Gebruik het formaat DD-MM-JJJJ</label>
```

```html correct
<label for="dob">Geboortedatum</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">Gebruik het formaat DD-MM-JJJJ</p>
```
