---
title: Toegankelijkheid voor ontwikkelaars
summary: Semantische HTML, toetsenbordgebruik, wanneer je ARIA weglaat, formulieren en focusbeheer.
---

De meeste drempels ontstaan in code, en de meeste zijn in code te voorkomen. De browser geeft native elementen al een rol, een naam, toetsenbordgedrag en focus; het werk is vooral om dat niet weg te nemen. Deze gids behandelt de gewoonten die de problemen voorkomen die Eqlio het vaakst vindt. Elk gedeelte linkt naar de regels die het controleren en naar de succescriteria erachter.

## Begin met het element dat het werk al doet

Een `<button>` is met Tab te bereiken, met Enter en spatie te activeren, en wordt als knop gemeld. Een `<div>` met een klikhandler doet niets daarvan tot je het met de hand nabouwt, en de nagebouwde versie is meestal onvolledig. Gebruik `<a href>` om ergens heen te gaan en `<button>` om iets te doen. Markeer lijsten als lijsten, koppen als koppen, en de gebieden van de pagina met `<header>`, `<nav>`, `<main>` en `<footer>`.

- Geef elke knop en link een naam in de tekst, of in `aria-label` wanneer alleen een pictogram wordt getoond.
- Zet geen interactief element in een ander, zoals een knop in een link.
- Houd `<li>` binnen `<ul>` of `<ol>`, en `<dt>` en `<dd>` binnen `<dl>`.

```html incorrect
<div class="btn" onclick="save()">Opslaan</div>
<a href="/cart"><button>Winkelwagen</button></a>
```

```html correct
<button type="button" onclick="save()">Opslaan</button>
<a href="/cart">Winkelwagen</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Laat alles werken met het toetsenbord

Alles wat een muis kan, moet het toetsenbord ook kunnen, in een logische volgorde en zonder vast te lopen. Native bedieningselementen doen dat vanzelf. Eigen widgets hebben `tabindex="0"` nodig om bereikbaar te zijn, toetsafhandeling voor Enter, spatie en de pijltoetsen waar het patroon dat verwacht, en een uitweg met Escape of Tab.

- Gebruik geen positieve `tabindex`; die verstoort de volgorde van de pagina.
- Een scrollbaar gebied zonder focusbare inhoud heeft `tabindex="0"` nodig, zodat het toetsenbord erin kan scrollen.
- Test het zelf: leg de muis weg en ga door de pagina met Tab, Shift+Tab, Enter, spatie en Escape.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menu</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menu</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Activiteitenlogboek">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## Gebruik ARIA alleen waar HTML het niet kan

ARIA verandert wat hulptechnologie meldt; het voegt geen gedrag toe. Een verkeerde rol of toestand is erger dan geen, omdat die iets belooft wat het element niet doet. De eerste regel van ARIA is: gebruik het niet wanneer er een native element of attribuut bestaat.

- Voeg geen rol toe die een element al heeft, zoals `role="button"` op een `<button>`.
- Gebruik alleen rollen, attributen en waarden die bestaan, en alleen op elementen die ze toestaan.
- Verberg een focusbaar element nooit met `aria-hidden="true"`; toetsenbordgebruikers kunnen het nog bereiken, maar schermlezers zeggen niets.
- Gebruik je een rol, voeg dan alles toe wat die vereist, zoals `aria-checked` bij `role="checkbox"`, en houd de toestanden in het script actueel.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Stuur me updates</div>
<a href="/help" aria-hidden="true">Help</a>
```

```html correct
<label><input type="checkbox" name="updates"> Stuur me updates</label>
<a href="/help">Help</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Geef elk formulierveld een label

Een veld heeft een zichtbaar label nodig dat er in de code aan is gekoppeld, zodat schermlezers het melden en een klik op het label de focus naar het veld verplaatst. Een placeholder is geen label: die verdwijnt zodra iemand typt. Groepeer samenhorende keuzerondjes en selectievakjes in een `<fieldset>` met een `<legend>`.

- Koppel het label met `<label for>` of door het veld erin te zetten.
- Zet hints en foutmeldingen naast het veld en koppel ze met `aria-describedby`; zet `aria-invalid="true"` op een veld met een fout.
- Voeg `autocomplete` met een geldige waarde toe aan velden over de gebruiker, zoals `email` of `postal-code`.
- Zeg in tekst wat er misging en hoe je het oplost; een rode rand alleen is niet genoeg.

```html incorrect
<input type="email" placeholder="E-mail">
<span class="error">Ongeldig</span>
```

```html correct
<label for="email">E-mail</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">Vul een e-mailadres in, zoals naam@example.com.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Beheer de focus wanneer de pagina verandert

Wanneer een script verandert wat er op het scherm staat, moet de toetsenbordfocus naar een logische plek. Anders blijven toetsenbord- en schermlezergebruikers achter op content die weg is, of beginnen ze weer bovenaan de pagina.

- Zet bij het openen van een dialoogvenster de focus erin, houd hem daar zolang het open is, en zet hem bij het sluiten terug op het bedieningselement dat het opende. Het native `<dialog>`-element met `showModal()` doet het meeste daarvan.
- Zet na een paginawissel aan de clientkant de focus op de hoofdkop van de nieuwe pagina of op `<main>`, en werk de documenttitel bij.
- Geef de pagina als eerste focusbare element een skiplink naar de hoofdinhoud.
- Laat sticky headers, banners of chatknoppen het element met focus niet bedekken.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">Het project verwijderen?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Annuleren</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
