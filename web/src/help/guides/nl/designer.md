---
title: Toegankelijkheid voor ontwerpers
summary: Contrast, grootte van het aanwijsgebied, de focusindicator, niet alleen op kleur vertrouwen, en beweging.
---

Veel drempels worden bepaald voordat er code is geschreven: in de kleuren van het palet, de grootte van een knop, het uiterlijk van de focustoestand of een animatie die niet te stoppen is. Ze in het ontwerp oplossen kost veel minder dan ze later in elke component oplossen. Deze gids behandelt wat je in het ontwerp vastlegt en in de specificatie overdraagt. Elk gedeelte linkt naar de regels die het controleren en naar de succescriteria erachter.

## Geef tekst en bedieningselementen genoeg contrast

Tekst heeft een contrastverhouding van minstens 4,5:1 nodig tegen de achtergrond; grote tekst (24 px, of ongeveer 18,7 px vet) heeft 3:1 nodig. De randen van velden en knoppen, pictogrammen die betekenis dragen en de focusindicator hebben 3:1 nodig tegen wat ernaast staat. Lichtgrijze placeholdertekst en witte tekst op een felle merkkleur zijn de meest voorkomende fouten.

- Controleer elk paar tekst- en achtergrondkleuren in het palet, in elk thema, voordat het palet vastligt. De kleurcontrasttool van Eqlio controleert een heel palet in één keer.
- Controleer tekst op afbeeldingen en kleurverlopen op het lichtste punt erachter, of zet de tekst op een effen achtergrond.
- Uitgeschakelde bedieningselementen zijn uitgezonderd, maar moeten nog wel als bedieningselement herkenbaar zijn.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Maak doelen groot genoeg om te raken

Kleine, dicht op elkaar staande bedieningselementen zijn moeilijk te raken voor mensen met een tremor, met beperkte fijne motoriek of op een telefoon. Elk doel heeft minstens 24 bij 24 CSS-pixels nodig, of genoeg ruimte eromheen dat een cirkel van 24 pixels met het doel als middelpunt geen ander doel raakt. Streef op touchscreens waar het kan naar 44 bij 44.

- Maak de hele rij, kaart of het hele label klikbaar, niet alleen het kleine pictogram of de tekst erin.
- Laat ruimte tussen pictogramknoppen in werkbalken en tussen links in dichte lijsten.
- Links in lopende tekst zijn uitgezonderd, maar zet niet meerdere korte links op één regel op elkaar.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Ontwerp een focusindicator die mensen kunnen zien

Toetsenbordgebruikers volgen de focus zoals muisgebruikers de aanwijzer volgen. Wordt de focustoestand weggehaald of verandert die nauwelijks, dan raken ze de weg kwijt. Ontwerp de focustoestand samen met de hovertoestand, voor elke interactieve component, en zorg dat vaste headers en banners hem nooit bedekken.

- Gebruik een doorgetrokken outline van minstens 2 px dik met een contrast van 3:1 tegen de achtergrond, met een kleine afstand zodat hij het element niet raakt.
- Vertrouw niet alleen op een kleurverandering of een vage schaduw.
- Toon hem in elk geval bij toetsenbordfocus; met `:focus-visible` kun je hem bij muisklikken weglaten.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## Vertrouw niet alleen op kleur

Ongeveer een op de twaalf mannen ziet sommige kleuren anders dan de meeste mensen, en kleur gaat helemaal verloren in modi met geforceerde kleuren en op sommige schermen. Wat kleur zegt, moet ook iets anders zeggen: tekst, een pictogram, een patroon of een vorm.

- Onderstreep links in lopende tekst, of laat ze door meer dan kleur verschillen van de tekst eromheen.
- Markeer fouten, verplichte velden en statussen naast een kleur ook met tekst of een pictogram.
- Label in grafieken de lijnen en segmenten direct of gebruik patronen, niet alleen een kleurenlegenda.

```html incorrect
<p>Lees eerst onze <a href="/terms" style="color: #2563eb; text-decoration: none">voorwaarden</a>.</p>
<span style="color: #dc2626">Mislukt</span>
```

```html correct
<p>Lees eerst onze <a href="/terms" style="color: #2563eb; text-decoration: underline">voorwaarden</a>.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Mislukt</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Laat lay-outs opnieuw schikken en tekst groeien

Mensen zoomen naar 200 % en meer, vergroten de tekst of vergroten de tekstafstand om te kunnen lezen. Een ontwerp dat maar op één grootte werkt, verbergt content of laat die overlappen. Ontwerp voor een weergave van 320 px breed, en laat containers met hun tekst meegroeien in plaats van hun hoogte vast te zetten.

- Bij 320 px scrolt content maar in één richting; datatabellen, kaarten en diagrammen mogen in hun eigen vak zijwaarts scrollen.
- Laat ruimte voor vertaalde tekst, die een derde langer kan zijn dan Engels.
- Zet zoomen op mobiel niet uit.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Houd beweging rustig en onder controle van de gebruiker

Bewegende, knipperende of scrollende content trekt de blik weg van de taak, maakt lezen moeilijk voor mensen met aandachts- of leesproblemen, en grote bewegingen kunnen mensen met een evenwichtsstoornis misselijk maken. Alles wat vanzelf langer dan vijf seconden beweegt, heeft een manier nodig om het te pauzeren, te stoppen of te verbergen, en niets mag vaker dan drie keer per seconde flitsen.

- Geef carrousels en automatisch afspelende video's een zichtbare pauzeknop, en start ze niet met geluid.
- Respecteer de instelling voor minder beweging met een rustiger alternatief, niet alleen met een kortere animatie.
- Gebruik beweging om een verandering uit te leggen, niet als versiering.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
