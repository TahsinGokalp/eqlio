---
title: Verbergen Sie nicht die ganze Seite vor assistierender Technik
criteria: 1.3.1, 4.1.2
---

## Was das bedeutet

Das `<body>`-Element hat `aria-hidden="true"`. Dieses Attribut entfernt ein Element und alles darin aus dem Barrierefreiheitsbaum; am Body verbirgt es also die ganze Seite. Sehende Nutzende sehen und verwenden weiterhin alles, aber ein Screenreader findet nichts zum Vorlesen oder verhält sich unvorhersehbar, wenn die Nutzenden mit der Tabulatortaste zu Bedienelementen springen, die es angeblich nicht gibt.

Das passiert oft versehentlich. Skripte für Dialoge und Menüs setzen manchmal `aria-hidden` auf den Hintergrund, damit Screenreader-Nutzende in einem geöffneten Dialog bleiben. Durch einen Fehler oder einen Dialog, der direkt im Body liegt, wird dabei unter Umständen der Body selbst verborgen. Manchmal bleibt das Attribut auch zurück, nachdem der Dialog geschlossen wurde.

Die Prüfung findet das Attribut am Body zu dem Zeitpunkt, an dem die Seite getestet wurde. Wenn es nur in bestimmten Zuständen auftritt, testen Sie auch diese Zustände.

## Wen es betrifft

- Screenreader-Nutzende, die womöglich eine leere Seite oder gar keinen Inhalt vorfinden.
- Braillezeilen-Nutzende, aus demselben Grund.
- Menschen, die Sprachsteuerung verwenden; ihre Werkzeuge finden womöglich keine Links oder Schaltflächen zum Aktivieren.

## So beheben Sie das

1. Entfernen Sie `aria-hidden` vom `<body>`. Dort gibt es keine richtige Verwendung dafür.
2. Wenn ein Skript das Attribut hinzufügt, suchen Sie den Code (oft eine Bibliothek für modale Dialoge, ausklappbare Seitenleisten oder Menüs) und ändern Sie ihn so, dass er den Inhalt hinter dem Dialog betrifft, nicht den Body.
3. Damit Fokus und Vorlesen in einem geöffneten modalen Dialog bleiben, verwenden Sie das `inert`-Attribut am Seiteninhalt außerhalb des Dialogs oder ein natives `<dialog>`, das mit `showModal()` geöffnet wird; das übernimmt diese Aufgabe für Sie.
4. Platzieren Sie Dialoge außerhalb des Containers für den Hauptinhalt, damit dieser Container verborgen oder inert gemacht werden kann, ohne den Dialog zu beeinflussen.
5. Sorgen Sie dafür, dass alles, was Sie beim Öffnen eines Dialogs hinzufügen, beim Schließen wieder entfernt wird.

## Beispiele

```html incorrect
<body aria-hidden="true">
  <main>…</main>
  <div role="dialog" aria-modal="true" aria-label="Anmelden">…</div>
</body>
```

```html correct
<body>
  <main inert>…</main>
  <div role="dialog" aria-modal="true" aria-label="Anmelden">…</div>
</body>
```
