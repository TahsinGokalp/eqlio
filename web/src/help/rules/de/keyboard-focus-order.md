---
title: Lassen Sie die Tab-Reihenfolge der visuellen Reihenfolge folgen
criteria: 2.4.3
---

## Was das bedeutet

Wenn jemand die Tabulatortaste drückt, sollte der Fokus in einer Reihenfolge durch die Seite wandern, die zu ihrer Bedeutung passt, meist in der Reihenfolge, in der der Inhalt gelesen wird. Springt der Fokus hin und her, verlieren Menschen die Orientierung und übersehen womöglich Teile der Seite.

Während des Scans geht ein echter Browser mit der Tabulatortaste durch die Seite. Die Prüfung meldet nie einen Fehler, sondern nur Elemente zur Überprüfung: wenn der Fokus um mehr als eine halbe Bildschirmhöhe auf der Seite nach oben springt und wenn ein Element einen positiven `tabindex` hat. Halte in fixierten oder klebenden Elementen, etwa einer klebenden Kopfzeile, werden bei den Sprüngen nicht berücksichtigt.

Nicht jeder Sprung ist ein Problem: Der Fokus kann zu Recht nach oben zu einer Seitenleiste oder zur nächsten Spalte eines Layouts wechseln. Ob die Reihenfolge noch sinnvoll ist, muss ein Mensch entscheiden; gehen Sie deshalb an den gemeldeten Stellen selbst mit der Tabulatortaste durch die Seite.

## Wen es betrifft

- Tastaturnutzer, die erwarten, dass der Fokus in Lesereihenfolge wandert.
- Nutzer von Bildschirmlupen, die nur einen Teil des Bildschirms sehen und die Orientierung verlieren, wenn der Fokus springt.
- Screenreader-Nutzer, für die die Reihenfolge im Code bestimmt, in welcher Reihenfolge die Seite vorgelesen wird.
- Menschen mit Aufmerksamkeits- oder Gedächtnisschwierigkeiten.

## So beheben Sie das

1. Ordnen Sie die Elemente im Code in derselben Reihenfolge an, in der sie auf dem Bildschirm erscheinen.
2. Verwenden Sie keinen positiven `tabindex` (etwa `tabindex="1"`). Verwenden Sie `tabindex="0"` oder gar keinen `tabindex` und ändern Sie stattdessen die Reihenfolge im Code.
3. Vermeiden Sie CSS, das die visuelle Reihenfolge so ändert, dass sich die Bedeutung ändert, etwa `order`, `flex-direction: row-reverse` oder absolute Positionierung.
4. Gehen Sie mit der Tabulatortaste durch die Seite und prüfen Sie, dass die Reihenfolge sinnvoll ist.

## Beispiele

```html incorrect
<form>
  <label for="name">Name</label>
  <input id="name" tabindex="2">
  <label for="email">E-Mail</label>
  <input id="email" tabindex="1">
  <button tabindex="3">Senden</button>
</form>
```

```html correct
<form>
  <label for="name">Name</label>
  <input id="name">
  <label for="email">E-Mail</label>
  <input id="email">
  <button>Senden</button>
</form>
```
