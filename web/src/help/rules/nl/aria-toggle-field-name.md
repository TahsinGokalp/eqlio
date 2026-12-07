---
title: Geef elke eigen schakelaar, elk selectievakje en elk keuzerondje een naam
criteria: 4.1.2
---

## Wat het betekent

Een element dat als eigen aan/uit-bedieningselement is gebouwd, heeft geen toegankelijke naam. De controle gaat over elementen met de rollen `checkbox`, `switch`, `radio`, `menuitemcheckbox` en `menuitemradio`. Hulptechnologie kan het type bedieningselement aankondigen en of het aan of uit staat, maar niet wat het aan- of uitzet.

Native `<input type="checkbox">` en `<input type="radio">` krijgen hun naam van een `<label>`. Een `<div>` of `<span>` met een ARIA-rol kan geen `<label for>` gebruiken, dus de naam moet komen uit de eigen tekst, `aria-label` of `aria-labelledby`. Als geen daarvan aanwezig is, hoort de gebruiker iets als "schakelaar, uit" en verder niets.

De automatische controle vindt bedieningselementen zonder enige naam. Ze kan niet beoordelen of een bestaande naam de instelling goed beschrijft; dat moet een mens lezen.

## Wie het treft

- Gebruikers van een schermlezer, die niet weten welke optie ze wijzigen.
- Gebruikers van spraakbesturing, die geen naam hebben om uit te spreken om het bedieningselement te bedienen.
- Mensen met een cognitieve beperking, die duidelijke labels bij instellingen nodig hebben en er baat bij hebben als het zichtbare label aan het bedieningselement is gekoppeld.

## Hoe je het oplost

1. Gebruik waar het kan een native `<input type="checkbox">` of `<input type="radio">` met een `<label>`. Dat krijgt vanzelf een naam, toetsenbordondersteuning en een toestand.
2. Zet bij een eigen bedieningselement de labeltekst in het element, of laat `aria-labelledby` verwijzen naar de `id` van het zichtbare label ernaast.
3. Gebruik `aria-label` alleen als er geen zichtbare tekst is om naar te verwijzen, en houd de formulering gelijk aan wat ziende gebruikers zien.
4. Geef bij een groep keuzerondjes elke optie een naam en geef ook de groep een naam, bijvoorbeeld met `role="radiogroup"` en `aria-labelledby` dat naar de vraag verwijst.
5. Controleer of de naam de instelling beschrijft ("E-mailmeldingen"), niet de toestand ("Aan"); de toestand komt uit `aria-checked`.

## Voorbeelden

```html incorrect
<span>Donkere modus</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Donkere modus</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Raster tonen</li>
```
