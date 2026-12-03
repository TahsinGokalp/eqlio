---
title: Verwenden Sie eindeutige IDs für Elemente, auf die Beschriftungen und ARIA verweisen
criteria: 4.1.2
---

## Was das bedeutet

Zwei oder mehr Elemente auf der Seite haben dieselbe `id`, und diese `id` wird von einem `<label for>` oder einem ARIA-Attribut wie `aria-labelledby`, `aria-describedby` oder `aria-controls` verwendet. Eine `id` sollte genau ein Element kennzeichnen. Ist das nicht so, wählt der Browser nur eines davon aus, meist das erste, und der Verweis landet womöglich beim falschen Element.

Die Folge ist ein Formularfeld mit der falschen Beschriftung, eine Schaltfläche, die durch eine unpassende Meldung beschrieben wird, oder ein Bedienelement, das auf den falschen Bereich verweist. Auf dem Bildschirm sieht nichts falsch aus, doch assistierende Technik teilt den Nutzenden etwas anderes mit, als sie sehen.

Die automatische Prüfung findet doppelte `id`-Werte, auf die verwiesen wird. Welches Element das Ziel sein sollte, kann sie nicht erkennen; das müssen Sie anhand des Inhalts entscheiden.

## Wen es betrifft

- Screenreader-Nutzende, die womöglich eine Beschriftung oder Beschreibung hören, die zu einem anderen Feld gehört.
- Menschen, die Sprachsteuerung verwenden, die die sichtbare Beschriftung aussprechen und feststellen, dass der Browser für das Feld einen anderen Namen kennt.
- Menschen, die auf eine Beschriftung klicken, um ein Feld zu fokussieren oder umzuschalten, wenn der Klick bei einem anderen Feld ankommt.

## So beheben Sie das

1. Suchen Sie auf der Seite nach jeder gemeldeten `id` und ermitteln Sie alle Elemente, die sie verwenden.
2. Geben Sie jedem Element eine eigene `id` und passen Sie die Werte von `for`, `aria-labelledby`, `aria-describedby` oder `aria-controls` an, die darauf verweisen.
3. Erscheint dieselbe Komponente mehrmals, erzeugen Sie die `id`-Werte im Code (zum Beispiel mit einem Zähler oder einer Hilfsfunktion des Frameworks), statt sie fest einzutragen.
4. Prüfen Sie, dass verborgene Kopien, etwa eine mobile und eine Desktop-Fassung desselben Formulars, keine `id`-Werte doppelt verwenden.
5. Testen Sie die korrigierten Felder mit einem Screenreader, um sicherzugehen, dass jedes die richtige Beschriftung ansagt.

## Beispiele

```html incorrect
<label for="qty">Anzahl Tassen</label>
<input id="qty" type="number">
<label for="qty">Anzahl Teller</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Anzahl Tassen</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Anzahl Teller</label>
<input id="qty-plates" type="number">
```
