---
title: Laat vaste content het element met focus niet bedekken
criteria: 2.4.11
---

## Wat het betekent

Wanneer een element de toetsenbordfocus krijgt, moet ten minste een deel ervan zichtbaar blijven. Sticky headers, cookiebanners, chatknoppen en andere vaste of sticky elementen blijven vaak in beeld terwijl de pagina scrolt, en kunnen het element bedekken dat net de focus heeft gekregen.

Tijdens de scan drukt een echte browser met Tab door de pagina. De controle meldt een fout wanneer het element met focus helemaal wordt bedekt door een vast of sticky element met een eigen achtergrond. Ze meldt een element ter beoordeling wanneer het bedekkende element geen achtergrond heeft, omdat het element met focus er dan misschien nog doorheen te zien is. Elementen die maar gedeeltelijk worden bedekt, worden niet gemeld.

De controle bekijkt de pagina zoals die is geladen. Banners die later verschijnen, of menu's die over de content openklappen, kunnen de focus in andere situaties bedekken, dus druk zelf ook met Tab door de pagina.

## Wie het treft

- Toetsenbordgebruikers, die kwijtraken waar ze zijn wanneer het element met focus achter een banner verdwijnt.
- Slechtziende mensen die zoomen, voor wie vaste elementen een groter deel van het scherm innemen.
- Mensen met aandachts- of geheugenproblemen, die moeten zien wat ze gaan activeren.

## Hoe je het oplost

1. Voeg `scroll-padding-top` met de hoogte van een sticky header toe aan de scrollcontainer (vaak `html`), zodat elementen met focus eronder in beeld worden gescrold.
2. Gebruik `scroll-margin` voor elementen die extra ruimte nodig hebben, bijvoorbeeld boven een sticky footer.
3. Plaats cookie- en andere banners zo dat ze de content niet bedekken, bijvoorbeeld bovenaan de pagina in de normale flow.
4. Laat mensen banners en chatvensters sluiten, en open ze niet op elke pagina opnieuw.
5. Druk met Tab door de pagina, ook bij sterk inzoomen, en controleer dat het element met focus altijd te zien is.

## Voorbeelden

```css incorrect
.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```

```css correct
html {
  scroll-padding-top: 96px;
}

.site-header {
  position: sticky;
  top: 0;
  height: 80px;
  background: #fff;
}
```
