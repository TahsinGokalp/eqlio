---
title: Gebruik geldige autocomplete-waarden op velden met persoonsgegevens
criteria: 1.3.5
---

## Wat het betekent

Een formulierveld heeft een `autocomplete`-attribuut met een waarde die de browser niet herkent, of de waarde past niet bij het soort veld. HTML legt een vaste reeks tokens vast, zoals `name`, `email`, `tel`, `street-address` en `postal-code`. Als een veld er een correct gebruikt, kunnen browsers het invullen met opgeslagen gegevens, en kunnen hulpmiddelen er bekende pictogrammen of labels aan toevoegen.

Een verzonnen waarde (`autocomplete="mail"`), een spelfout, tokens in de verkeerde volgorde of een token dat botst met het invoertype (zoals `autocomplete="email"` op een selectievakje) betekent dat niets hiervan werkt.

De automatische controle kan bevestigen dat een waarde geldig is en bij het type veld past. Ze kan niet zien of een veld dat persoonsgegevens vraagt helemaal geen `autocomplete` heeft, of dat het token beschrijft wat het veld echt vraagt. Controleer beide zelf.

## Wie het treft

- Mensen met een motorische beperking, voor wie typen traag of vermoeiend is en automatisch invullen echt moeite bespaart.
- Mensen met een cognitieve beperking of geheugenproblemen, die moeite kunnen hebben om gegevens zoals een postcode te onthouden of te spellen.
- Mensen die hulpmiddelen gebruiken die symbolen of vereenvoudigde labels toevoegen aan bekende soorten velden.
- Mobiele gebruikers, die baat hebben bij minder toetsaanslagen.

## Hoe je het oplost

1. Kies voor elk veld dat naar de gebruiker vraagt het token dat bij het doel past: `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code` enzovoort.
2. Verbeter spelling en volgorde. Optionele delen komen eerst: een sectienaam (`section-…`), dan `shipping` of `billing`, dan `home`, `work` of `mobile` voor contactvelden, en dan het token van het veld.
3. Zorg dat het token bij het invoertype past; `tel` hoort op een tekst- of telefoonveld, niet op een getalveld.
4. Gebruik `autocomplete="off"` alleen als daar een echte reden voor is, zoals een eenmalige code; het is geldig, maar het neemt het voordeel weg.
5. Gebruik `autocomplete` niet om eigen labels op te slaan; gebruik daarvoor een `data-`-attribuut.

## Voorbeelden

```html incorrect
<label for="em">E-mail</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">Postcode</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">E-mail</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">Postcode</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
