---
title: Lassen Sie das fokussierte Element nicht hinter fixierten Inhalten verschwinden
criteria: 2.4.11
---

## Was das bedeutet

Wenn ein Element den Tastaturfokus erhält, muss zumindest ein Teil davon sichtbar bleiben. Klebende Kopfzeilen, Cookie-Banner, Chat-Schaltflächen und andere fixierte oder klebende Elemente bleiben beim Scrollen oft auf dem Bildschirm und können das Element verdecken, das gerade den Fokus erhalten hat.

Während des Scans geht ein echter Browser mit der Tabulatortaste durch die Seite. Die Prüfung meldet einen Fehler, wenn das fokussierte Element ganz von einem fixierten oder klebenden Element mit eigenem Hintergrund verdeckt wird. Zur Überprüfung meldet sie ein Element, wenn das verdeckende Element keinen eigenen Hintergrund hat, weil das fokussierte Element dann noch durchscheinen kann. Nur teilweise verdeckte Elemente werden nicht gemeldet.

Die Prüfung betrachtet die Seite so, wie sie geladen wurde. Banner, die später erscheinen, oder Menüs, die sich über den Inhalt öffnen, können den Fokus in anderen Situationen verdecken; gehen Sie deshalb auch selbst mit der Tabulatortaste durch die Seite.

## Wen es betrifft

- Tastaturnutzer, die die Orientierung verlieren, wenn das fokussierte Element hinter einem Banner verschwindet.
- Menschen mit Sehbehinderung, die Zoom verwenden und bei denen fixierte Elemente einen größeren Teil des Bildschirms einnehmen.
- Menschen mit Aufmerksamkeits- oder Gedächtnisschwierigkeiten, die sehen müssen, was sie gleich auslösen.

## So beheben Sie das

1. Geben Sie dem scrollenden Container (oft `html`) ein `scroll-padding-top` in der Höhe einer klebenden Kopfzeile, damit fokussierte Elemente unterhalb davon in den sichtbaren Bereich gescrollt werden.
2. Verwenden Sie `scroll-margin` für Elemente, die zusätzlichen Abstand brauchen, zum Beispiel vor einer klebenden Fußzeile.
3. Platzieren Sie Cookie- und andere Banner so, dass sie den Inhalt nicht verdecken, zum Beispiel oben auf der Seite im normalen Fluss.
4. Lassen Sie Banner und Chatfenster schließen und öffnen Sie sie nicht auf jeder Seite erneut.
5. Gehen Sie auch bei starker Vergrößerung mit der Tabulatortaste durch die Seite und prüfen Sie, dass das fokussierte Element immer zu sehen ist.

## Beispiele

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
