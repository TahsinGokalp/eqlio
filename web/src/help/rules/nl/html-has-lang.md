---
title: Geef de taal van de pagina op in het html-element
criteria: 3.1.1
---

## Wat het betekent

Het `<html>`-element heeft geen `lang`-attribuut, of het is leeg. Zonder dit attribuut moeten browsers en hulptechnologie raden in welke taal de pagina is geschreven. Schermlezers vallen meestal terug op de standaardstem van de gebruiker, dus een Duitse pagina wordt misschien voorgelezen met Engelse uitspraakregels en wordt dan moeilijk of onmogelijk te begrijpen.

De taalinstelling heeft ook invloed op andere dingen: welke woordenboeken voor woordafbreking en spellingcontrole gelden, hoe vertaalhulpmiddelen de pagina behandelen, en welke tekens van een lettertype voor sommige schriften worden gekozen.

De controle bevestigt alleen dat er een `lang`-waarde is. Ze kan niet beoordelen of de waarde overeenkomt met de taal waarin de tekst echt is geschreven; iemand die de content kent, moet dat bevestigen.

## Wie het treft

- Gebruikers van een schermlezer, die de juiste stem en uitspraakregels nodig hebben om de tekst te begrijpen.
- Mensen die tekst-naar-spraak of voorleeshulpmiddelen gebruiken als leesondersteuning, onder wie veel mensen met dyslexie.
- Mensen die afhankelijk zijn van automatische vertaling, die beter werkt als de brontaal bekend is.
- Gebruikers van een brailleleesregel, omdat braillevertaaltabellen van de taal afhangen.

## Hoe je het oplost

1. Voeg een `lang`-attribuut toe aan het `<html>`-element met de hoofdtaal van de pagina, zoals `lang="en"`, `lang="tr"` of `lang="de"`.
2. Gebruik een geldige taaltag. Een regiosubtag is optioneel (`en-GB`, `pt-BR`); voeg die alleen toe als de regionale variant ertoe doet.
3. Stel in een site met meerdere talen de waarde per pagina in vanuit dezelfde bron die de taal van de content kiest, zodat ze nooit uit de pas lopen.
4. Voeg bij passages in een andere taal binnen de pagina `lang` toe aan het element eromheen, bijvoorbeeld `<blockquote lang="fr">`.
5. Zorg dat single-page-applicaties het attribuut bijwerken als de gebruiker van taal wisselt zonder dat de pagina opnieuw laadt.

## Voorbeelden

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Openingstijden</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="nl">
  <head><title>Openingstijden</title></head>
  <body>...</body>
</html>
```
