---
title: Neem het zichtbare label op in de toegankelijke naam van het bedieningselement
criteria: 2.5.3
---

## Wat het betekent

Een link, knop of ander bedieningselement toont tekst op het scherm, maar de toegankelijke naam bevat die tekst niet. Dat gebeurt meestal wanneer een `aria-label` of `aria-labelledby` de zichtbare woorden vervangt door iets anders. Een knop toont bijvoorbeeld "Verzenden" op het scherm, maar heeft `aria-label="Formulier indienen"`.

Gebruikers van spraakherkenning activeren bedieningselementen door te zeggen wat ze zien: "klik Verzenden". Is "Verzenden" geen deel van de naam, dan mislukt de opdracht of moet de software terugvallen op tragere methoden, zoals genummerde overlays. Gebruikers van een schermlezer die het scherm kunnen zien, raken ook in de war als ze iets anders horen dan er wordt getoond.

De controle vergelijkt de zichtbare tekst met de toegankelijke naam en meldt gevallen waarin de zichtbare tekst in de naam ontbreekt. Ze kan niet altijd omgaan met pictogrammen, afkortingen of symbolen die anders worden uitgesproken, dus twijfelgevallen moet een persoon beoordelen.

## Wie het treft

- Mensen die de computer met hun stem bedienen, vaak vanwege een motorische beperking of RSI.
- Gebruikers van een schermlezer die nog iets kunnen zien, en die het ene label horen en een ander zien.
- Mensen met een cognitieve beperking, voor wie labels die niet overeenkomen extra verwarring geven.

## Hoe je het oplost

1. Laat de toegankelijke naam letterlijk met de zichtbare tekst beginnen. "Verzenden" kan "Verzenden van bericht" worden, maar niet "Indienen".
2. Is er extra context nodig, voeg die dan toe na de zichtbare woorden, of zet die in visueel verborgen tekst ernaast in plaats van de hele naam te vervangen.
3. Verwijder `aria-label` wanneer de zichtbare tekst alleen al een goede naam is; het element krijgt zijn naam dan uit zijn inhoud.
4. Houd dezelfde woordvolgorde en spelling aan. Leestekens en hoofdletters doen er weinig toe, maar andere woorden wel.
5. Behandel tekst die alleen een pictogram of symbool is apart; de regel geldt vooral voor echte woorden op het scherm.

## Voorbeelden

```html incorrect
<button aria-label="Formulier indienen">Verzenden</button>
<a href="/news" aria-label="Laatste updates">Meer nieuws lezen</a>
```

```html correct
<button>Verzenden</button>
<a href="/news" aria-label="Meer nieuws lezen over productlanceringen">Meer nieuws lezen</a>
```
