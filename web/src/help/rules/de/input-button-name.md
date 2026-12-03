---
title: Geben Sie Eingabe-Schaltflächen eine Textbeschriftung
criteria: 4.1.2
---

## Was das bedeutet

Ein `<input>` vom Typ `button`, `submit` oder `reset` hat keinen zugänglichen Namen. Bei diesen Schaltflächen kommt die sichtbare Beschriftung aus dem Attribut `value`. Ein Input mit `type="button"` ohne `value` oder mit leerem Wert erscheint als leere Schaltfläche, und assistierende Technik sagt nur „Schaltfläche“ an, ohne zu sagen, was sie tut.

Inputs vom Typ `submit` und `reset` erhalten vom Browser eine Standardbeschriftung (etwa „Senden“, „Zurücksetzen“), wenn `value` fehlt, und bestehen die Prüfung daher meist. Die Regel meldet sie trotzdem, wenn ausdrücklich `value=""` gesetzt ist, denn das entfernt diese Standardbeschriftung.

Die Prüfung erkennt, ob ein Name vorhanden ist. Ob „Los“ oder „OK“ im Zusammenhang klar genug ist, erkennt sie nicht; ein Mensch sollte die Beschriftung zusammen mit dem zugehörigen Formular lesen.

## Wen es betrifft

- Screenreader-Nutzer, die „Schaltfläche“ hören, ohne zu erfahren, was sie bewirkt.
- Nutzer der Sprachsteuerung, die einen Namen brauchen, den sie sagen können, um die Schaltfläche zu betätigen.
- Sehende Nutzer, die ein leeres oder unklares Bedienelement sehen, wenn `value` fehlt.
- Menschen mit kognitiven Beeinträchtigungen, die auf klare, eindeutige Beschriftungen angewiesen sind.

## So beheben Sie das

1. Fügen Sie ein `value`-Attribut hinzu, das sagt, was die Schaltfläche tut: `value="Suchen"`, `value="In den Warenkorb"`.
2. Wählen Sie ein konkretes Verb statt eines allgemeinen; „Nachricht senden“ ist klarer als „Absenden“.
3. Brauchen Sie ein Symbol oder komplexeren Inhalt, verwenden Sie stattdessen ein `<button>`-Element, das Text und Bilder enthalten kann.
4. Verwenden Sie `aria-label` nur, wenn die Schaltfläche auf keinem anderen Weg sichtbaren Text erhalten kann, und halten Sie es mit einem angezeigten Symbol stimmig.
5. Entfernen Sie `value=""` von Inputs vom Typ `submit` und `reset`, sofern Sie es nicht durch echten Text ersetzen.
6. Vermeiden Sie `type="reset"`, wo es geht; man betätigt es leicht versehentlich, und es löscht die Eingaben des Nutzers.

## Beispiele

```html incorrect
<input type="button" onclick="applyFilters()">
<input type="submit" value="">
```

```html correct
<input type="button" value="Filter anwenden" onclick="applyFilters()">
<input type="submit" value="Nachricht senden">
```
