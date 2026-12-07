---
title: Laat de pagina helemaal niet op een timer herladen of doorsturen
criteria: 2.2.4, 3.2.5
---

## Wat het betekent

De pagina heeft een `<meta http-equiv="refresh">`-element met een vertraging. Na zoveel seconden laadt de browser de pagina opnieuw of stuurt hij de gebruiker naar een ander adres, zonder dat de gebruiker erom vraagt.

Niveau A meldt zo'n timer al wanneer die korter is dan 20 uur. Niveau AAA staat geen uitzondering toe: onderbrekingen moeten door de gebruiker te bepalen zijn (2.2.4 Onderbrekingen), en de pagina mag alleen veranderen wanneer de gebruiker daarom vraagt (3.2.5 Verandering op verzoek). Daarom wordt hier elke refresh met een vertraging gemeld, hoe lang die ook is. Een doorverwijzing met een vertraging van nul niet, omdat die plaatsvindt voordat de gebruiker de pagina gaat gebruiken.

Dit is een regel van niveau AAA. WCAG raadt niet aan om AAA als algemeen beleid voor hele sites te eisen, en bevindingen van deze regel veranderen de score niet.

## Wie het treft

- Gebruikers van een schermlezer, die terug naar het begin van de pagina worden gestuurd en opnieuw moeten beginnen met luisteren.
- Mensen die langzaam lezen of meer tijd nodig hebben, zoals mensen met een cognitieve beperking of leerbeperking.
- Mensen met een motorische beperking, die misschien meer tijd nodig hebben om een formulier af te maken of een link te bereiken.
- Iedereen die halverwege een taak wordt onderbroken en bij terugkomst merkt dat de pagina is veranderd.

## Hoe je het oplost

1. Verwijder het `<meta http-equiv="refresh">`-element.
2. Is de pagina verhuisd, gebruik dan een doorverwijzing op de server (een HTTP-antwoord 301 of 302) in plaats van een getimede.
3. Moet de content worden bijgewerkt, geef de gebruiker dan een zichtbaar bedieningselement om bij te werken, of werk alleen het gewijzigde deel bij wanneer de gebruiker automatische updates aanzet.

De controle kijkt alleen naar het `<meta>`-element. Timers die met scripts worden gestart, worden niet gevonden, dus controleer die met de hand.

## Voorbeelden

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Dagmenu</title>
</head>
```

```html correct
<head>
  <title>Dagmenu</title>
</head>
<body>
  <button type="button" id="refresh-menu">Nieuwste menu tonen</button>
</body>
```
