---
title: Begin de pagina met een skiplink die werkt
criteria: 2.4.1
---

## Wat het betekent

Met een skiplink kunnen toetsenbordgebruikers de header en navigatie overslaan die op elke pagina terugkomen, en direct naar de hoofdinhoud gaan. Het is meestal de eerste link op de pagina, verborgen tot hij de focus krijgt.

Tijdens de scan drukt een echte browser met Tab door de pagina. De controle meldt een fout wanneer een van de eerste drie Tab-stops een link naar een plek op dezelfde pagina is, maar het doel niet bestaat of de focus er niet heen gaat als je de link volgt. Ze meldt de pagina ter beoordeling wanneer er onder de eerste stops geen zo'n link is en er minstens vijf stops voor de hoofdinhoud komen, of tien op een pagina zonder `<main>`-landmark.

Op een pagina zonder skiplink kunnen mensen de herhaalde blokken misschien toch omzeilen met landmarks en koppen, waartussen gebruikers van een schermlezer kunnen springen. De controle kan niet beoordelen of dat genoeg is, dus een persoon beslist over de pagina's die ter beoordeling zijn gemeld.

## Wie het treft

- Toetsenbordgebruikers, die anders op elke pagina met Tab door de hele navigatie moeten.
- Mensen die een schakelaar of een andere trage invoermethode gebruiken, voor wie elke extra stap veel kost.
- Gebruikers van een schermvergroter, die misschien niet zien waar de hoofdinhoud begint.

## Hoe je het oplost

1. Maak een link "Naar de hoofdinhoud" het eerste focusbare element van de pagina.
2. Laat hem verwijzen naar de `id` van de hoofdinhoud, bijvoorbeeld `href="#main"` en `<main id="main">`.
3. Gaat de focus niet in elke browser mee als je de link volgt, voeg dan `tabindex="-1"` toe aan het doel.
4. De link mag verborgen zijn tot hij de focus krijgt, maar moet dan zichtbaar worden.
5. Volg de link met het toetsenbord en controleer of de volgende Tab naar het eerste element in de hoofdinhoud gaat.

## Voorbeelden

```html incorrect
<a href="#content" class="skip-link">Naar de hoofdinhoud</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Naar de hoofdinhoud</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
