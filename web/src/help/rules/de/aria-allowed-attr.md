---
title: Verwenden Sie nur ARIA-Attribute, die zur Rolle des Elements passen
criteria: 4.1.2
---

## Was das bedeutet

Ein Element hat ein `aria-*`-Attribut, das seine Rolle nicht unterstützt. Jede Rolle, ob sie vom HTML-Element selbst oder von einem `role`-Attribut stammt, hat eine Reihe von Zuständen und Eigenschaften, die für sie sinnvoll sind. Eine Schaltfläche kann gedrückt sein, ein Kontrollkästchen kann aktiviert sein, ein Tab kann ausgewählt sein. Eine Schaltfläche kann aber nicht „aktiviert“ und eine Überschrift nicht „erweitert“ sein.

Gehört ein Attribut nicht zur Rolle, ignorieren Browser und assistierende Technik es meist. Die Autorin oder der Autor wollte etwas mitteilen, etwa einen Ein-/Aus-Zustand, doch bei den Nutzenden kommt es nie an. Bei manchen Kombinationen ist das Ergebnis noch schlechter: Ein Screenreader sagt dann eine verwirrende Mischung von Zuständen an, die nicht zum Bildschirm passt.

Die Prüfung vergleicht jedes Attribut mit der Liste der für die Rolle erlaubten Attribute. Was Sie beabsichtigt haben, kann sie nicht erkennen. Sie müssen also entscheiden, ob das Attribut oder die Rolle falsch ist.

## Wen es betrifft

- Screenreader-Nutzende, denen Zustandsinformationen fehlen oder die Zustände hören, die für das Bedienelement keinen Sinn ergeben.
- Braillezeilen-Nutzende, die dieselben fehlenden oder widersprüchlichen Informationen erhalten.
- Menschen, die Sprachsteuerung oder Schaltersteuerung verwenden; diese Werkzeuge beschreiben und bedienen Bedienelemente anhand von Rollen und Zuständen.

## So beheben Sie das

1. Stellen Sie fest, welche Rolle das Element hat. Ohne `role`-Attribut ist das die eingebaute Rolle des Elements, zum Beispiel `button` für `<button>`.
2. Überlegen Sie, was Sie ausdrücken möchten. Soll eine Umschaltfläche „ein“ oder „aus“ melden, ist das unterstützte Attribut `aria-pressed`, nicht `aria-checked`.
3. Ersetzen Sie das Attribut durch eines, das die Rolle unterstützt, oder entfernen Sie es, wenn nichts mitgeteilt werden muss.
4. Verhält sich das Widget tatsächlich wie ein anderes Bedienelement, passen Sie die Rolle (oder besser das Element) an, zum Beispiel ein echtes Kontrollkästchen statt einer Schaltfläche mit aktiviertem Zustand.
5. Globale Attribute wie `aria-label`, `aria-describedby` und `aria-hidden` sind bei den meisten Rollen erlaubt; bei dieser Regel geht es meist um Zustandsattribute.
6. Testen Sie das Ergebnis mit einem Screenreader, um sicherzugehen, dass der Zustand angesagt und bei Änderungen aktualisiert wird.

## Beispiele

```html incorrect
<button type="button" aria-checked="true">Fett</button>
<h2 aria-expanded="false">Versanddetails</h2>
```

```html correct
<button type="button" aria-pressed="true">Fett</button>
<h2><button type="button" aria-expanded="false">Versanddetails</button></h2>
```
