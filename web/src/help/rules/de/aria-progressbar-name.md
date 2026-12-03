---
title: Geben Sie jeder Fortschrittsanzeige einen Namen
criteria: 1.1.1
---

## Was das bedeutet

Ein Element mit `role="progressbar"` hat keinen zugänglichen Namen. Eine Fortschrittsanzeige zeigt, wie weit eine Aufgabe fortgeschritten ist, etwa ein Upload, eine Installation oder ein mehrstufiges Formular. Sehende Nutzende verstehen sie anhand ihrer Position und des Textes in der Nähe. Assistierende Technik kann den Wert melden, doch ohne Namen sagt ein Screenreader nur „Fortschrittsanzeige, 45 Prozent“, und die Nutzenden wissen nicht, zu welcher Aufgabe sie gehört.

Das ist besonders wichtig, wenn mehrere Dinge gleichzeitig laden oder wenn die Fortschrittsanzeige nach einer Aktion erscheint und die Nutzenden wissen müssen, dass sie mit dem zusammenhängt, was sie gerade getan haben.

Die Prüfung findet Fortschrittsanzeigen ohne Namen. Ob der Name die Aufgabe klar beschreibt oder ob der Wert im Laufe der Aufgabe aktualisiert wird, kann sie nicht beurteilen.

## Wen es betrifft

- Screenreader-Nutzende, die eine Prozentzahl ohne Zusammenhang hören.
- Braillezeilen-Nutzende, die denselben unbeschrifteten Wert sehen.
- Menschen mit kognitiven Beeinträchtigungen, die auf klare Beschriftungen angewiesen sind, um zu verstehen, was auf der Seite passiert.

## So beheben Sie das

1. Gibt es sichtbaren Text, der die Aufgabe beschreibt, geben Sie ihm eine `id` und verweisen Sie mit `aria-labelledby` an der Fortschrittsanzeige darauf.
2. Gibt es keinen sichtbaren Text, fügen Sie ein `aria-label` hinzu, etwa „report.pdf wird hochgeladen“.
3. Erwägen Sie das native `<progress>`-Element, beschriftet mit einem `<label for>`.
4. Halten Sie `aria-valuenow` aktuell, während die Aufgabe fortschreitet. Lässt sich der Fortschritt nicht messen, lassen Sie `aria-valuenow` weg, damit die Anzeige als unbestimmt gemeldet wird.
5. Verwenden Sie `aria-valuetext`, wenn eine bloße Zahl nicht klar ist, zum Beispiel „Schritt 2 von 4“.
6. Teilen Sie den Nutzenden mit, wenn die Aufgabe abgeschlossen ist, zum Beispiel mit einer Statusmeldung, statt die Anzeige stillschweigend verschwinden zu lassen.

## Beispiele

```html incorrect
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100">
  <div class="bar" style="width: 45%"></div>
</div>
```

```html correct
<div role="progressbar" aria-valuenow="45" aria-valuemin="0" aria-valuemax="100"
     aria-label="report.pdf wird hochgeladen">
  <div class="bar" style="width: 45%"></div>
</div>
```
