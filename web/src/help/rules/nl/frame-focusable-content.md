---
title: Laat toetsenbordgebruikers de content in frames bereiken
criteria: 2.1.1
---

## Wat het betekent

Een `<iframe>` of `<frame>` heeft `tabindex="-1"`, maar het document erin bevat links, knoppen, formuliervelden of andere elementen die focus kunnen krijgen. Een negatieve `tabindex` op een frame haalt het frame uit de tabvolgorde, en in verschillende browsers betekent dat ook dat de Tab-toets nooit in het ingesloten document komt. Alles wat daarin interactief is, kan dan alleen met een muis of aanraking worden gebruikt.

Auteurs voegen `tabindex="-1"` vaak toe om te voorkomen dat een ingesloten element de focus "steelt", of omdat ze aannemen dat het frame decoratief is. Als het frame iets bevat wat iemand zou kunnen bedienen, zoals een videospeler, een kaart, een betaalformulier of een chatwidget, sluit die aanname toetsenbordgebruikers buiten.

De controle kan alleen kijken in frames waarvan ze de content mag lezen. Een frame dat van een andere origin wordt geladen, wordt misschien overgeslagen, dus een mens moet nog met Tab door ingesloten content van derden gaan.

## Wie het treft

- Mensen die alleen een toetsenbord gebruiken, onder wie veel mensen met een motorische beperking of tremor.
- Gebruikers van een schermlezer, die met het toetsenbord door de pagina gaan en de bedieningselementen van het frame misschien nooit horen.
- Mensen die schakelaars of andere invoer gebruiken die zich als een toetsenbord gedraagt.
- Ervaren gebruikers die gewoon liever het toetsenbord gebruiken en de toegang tot een deel van de pagina verliezen.

## Hoe je het oplost

1. Verwijder `tabindex="-1"` van het frame als de content iets focusbaars bevat. Frames doen uit zichzelf mee in de tabvolgorde; ze hebben zelden een `tabindex` nodig.
2. Als het frame echt voor iedereen verborgen moet zijn, verberg het dan volledig met het `hidden`-attribuut of `display: none` in plaats van het alleen uit de tabvolgorde te halen.
3. Als de ingesloten content puur decoratief is en geen bedieningselementen heeft, zorg dan dat het document in het frame ook geen focusbare elementen heeft, zodat het frame niet hoeft te worden overgeslagen.
4. Ga na de wijziging met Tab door de pagina en bevestig dat de focus het frame in gaat, in een logische volgorde langs de bedieningselementen gaat en er weer uit komt.
5. Kijk bij ingesloten content van derden in de instellingen van de aanbieder; sommige bieden een optie die hun bedieningselementen met het toetsenbord bereikbaar houdt.

## Voorbeelden

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Een tafel reserveren"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Een tafel reserveren"></iframe>
```
