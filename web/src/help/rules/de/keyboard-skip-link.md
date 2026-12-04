---
title: Beginnen Sie die Seite mit einem funktionierenden Sprunglink
criteria: 2.4.1
---

## Was das bedeutet

Mit einem Sprunglink können Tastaturnutzer die Kopfzeile und die Navigation überspringen, die sich auf jeder Seite wiederholen, und direkt zum Hauptinhalt gelangen. Er ist meist der erste Link der Seite und bleibt verborgen, bis er den Fokus erhält.

Während des Scans geht ein echter Browser mit der Tabulatortaste durch die Seite. Die Prüfung meldet einen Fehler, wenn einer der ersten drei Tabulatorhalte ein Link zu einer Stelle auf derselben Seite ist, sein Ziel aber nicht existiert oder der Fokus beim Folgen nicht dorthin wechselt. Zur Überprüfung meldet sie die Seite, wenn unter den ersten Halten kein solcher Link ist und vor dem Hauptinhalt mindestens fünf Halte liegen, auf einer Seite ohne `<main>`-Landmark zehn.

Auch eine Seite ohne Sprunglink kann das Umgehen der wiederholten Blöcke über Landmarks und Überschriften ermöglichen, zwischen denen Screenreader-Nutzer springen können. Ob das genügt, kann die Prüfung nicht beurteilen; bei den zur Überprüfung gemeldeten Seiten entscheidet ein Mensch.

## Wen es betrifft

- Tastaturnutzer, die sonst auf jeder Seite mit der Tabulatortaste durch die ganze Navigation gehen müssten.
- Menschen, die Schaltersteuerungen oder andere langsame Eingabemethoden verwenden und für die jeder zusätzliche Schritt aufwendig ist.
- Nutzer von Bildschirmlupen, die womöglich nicht sehen, wo der Hauptinhalt beginnt.

## So beheben Sie das

1. Machen Sie einen Link „Zum Hauptinhalt springen“ zum ersten fokussierbaren Element der Seite.
2. Lassen Sie ihn auf die `id` des Hauptinhalts verweisen, zum Beispiel `href="#main"` und `<main id="main">`.
3. Wechselt der Fokus beim Folgen des Links nicht in jedem Browser, fügen Sie dem Ziel `tabindex="-1"` hinzu.
4. Der Link darf verborgen sein, bis er den Fokus erhält, muss dann aber sichtbar werden.
5. Folgen Sie dem Link mit der Tastatur und prüfen Sie, dass der nächste Druck auf die Tabulatortaste zum ersten Element im Hauptinhalt führt.

## Beispiele

```html incorrect
<a href="#content" class="skip-link">Zum Hauptinhalt springen</a>
<header>…</header>
<main>…</main>
```

```html correct
<a href="#main" class="skip-link">Zum Hauptinhalt springen</a>
<header>…</header>
<main id="main" tabindex="-1">…</main>
```

```css correct
.skip-link {
  position: absolute;
  left: -9999px;
}

.skip-link:focus {
  left: 1rem;
  top: 1rem;
}
```
