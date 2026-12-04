---
title: Zeigen Sie, wo der Tastaturfokus ist
criteria: 2.4.7
---

## Was das bedeutet

Wenn jemand die Tabulatortaste drückt, muss sich das Element, das den Fokus erhält, sichtbar verändern, damit man sieht, wo man sich auf der Seite befindet. Während des Scans geht ein echter Browser mit der Tabulatortaste durch die Seite. An jedem Halt vergleicht er das Element und die Fläche darum herum (8 Pixel auf jeder Seite) mit und ohne Fokus.

Die Prüfung meldet einen Fehler, wenn sich auf dem Bildschirm gar nichts ändert, meist weil die Seite den Fokusrahmen des Browsers mit `outline: none` entfernt und nichts an seine Stelle setzt. Zur Überprüfung meldet sie ein Element, wenn die Änderung sehr klein ist oder wenn der Fokus auf einem Element landet, das außerhalb des Bildschirms liegt oder keine Größe hat, etwa auf den Links eines geschlossenen Menüs, das nur aus dem sichtbaren Bereich geschoben wurde.

Die Prüfung erkennt, dass sich etwas geändert hat, aber nicht, ob die Änderung leicht zu bemerken ist. Eine dünne, blasse Linie kann die Prüfung bestehen und trotzdem schwer zu sehen sein. Sehen Sie sich die gemeldeten Elemente selbst an und gehen Sie mit der Tabulatortaste durch die Seite, um zu sehen, wohin der Fokus wandert.

## Wen es betrifft

- Tastaturnutzer, die nicht erkennen, welchen Link oder welche Schaltfläche sie gleich auslösen.
- Menschen mit Sehbehinderung oder Aufmerksamkeitsschwierigkeiten, die einen klaren, kräftigen Fokusindikator brauchen, um nicht den Überblick zu verlieren.
- Menschen, die Schaltersteuerungen oder Sprachsteuerung zusammen mit der Tastatur verwenden.

## So beheben Sie das

1. Geben Sie jedem fokussierbaren Element einen sichtbaren Fokusstil, zum Beispiel mit `:focus-visible`.
2. Verwenden Sie einen Rahmen (`outline`) mit etwas Abstand zum Element, in einer Farbe mit ausreichendem Kontrast zum Element und zum Hintergrund.
3. Setzen Sie niemals `outline: none` oder `outline: 0` ohne einen Ersatz, der mindestens ebenso gut zu sehen ist.
4. Verbergen Sie die Links geschlossener Menüs und Bereiche mit `display: none`, `visibility: hidden` oder dem Attribut `inert`, damit der Fokus nicht auf etwas landet, das man nicht sehen kann.
5. Gehen Sie mit der Tabulatortaste durch die Seite und prüfen Sie, dass Sie immer sehen, wo der Fokus ist.

## Beispiele

```css incorrect
a:focus,
button:focus {
  outline: none;
}
```

```css correct
a:focus-visible,
button:focus-visible {
  outline: 3px solid #1a4fd6;
  outline-offset: 2px;
}
```

```html incorrect
<nav class="menu" style="position: absolute; left: -9999px">
  <a href="/products">Produkte</a>
  <a href="/contact">Kontakt</a>
</nav>
```

```html correct
<nav class="menu" hidden>
  <a href="/products">Produkte</a>
  <a href="/contact">Kontakt</a>
</nav>
```
