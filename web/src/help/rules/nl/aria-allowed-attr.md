---
title: Gebruik alleen ARIA-attributen die bij de rol van het element passen
criteria: 4.1.2
---

## Wat het betekent

Een element heeft een `aria-*`-attribuut dat zijn rol niet ondersteunt. Elke rol, of die nu van het HTML-element zelf komt of van een `role`-attribuut, heeft een reeks toestanden en eigenschappen die erbij passen. Een knop kan ingedrukt zijn, een selectievakje aangevinkt, een tabblad geselecteerd, maar een knop kan niet "aangevinkt" zijn en een kop niet "uitgevouwen".

Als een attribuut niet bij de rol hoort, negeren browsers en hulptechnologie het meestal. De auteur wilde iets overbrengen, zoals een aan/uit-toestand, maar de gebruiker hoort het nooit. In sommige combinaties is het resultaat erger: een schermlezer kondigt dan een verwarrende mix van toestanden aan die niet overeenkomt met wat op het scherm staat.

De controle vergelijkt elk attribuut met de lijst die voor de rol is toegestaan. Ze kan niet weten wat je bedoelde, dus moet je zelf beslissen of het attribuut of de rol niet klopt.

## Wie het treft

- Gebruikers van een schermlezer, die informatie over de toestand missen of toestanden horen die voor het bedieningselement geen zin hebben.
- Gebruikers van een brailleleesregel, die dezelfde ontbrekende of tegenstrijdige informatie krijgen.
- Gebruikers van spraakbesturing en schakelaars, wier hulpmiddelen rollen en toestanden gebruiken om bedieningselementen te beschrijven en te bedienen.

## Hoe je het oplost

1. Zoek op welke rol het element heeft. Zonder `role`-attribuut is dat de ingebouwde rol van het element, bijvoorbeeld `button` voor `<button>`.
2. Bepaal wat je wilt uitdrukken. Als een schakelknop "aan" of "uit" moet melden, is het ondersteunde attribuut `aria-pressed`, niet `aria-checked`.
3. Vervang het attribuut door het attribuut dat de rol ondersteunt, of verwijder het als er niets hoeft te worden overgebracht.
4. Als de widget zich echt gedraagt als een ander bedieningselement, pas dan de rol (of beter: het element) daarop aan, bijvoorbeeld een echt selectievakje in plaats van een knop met een aangevinkte toestand.
5. Globale attributen zoals `aria-label`, `aria-describedby` en `aria-hidden` zijn op de meeste rollen toegestaan; deze regel gaat meestal over toestandsattributen.
6. Test het resultaat met een schermlezer om te bevestigen dat de toestand wordt aangekondigd en bijgewerkt als hij verandert.

## Voorbeelden

```html incorrect
<button type="button" aria-checked="true">Vet</button>
<h2 aria-expanded="false">Verzendgegevens</h2>
```

```html correct
<button type="button" aria-pressed="true">Vet</button>
<h2><button type="button" aria-expanded="false">Verzendgegevens</button></h2>
```
