---
title: Houd verborgen content buiten de focusvolgorde van het toetsenbord
criteria: 4.1.2
---

## Wat het betekent

Een element met `aria-hidden="true"` kan nog toetsenbordfocus krijgen, omdat het zelf focusbaar is of omdat het links, knoppen, formuliervelden of elementen met een `tabindex` van nul of meer bevat. `aria-hidden` haalt content weg uit wat hulptechnologie meldt, maar houdt de browser niet tegen om de focus erheen te verplaatsen.

Het resultaat is een "spookstop" in de tabvolgorde. Een schermlezergebruiker drukt op Tab en komt uit op iets dat zonder naam of rol wordt aangekondigd, of helemaal niet. Hij kan niet zien wat de focus heeft of wat er gebeurt als hij op Enter drukt.

Dit komt meestal door menu's buiten het scherm, carrousels die inactieve dia's verbergen, of gedupliceerde content die voor schermlezers is verborgen zonder ook onfocusbaar te zijn gemaakt.

## Wie het treft

- Gebruikers van een schermlezer, die op focusstops komen die stil of betekenisloos zijn.
- Slechtziende toetsenbordgebruikers, die kunnen kwijtraken waar de focus is als die op verborgen content of content buiten het scherm belandt.
- Gebruikers van spraakbesturing, die het element met de focus misschien niet kunnen aanspreken.

## Hoe je het oplost

1. Bepaal of de content voor iedereen verborgen moet zijn. Als hij nu niet zichtbaar hoort te zijn, verberg hem dan volledig met het `hidden`-attribuut of `display: none`; dan heb je `aria-hidden` helemaal niet nodig.
2. Als de content zichtbaar blijft maar moet worden overgeslagen, maak dan alles daarbinnen onfocusbaar: voeg `tabindex="-1"` toe aan links en eigen bedieningselementen en `disabled` aan formuliervelden, of gebruik het `inert`-attribuut op de container.
3. Als de content bedoeld is om te worden gebruikt, verwijder dan juist `aria-hidden`.
4. Vergeet niet deze wijzigingen ongedaan te maken als de content weer actief wordt, bijvoorbeeld als een menu opent of een dia de huidige wordt.
5. De controle vindt focusbare content in verborgen gebieden; test door met Tab door de pagina te gaan om te bevestigen dat de focus nooit verdwijnt.

## Voorbeelden

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Home</a>
  <a href="/contact">Contact</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Home</a>
  <a href="/contact">Contact</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Vorige dia</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Vorige dia</button>
</div>
```
