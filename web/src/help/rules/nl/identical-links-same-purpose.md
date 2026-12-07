---
title: Laat links met dezelfde naam naar dezelfde plek gaan
criteria: 2.4.9
---

## Wat het betekent

De pagina heeft meerdere links met dezelfde toegankelijke naam die naar verschillende plekken leiden, of links met dezelfde naam waarvan het doel verschilt. Niveau AAA vraagt dat het doel van elke link alleen uit de linktekst blijkt, zonder de zin, alinea of het lijstitem eromheen.

Veel gebruikers van een schermlezer bewegen door een pagina door alle links op te sommen. In die lijst staan "Lees meer", "Details" of "Klik hier" meerdere keren zonder context, en mensen kunnen niet zien welke ze nodig hebben.

De automatische controle vergelijkt links met dezelfde naam en vraagt een persoon om de links te beoordelen die naar verschillende adressen leiden. Of twee adressen echt dezelfde bron zijn, en of een naam de link goed genoeg beschrijft, moet een persoon beoordelen.

Dit is een succescriterium van niveau AAA. WCAG raadt niet aan om AAA als algemeen beleid voor hele sites te eisen, en bevindingen van deze regel veranderen de score niet.

## Wie het treft

- Gebruikers van een schermlezer die met een lijst van links navigeren of van link naar link springen.
- Mensen die spraakbesturing gebruiken en de linktekst uitspreken om een link te volgen.
- Mensen met een cognitieve beperking, die baat hebben bij linktekst die op zichzelf duidelijk is.

## Hoe je het oplost

1. Schrijf linktekst die zegt waar de link naartoe gaat of wat hij doet, bijvoorbeeld "Lees meer over ons retourbeleid".
2. Moet de zichtbare tekst kort blijven, voeg de ontbrekende woorden dan aan de link zelf toe, bijvoorbeeld met visueel verborgen tekst in de link.
3. Geef links die naar dezelfde plek leiden dezelfde naam, en links die naar verschillende plekken leiden verschillende namen.
4. Vermijd algemene namen zoals "Klik hier", "Meer" en "Details" op zichzelf.

## Voorbeelden

```html incorrect
<h2>Retourneren</h2>
<p>Je kunt artikelen binnen 30 dagen retourneren. <a href="/returns">Lees meer</a></p>
<h2>Bezorging</h2>
<p>We bezorgen binnen twee werkdagen. <a href="/delivery">Lees meer</a></p>
```

```html correct
<h2>Retourneren</h2>
<p>Je kunt artikelen binnen 30 dagen retourneren. <a href="/returns">Lees meer over retourneren</a></p>
<h2>Bezorging</h2>
<p>We bezorgen binnen twee werkdagen. <a href="/delivery">Lees meer over bezorging</a></p>
```
