---
title: Gebruik een geldige taalcode in het html-element
criteria: 3.1.1
---

## Wat het betekent

Het `<html>`-element heeft een `lang`-attribuut, maar de waarde is geen herkenbare taaltag. Veelvoorkomende oorzaken zijn een volledige taalnaam (`lang="english"`), een landcode die als taal wordt gebruikt (`lang="uk"` voor Engels, wat eigenlijk Oekraïens betekent), een underscore in plaats van een koppelteken (`lang="en_US"`), of een placeholder die uit een template is achtergebleven.

Browsers en schermlezers lezen deze waarde om een stem, uitspraakregels en woordenboeken te kiezen. Als ze er niets mee kunnen, negeren ze haar en vallen ze terug op een standaardwaarde, met hetzelfde effect als een ontbrekend attribuut. Een waarde die geldig maar verkeerd is, zoals `uk`, is erger: de tekst wordt voorgelezen met de regels van een andere taal.

De controle verifieert dat de primaire taalsubtag een bekende code is. Ze kan niet beoordelen of die code overeenkomt met de taal van de tekst, dus een mens moet nog bevestigen dat de content en de waarde overeenkomen.

## Wie het treft

- Gebruikers van een schermlezer, die de pagina met de verkeerde stem of het verkeerde accent horen.
- Mensen die voorleeshulpmiddelen gebruiken als leesondersteuning.
- Braillegebruikers, van wie de braille-uitvoer afhangt van de gekozen taaltabellen.
- Mensen die automatische vertaling gebruiken, die de brontaal dan misschien verkeerd herkent.

## Hoe je het oplost

1. Vervang de waarde door een geldige taaltag. Het eerste deel is een taalcode van twee of drie letters: `en`, `tr`, `de`, `fr`, `ja`.
2. Als je een regio toevoegt, scheid die dan met een koppelteken, niet met een underscore: `en-US`, `de-AT`, `pt-BR`.
3. Gebruik geen landcodes in plaats van taalcodes. Gebruik bijvoorbeeld `sv` voor Zweeds (niet `se`), `da` voor Deens (niet `dk`) en `en` voor Engels (niet `uk` of `gb`).
4. Als de waarde uit een instelling van de server of het framework komt, verbeter die dan bij de bron, zodat elke pagina de juiste tag krijgt.
5. Controleer dezelfde regels voor `lang`-attributen op andere elementen binnen de pagina.

## Voorbeelden

```html incorrect
<html lang="english">
```

```html correct
<html lang="en">
```

```html incorrect
<html lang="en_GB">
```

```html correct
<html lang="en-GB">
```
