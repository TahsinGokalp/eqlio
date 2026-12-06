---
title: Gebruik geldige taalcodes voor delen van de pagina
criteria: 3.1.2
---

## Wat het betekent

Een element in de pagina heeft een `lang`-attribuut waarvan de waarde geen erkende taalcode is, zoals `lang="english"`, `lang="fr_FR"` of een verzonnen code. Het `lang`-attribuut vertelt software in welke taal een passage is.

Schermlezers gebruiken het om naar de juiste stem en uitspraak over te schakelen. Met een ongeldige code blijven ze voorlezen in de hoofdtaal van de pagina, dus een Frans citaat dat met Nederlandse regels wordt voorgelezen, kan moeilijk of niet te verstaan zijn. Browsers gebruiken de taal ook voor afbreking, spellingcontrole en vertaling.

## Wie het treft

- Gebruikers van een schermlezer, die passages in een andere taal verkeerd uitgesproken horen.
- Braillegebruikers, bij wie de leesregel misschien de verkeerde regels voor kortschrift gebruikt.
- Mensen die vertaaltools of tekst-naar-spraakfuncties gebruiken.
- Mensen die voor de leesbaarheid op correcte afbreking en lettertypekeuze vertrouwen.

## Hoe je het oplost

1. Vervang de waarde door een geldige taaltag: een taalcode van twee of drie letters, zoals `fr`, `de` of `tr`.
2. Heb je een regio nodig, zet die dan na een koppelteken, zoals `en-GB` of `pt-BR`. Gebruik een koppelteken, geen underscore.
3. Verwijder `lang`-attributen die leeg of zinloos zijn in plaats van te gokken.
4. Markeer alleen passages die echt in een andere taal zijn. Namen en woorden die in de hoofdtaal zijn opgenomen, hebben meestal geen eigen `lang` nodig.
5. Zorg dat ook het `<html>`-element een geldige `lang` heeft; dat controleert een aparte regel.

De controle bevestigt dat de code geldig is. Ze kan niet zien of die overeenkomt met de echte taal van de tekst, dus een persoon moet dat controleren.

## Voorbeelden

```html incorrect
<p>Zoals ze in Parijs zeggen: <span lang="french">c'est la vie</span>.</p>
<blockquote lang="de_DE">Übung macht den Meister.</blockquote>
```

```html correct
<p>Zoals ze in Parijs zeggen: <span lang="fr">c'est la vie</span>.</p>
<blockquote lang="de-DE">Übung macht den Meister.</blockquote>
```
