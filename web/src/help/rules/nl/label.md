---
title: Geef elk formulierveld een label
criteria: 4.1.2
---

## Wat het betekent

Een formulierveld zoals een `<input>`, `<select>` of `<textarea>` heeft geen toegankelijke naam. Niets vertelt hulptechnologie waar het veld voor is: het is niet gekoppeld aan een `<label>`-element, het heeft geen `aria-label` of `aria-labelledby`, en het heeft geen `title`. Een schermlezer zegt dan alleen "tekst bewerken" of "keuzelijst", en de gebruiker moet raden wat hij of zij moet invullen.

Placeholdertekst is geen betrouwbare vervanging. Die verdwijnt zodra de gebruiker begint te typen, heeft vaak weinig contrast, en wordt niet in alle browsers en hulptechnologie op dezelfde manier als label behandeld.

De controle kan zien of een veld een naam heeft. Ze kan niet zien of de naam duidelijk is of past bij wat het veld echt vraagt; een persoon moet de labels in hun context lezen.

## Wie het treft

- Gebruikers van een schermlezer, die de tekst in de buurt niet kunnen zien en afhangen van de naam van het veld.
- Gebruikers van spraakbesturing, die het label van een veld uitspreken om erheen te gaan.
- Mensen met een cognitieve of geheugenbeperking, die het label zichtbaar moeten houden terwijl ze typen.
- Mensen met een motorische beperking, die baat hebben bij een klikbaar `<label>` dat het doel groter maakt.

## Hoe je het oplost

1. Voeg voor elk veld een zichtbaar `<label>` toe en koppel het met `for` en een overeenkomende `id`, of zet het veld binnen het `<label>`.
2. Laat de labeltekst beschrijven wat er ingevuld moet worden: "E-mailadres", "Geboortedatum".
3. Past een zichtbaar label echt niet in het ontwerp, zoals bij één zoekveld naast een knop "Zoeken", gebruik dan `aria-label` of laat `aria-labelledby` naar bestaande tekst verwijzen.
4. Vertrouw niet alleen op `placeholder`. Je kunt het houden voor een voorbeeldwaarde, maar voeg ook een echt label toe.
5. Label bij een groep keuzerondjes of selectievakjes elke optie en zet de groep in een `<fieldset>` met een `<legend>`.
6. Verborgen inputs (`type="hidden"`) hebben geen label nodig.

## Voorbeelden

```html incorrect
<p>E-mail</p>
<input type="email" name="email" placeholder="jij@example.com">
```

```html correct
<label for="email">E-mail</label>
<input type="email" id="email" name="email" placeholder="jij@example.com">
```
