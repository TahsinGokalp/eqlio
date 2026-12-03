---
title: Halten Sie verborgene Inhalte aus der Fokus-Reihenfolge heraus
criteria: 4.1.2
---

## Was das bedeutet

Ein Element mit `aria-hidden="true"` kann trotzdem den Tastaturfokus erhalten, entweder weil es selbst fokussierbar ist oder weil es Links, Schaltflächen, Formularfelder oder Elemente mit einem `tabindex` von null oder mehr enthält. `aria-hidden` entfernt Inhalte aus dem, was assistierende Technik meldet, hindert den Browser aber nicht daran, den Fokus dorthin zu setzen.

Das Ergebnis ist ein „Geisterhalt“ in der Tabulator-Reihenfolge. Screenreader-Nutzende drücken die Tabulatortaste und landen auf etwas, das ohne Namen und Rolle oder gar nicht angesagt wird. Sie können nicht erkennen, was den Fokus hat oder was passiert, wenn sie die Eingabetaste drücken.

Typische Ursachen sind Menüs außerhalb des sichtbaren Bereichs, Karussells, die inaktive Folien verbergen, oder doppelte Inhalte, die vor Screenreadern verborgen, aber nicht zugleich unfokussierbar gemacht wurden.

## Wen es betrifft

- Screenreader-Nutzende, die auf stumme oder bedeutungslose Fokushalte stoßen.
- Sehbehinderte Menschen, die mit der Tastatur arbeiten und womöglich nicht mehr wissen, wo der Fokus ist, wenn er auf verborgenen oder nicht sichtbaren Inhalten landet.
- Menschen, die Sprachsteuerung verwenden und das fokussierte Element womöglich nicht ansteuern können.

## So beheben Sie das

1. Entscheiden Sie, ob der Inhalt vor allen verborgen sein soll. Soll er gerade nicht sichtbar sein, verbergen Sie ihn vollständig mit dem `hidden`-Attribut oder `display: none`; dann brauchen Sie `aria-hidden` gar nicht.
2. Bleibt der Inhalt sichtbar, soll aber übersprungen werden, machen Sie alles darin unfokussierbar: Fügen Sie Links und selbst gebauten Bedienelementen `tabindex="-1"` und Formularfeldern `disabled` hinzu, oder verwenden Sie das `inert`-Attribut am Container.
3. Soll der Inhalt bedienbar sein, entfernen Sie stattdessen `aria-hidden`.
4. Denken Sie daran, diese Änderungen rückgängig zu machen, wenn der Inhalt wieder aktiv wird, etwa wenn sich ein Menü öffnet oder eine Folie zur aktuellen wird.
5. Die Prüfung findet fokussierbare Inhalte in verborgenen Bereichen; gehen Sie die Seite mit der Tabulatortaste durch, um sicherzugehen, dass der Fokus nie verschwindet.

## Beispiele

```html incorrect
<nav id="mobile-menu" class="offscreen" aria-hidden="true">
  <a href="/">Startseite</a>
  <a href="/contact">Kontakt</a>
</nav>
```

```html correct
<nav id="mobile-menu" class="offscreen" hidden>
  <a href="/">Startseite</a>
  <a href="/contact">Kontakt</a>
</nav>
```

```html incorrect
<div aria-hidden="true">
  <button type="button">Vorherige Folie</button>
</div>
```

```html correct
<div aria-hidden="true">
  <button type="button" tabindex="-1">Vorherige Folie</button>
</div>
```
