---
title: Bieten Sie eine Möglichkeit, wiederholte Inhalte zu überspringen
criteria: 2.4.1
---

## Was das bedeutet

Die Seite bietet keine Möglichkeit, Blöcke zu umgehen, die sich auf jeder Seite wiederholen, etwa den Kopfbereich der Website und die Hauptnavigation. Die Prüfung sucht nach mindestens einem der folgenden Mittel: einer `<main>`-Landmark (oder `role="main"`), einem Sprunglink zum Hauptinhalt oder Überschriften, die den Beginn von Abschnitten kennzeichnen. Sie hat keines davon gefunden.

Ohne diese Mittel müssen Tastaturnutzende auf jeder Seite mit der Tabulatortaste durch alle Menüpunkte gehen, bevor sie den Inhalt erreichen, und Screenreader-Nutzende haben keinen schnellen Weg dorthin, wo die Seite eigentlich beginnt.

Die automatische Prüfung kann nur bestätigen, dass eines dieser Mittel vorhanden ist. Ob ein Sprunglink tatsächlich funktioniert, ob das `<main>`-Element den richtigen Inhalt umschließt oder ob die Überschriften sinnvoll gesetzt sind, kann sie nicht beurteilen. Testen Sie das von Hand.

## Wen es betrifft

- Tastaturnutzende, die auf jeder Seite womöglich Dutzende Tastendrücke brauchen, um an der Navigation vorbeizukommen.
- Screenreader-Nutzende, die sich mit Landmarks und Überschriften auf einer Seite bewegen.
- Menschen mit motorischen Beeinträchtigungen, die Schalter oder andere langsame Eingabemethoden verwenden und für die jeder zusätzliche Schritt aufwendig ist.

## So beheben Sie das

1. Umschließen Sie den Hauptinhalt jeder Seite mit einem einzigen `<main>`-Element.
2. Verwenden Sie `<header>`, `<nav>` und `<footer>` für die übrigen Bereiche, damit assistierende Technik sie als Landmarks auflisten kann.
3. Fügen Sie als erstes fokussierbares Element einen Link „Zum Hauptinhalt springen“ hinzu. Er darf verborgen sein, bis er den Fokus erhält, muss dann aber sichtbar werden.
4. Lassen Sie den Sprunglink auf die `id` des Hauptinhalts verweisen und prüfen Sie, dass der Fokus bei der Verwendung tatsächlich dorthin wechselt.
5. Geben Sie dem Hauptinhalt eine Überschrift, meist ein `<h1>`, damit auch die Navigation über Überschriften funktioniert.

## Beispiele

```html incorrect
<body>
  <div class="header"><div class="nav">...</div></div>
  <div class="content"><div class="title">Bestellverlauf</div>...</div>
</body>
```

```html correct
<body>
  <a href="#main" class="skip-link">Zum Hauptinhalt springen</a>
  <header><nav aria-label="Hauptnavigation">...</nav></header>
  <main id="main"><h1>Bestellverlauf</h1>...</main>
</body>
```
