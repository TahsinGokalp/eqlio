---
title: Geben Sie jedem Tooltip lesbaren Text
criteria: 4.1.2
---

## Was das bedeutet

Ein Element mit `role="tooltip"` hat keinen zugänglichen Namen. Ein Tooltip ist nur dazu da, einen kurzen Text aufzunehmen. Ist er leer oder sein Inhalt vor assistierender Technik verborgen, erreicht die zusätzliche Information Screenreader-Nutzende nie.

Tooltips werden oft erst kurz vor dem Erscheinen per Skript gefüllt oder enthalten nur ein Symbol. Läuft die Prüfung, während der Tooltip leer ist, oder steht der Text an einer Stelle, die assistierende Technik nicht erreicht, meldet sie dieses Problem.

Die Prüfung erkennt, dass der Tooltip keinen Namen hat. Ob das Bedienelement, das den Tooltip öffnet, tatsächlich auf ihn verweist oder ob der Text hilfreich ist, kann sie nicht beurteilen; prüfen Sie das von Hand.

## Wen es betrifft

- Screenreader-Nutzende, denen Hinweise, Tastenkürzel oder Anleitungen zu Feldern entgehen, die Sehende beim Darüberfahren mit der Maus sehen.
- Tastaturnutzende, die darauf angewiesen sind, dass assistierende Technik den Tooltip vorliest, wenn ein Bedienelement den Fokus erhält.
- Menschen mit kognitiven Beeinträchtigungen, die von der zusätzlichen Erklärung profitieren, wenn sie sowohl sichtbar ist als auch angesagt wird.

## So beheben Sie das

1. Setzen Sie den Text des Tooltips in das Element mit `role="tooltip"`. Einfacher Textinhalt ist die zuverlässigste Quelle für einen Namen.
2. Muss der Tooltip optisch kompakt bleiben, können Sie stattdessen `aria-label` oder `aria-labelledby` verwenden; einfacher Textinhalt ist aber meist besser.
3. Setzen Sie kein `aria-hidden="true"` auf den Tooltip oder seinen Text.
4. Verbinden Sie den Tooltip mit dem Bedienelement, das er beschreibt, über `aria-describedby` an diesem Bedienelement, das auf die `id` des Tooltips verweist. Sonst hat der Text zwar einen Namen, wird aber nie im richtigen Moment angesagt.
5. Füllt Ihr Skript den Tooltip erst später, stellen Sie sicher, dass er nie leer auf der Seite verbleibt; entfernen Sie ihn oder lassen Sie den Text stehen.
6. Verwenden Sie Tooltips nur für kurze, nicht wesentliche Hinweise. Informationen, die zum Erledigen einer Aufgabe nötig sind, gehören direkt auf die Seite.

## Beispiele

```html incorrect
<button aria-describedby="tip-save">Speichern</button>
<div role="tooltip" id="tip-save"></div>
```

```html correct
<button aria-describedby="tip-save">Speichern</button>
<div role="tooltip" id="tip-save">Speichert einen Entwurf. Mit Strg+S können Sie jederzeit speichern.</div>
```
