---
title: Voeg de toestanden en eigenschappen toe die een rol nodig heeft
criteria: 4.1.2
---

## Wat het betekent

Een element heeft een `role` die bepaalde ARIA-toestanden of -eigenschappen nodig heeft om te werken, en minstens één daarvan ontbreekt. Zo hebben `role="checkbox"` en `role="switch"` een `aria-checked` nodig, `role="slider"` een `aria-valuenow` en `role="combobox"` een `aria-expanded`. Native elementen zoals `<input type="checkbox">` geven deze informatie zelf; eigen widgets van `<div>` of `<span>` moeten haar in code leveren.

Zonder het vereiste attribuut kan hulptechnologie de huidige toestand van de widget niet melden. Een schermlezer zegt dan misschien "selectievakje" zonder te zeggen of het is aangevinkt, of "schuifregelaar" zonder waarde, zodat de gebruiker niet weet in welke toestand het bedieningselement is of dat zijn actie iets heeft veranderd.

De controle vindt ontbrekende attributen. Ze kan niet beoordelen of de waarden die je instelt worden bijgewerkt terwijl de gebruiker ermee werkt, dus dat moet je nog testen.

## Wie het treft

- Gebruikers van een schermlezer, die niet horen of een bedieningselement aan of uit, open of dicht is, of welke waarde het heeft.
- Gebruikers van een brailleleesregel, die dezelfde informatie over de toestand verliezen.
- Gebruikers van spraakbesturing en schakelaars, wier hulpmiddelen het bedieningselement misschien verkeerd beschrijven.

## Hoe je het oplost

1. Gebruik waar mogelijk het native element: `<input type="checkbox">`, `<input type="range">` of `<select>`. De browser beheert dan de toestand voor je.
2. Als je de eigen widget houdt, voeg dan elk vereist attribuut toe met een geldige beginwaarde, zoals `aria-checked="false"`.
3. Werk het attribuut via script bij telkens als de toestand verandert, of dat nu met de muis, het toetsenbord of aanraking gebeurt.
4. Controleer of de `role` de rol is die je bedoelde. Als een vereist attribuut voor je widget geen zin heeft, heeft de widget misschien een andere rol nodig.
5. Test de widget met een schermlezer om te bevestigen dat de toestand wordt aangekondigd en verandert als je hem bedient.

## Voorbeelden

```html incorrect
<div role="checkbox" tabindex="0">Mail me over nieuwe releases</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Kies een stad</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">Mail me over nieuwe releases</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Kies een stad</div>
```
