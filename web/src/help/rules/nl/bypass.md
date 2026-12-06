---
title: Bied een manier om herhaalde content over te slaan
criteria: 2.4.1
---

## Wat het betekent

De pagina biedt geen manier om blokken over te slaan die op elke pagina terugkomen, zoals de header van de site en de hoofdnavigatie. De controle zoekt naar minstens één van deze: een `<main>`-landmark (of `role="main"`), een skiplink die naar de hoofdcontent verwijst, of koppen die aangeven waar secties beginnen. Ze vond geen van alle.

Zonder deze middelen moet een toetsenbordgebruiker op elke pagina met Tab langs elk menu-item voordat hij bij de content komt, en heeft een schermlezergebruiker geen snelle manier om naar het echte begin van de pagina te springen.

De automatische controle kan alleen bevestigen dat een van deze mechanismen bestaat. Ze kan niet zien of een skiplink echt werkt, of het `<main>`-element de juiste content omvat, of dat koppen verstandig zijn geplaatst. Test dat zelf.

## Wie het treft

- Toetsenbordgebruikers, die op elke pagina misschien tientallen toetsaanslagen nodig hebben om langs de navigatie te komen.
- Gebruikers van een schermlezer, die landmarks en koppen gebruiken om zich door een pagina te bewegen.
- Mensen met een motorische beperking die schakelaars of andere langzame invoermethoden gebruiken, voor wie elke extra stap veel kost.

## Hoe je het oplost

1. Zet de hoofdcontent van elke pagina in één `<main>`-element.
2. Gebruik `<header>`, `<nav>` en `<footer>` voor de andere gebieden, zodat hulptechnologie ze als landmarks kan opsommen.
3. Voeg een link "Naar de hoofdcontent" toe als eerste focusbare element. Die mag verborgen zijn totdat hij focus krijgt, maar moet dan zichtbaar worden.
4. Laat de skiplink verwijzen naar de `id` van de hoofdcontent, en controleer of de focus daar echt naartoe gaat als de link wordt gebruikt.
5. Geef de hoofdcontent een kop, meestal een `<h1>`, zodat navigeren via koppen ook werkt.

## Voorbeelden

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Bestelgeschiedenis</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Naar de hoofdcontent</a>
  <header><nav aria-label="Hoofdmenu">...</nav></header>
  <main id="main"><h1>Bestelgeschiedenis</h1>...</main>
</body>
```
