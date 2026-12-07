---
title: Laat de pagina niet op een timer herladen of doorsturen
criteria: 2.2.1
---

## Wat het betekent

De pagina heeft een `<meta http-equiv="refresh">`-element met een vertraging. Na zoveel seconden laadt de browser de pagina opnieuw of stuurt hij de gebruiker naar een ander adres, en de gebruiker kan dat op geen enkele manier stoppen, vertragen of om meer tijd vragen.

Zo'n getimede verandering kan de pagina weghalen terwijl iemand nog leest of een formulier invult. De plek op de pagina gaat verloren, en wat er is ingetypt, kan weg zijn. Een doorverwijzing met een vertraging van nul wordt niet gemeld, omdat die plaatsvindt voordat de gebruiker de pagina gaat gebruiken. Vertragingen van 20 uur of meer blijven ook buiten beschouwing, omdat die tijdslimiet lang genoeg is om niemand in de weg te zitten.

## Wie het treft

- Gebruikers van een schermlezer, die terug naar het begin van de pagina worden gestuurd en opnieuw moeten beginnen met luisteren.
- Mensen die langzaam lezen of meer tijd nodig hebben, zoals mensen met een cognitieve beperking of leerbeperking.
- Mensen met een motorische beperking, die misschien meer tijd nodig hebben om een formulier af te maken of een link te bereiken.
- Iedereen die halverwege een taak wordt onderbroken en bij terugkomst merkt dat de pagina is veranderd.

## Hoe je het oplost

1. Verwijder het `<meta http-equiv="refresh">`-element.
2. Is de pagina verhuisd, gebruik dan een doorverwijzing op de server (een HTTP-antwoord 301 of 302) in plaats van een getimede.
3. Moet de content worden bijgewerkt, werk dan alleen het gewijzigde deel bij met een script, en meld de wijziging op een beleefde manier in plaats van de hele pagina opnieuw te laden.
4. Is herladen echt nodig, geef de gebruiker dan een zichtbaar bedieningselement om te herladen, of laat de gebruiker het automatisch verversen uitzetten, verlengen of een langere tussentijd instellen voordat het begint.
5. Toon je een melding "je wordt doorgestuurd", geef dan ook een link die de gebruiker kan volgen wanneer die er klaar voor is.

De controle kijkt alleen naar het `<meta>`-element. Timers die met scripts worden gestart, worden niet gevonden, dus controleer die met de hand.

## Voorbeelden

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Live uitslagen</title>
</head>
```

```html correct
<head>
  <title>Live uitslagen</title>
</head>
<body>
  <button type="button" id="refresh-scores">Uitslagen verversen</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>Deze pagina is verhuisd. <a href="/new-location">Ga naar de nieuwe pagina</a>.</p>
```
