---
title: Setzen Sie nur Listenelemente direkt in Listen
criteria: 1.3.1
---

## Was das bedeutet

Ein `<ul>`- oder `<ol>`-Element hat ein direktes Kindelement, das kein `<li>` ist. Listen dürfen nur `<li>`-Elemente enthalten, dazu die nicht dargestellten Elemente `<script>` und `<template>`. Alles andere, etwa ein `<div>`, ein `<p>`, bloßer Text oder ein `<li>`, dessen Rolle mit ARIA geändert wurde, zerstört die Struktur.

Screenreader sagen eine Liste mit der Anzahl ihrer Einträge an („Liste, 5 Einträge“) und lassen Nutzer von Eintrag zu Eintrag springen. Ist die Struktur fehlerhaft, kann die Anzahl falsch sein, manche Inhalte werden übersprungen oder außerhalb der Liste vorgelesen, und das Springen zwischen den Einträgen funktioniert nicht mehr wie erwartet.

Die Prüfung betrachtet nur das Markup. Ob der Inhalt überhaupt eine Liste sein sollte, erkennt sie nicht; ein Mensch sollte bestätigen, dass die Listenstruktur zu dem passt, was angezeigt wird.

## Wen es betrifft

- Screenreader-Nutzer, die sich auf die Ansage von Listen und die Anzahl der Einträge verlassen, um Gruppen zusammengehöriger Inhalte zu verstehen.
- Nutzer einer Braillezeile, bei denen die Listenstruktur bestimmt, wie Inhalte dargestellt werden.
- Menschen, die Lesemodi oder eigene Stylesheets verwenden, die auf korrektes Markup angewiesen sind.

## So beheben Sie das

1. Stellen Sie sicher, dass jedes direkte Kindelement von `<ul>` und `<ol>` ein `<li>` ist.
2. Setzen Sie umschließende Elemente wie `<div>` in das `<li>` hinein statt um es herum.
3. Gehört eine Überschrift oder ein Hinweis zur ganzen Liste, stellen Sie sie vor die Liste, nicht hinein.
4. Ändern Sie die Rolle eines `<li>` oder der Liste selbst nicht mit `role="presentation"` oder einer anderen Rolle, es sei denn, Sie wollen die Listenbedeutung bewusst entfernen.
5. Fügt ein Framework um jeden Eintrag umschließende Elemente ein, konfigurieren Sie es so, dass es das `<li>` direkt ausgibt oder das umschließende Element innerhalb des Eintrags setzt.
6. Ist der Inhalt eigentlich keine Liste, verwenden Sie andere Elemente, statt ihn in eine Liste zu zwängen.

## Beispiele

```html incorrect
<ul>
  <h3>Öffnungszeiten</h3>
  <div><li>Montag bis Freitag: 9:00 bis 18:00 Uhr</li></div>
  <li>Samstag: 10:00 bis 14:00 Uhr</li>
</ul>
```

```html correct
<h3>Öffnungszeiten</h3>
<ul>
  <li>Montag bis Freitag: 9:00 bis 18:00 Uhr</li>
  <li>Samstag: 10:00 bis 14:00 Uhr</li>
</ul>
```
