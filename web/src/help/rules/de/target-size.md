---
title: Machen Sie Klick- und Touch-Ziele groß genug oder halten Sie Abstand
criteria: 2.5.8
---

## Was das bedeutet

Ein Link, eine Schaltfläche oder ein anderes Bedienelement ist kleiner als 24 mal 24 CSS-Pixel und liegt so nah an einem anderen Bedienelement, dass um es herum nicht genug Platz ist. Kleine, dicht gedrängte Ziele verfehlt man leicht, und ein Abrutschen von Finger oder Zeiger löst das falsche aus.

Ein kleines Ziel ist zulässig, wenn es genug Abstand hat: Stellen Sie sich einen Kreis mit 24 Pixeln Durchmesser vor, dessen Mittelpunkt auf dem Ziel liegt; dieser Kreis darf weder ein anderes Ziel noch den Kreis eines anderen kleinen Ziels berühren. Es gibt außerdem Ausnahmen, zum Beispiel Links innerhalb eines Satzes, Bedienelemente, deren Größe der Browser und nicht die Seite bestimmt, und Fälle, in denen ein anderes Bedienelement auf der Seite dasselbe in ausreichender Größe leistet.

## Wen es betrifft

- Menschen mit Tremor, eingeschränkter Geschicklichkeit oder anderen motorischen Einschränkungen.
- Menschen, die Touchscreens verwenden, besonders mit größeren Fingern oder unterwegs.
- Menschen mit Sehbehinderung, die vergrößern und einen Zeiger weniger genau führen.
- Ältere Menschen und alle, die ein Gerät mit einem weniger genauen Zeiger verwenden.

## So beheben Sie das

1. Geben Sie dem Bedienelement mit `min-width`, `min-height` oder Innenabstand eine Größe von mindestens 24 mal 24 CSS-Pixeln; bei Hauptaktionen planen Sie mehr ein.
2. Ist ein kleines Symbol nötig, lassen Sie das Symbol klein, vergrößern Sie aber die anklickbare Fläche darum herum mit Innenabstand.
3. Andernfalls sorgen Sie für genug Abstand zwischen benachbarten Zielen, damit sich ihre 24-Pixel-Kreise nicht überschneiden.
4. Prüfen Sie, ob eine Ausnahme greift, etwa bei einem Link im Fließtext; dann kann das Ziel so bleiben, wie es ist.

Die Prüfung misst Größe und Abstand der Ziele so, wie sie dargestellt werden. Die Ausnahmen kann sie nicht immer beurteilen, und Ziele, die andere Inhalte überlappen, müssen unter Umständen von Hand geprüft werden.

## Beispiele

```html incorrect
<button type="button" aria-label="Zurück" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Weiter" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Zurück" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Weiter" style="min-width: 24px; min-height: 24px">›</button>
```
