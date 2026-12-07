---
title: Laat de toetsenbordfocus elk deel van de pagina verlaten
criteria: 2.1.2
---

## Wat het betekent

Toetsenbordgebruikers moeten de focus met alleen het toetsenbord naar een deel van de pagina kunnen verplaatsen en er weer uit. Een toetsenbordval is een plek waar de focus vastloopt: Tab keert steeds terug naar hetzelfde element, of draait rond binnen dezelfde groep elementen, en geen enkele toets haalt hem eruit. Ingesloten spelers, editors en slecht gebouwde dialoogvensters zijn vaak de oorzaak.

Tijdens de scan drukt een echte browser met Tab door de pagina en probeert hij Escape wanneer de focus niet meer verder gaat. De controle meldt een fout wanneer Tab de focus op één element houdt, of de focus rondgaat in een deel van de pagina zonder knop of link, en Escape hem niet vrijlaat. Ze meldt het deel ter beoordeling wanneer de focus rondgaat in een deel met knoppen of links en Escape hem niet vrijlaat, omdat een daarvan het deel misschien sluit, zoals de sluitknop van een dialoogvenster.

De controle gebruikt alleen Tab en Escape. Een widget kan op een andere, beschreven manier te verlaten zijn, en een persoon moet beslissen of die manier duidelijk is voor gebruikers. Controleer de gemelde delen met het toetsenbord.

## Wie het treft

- Toetsenbordgebruikers, die de rest van de pagina niet kunnen bereiken en die misschien opnieuw moeten laden of het opgeven.
- Gebruikers van een schermlezer, die met het toetsenbord door de pagina bewegen.
- Mensen die een schakelaar of andere invoer gebruiken die als een toetsenbord werkt.

## Hoe je het oplost

1. Laat Tab en Shift+Tab de focus uit elke widget halen, ook uit ingesloten spelers en teksteditors.
2. Heeft een widget Tab zelf nodig, vertel gebruikers dan voordat ze erin gaan hoe ze eruit komen, en zorg dat die manier werkt.
3. Dialoogvensters die de focus binnen houden zolang ze open zijn, moeten sluiten met Escape en met een zichtbare sluitknop.
4. Zet de focus na het sluiten van een dialoogvenster terug op het element dat het opende.
5. Druk met Tab en Shift+Tab door de hele pagina en controleer of je altijd verder kunt.

## Voorbeelden

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Adres bewerken</h2>
  …
  <button type="button" onclick="closeDialog()">Sluiten</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
