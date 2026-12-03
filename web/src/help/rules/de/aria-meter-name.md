---
title: Geben Sie jeder Messanzeige einen Namen
criteria: 1.1.1
---

## Was das bedeutet

Ein Element mit `role="meter"` hat keinen zugänglichen Namen. Eine Messanzeige zeigt einen Messwert innerhalb eines bekannten Bereichs, etwa die Speicherbelegung, den Akkustand oder die Stärke eines Passworts. Visuell erklären der Balken und seine Farbe alles, assistierende Technik kann aber nur die Zahl melden. Ohne Namen sagt ein Screenreader also etwa „Messanzeige, 70 Prozent“, ohne Hinweis darauf, was gemessen wird.

Gibt es auf einer Seite mehr als eine Messanzeige, wird das Problem größer: Die Nutzenden hören mehrere Zahlen und können sie nicht auseinanderhalten.

Die Prüfung findet Messanzeigen ganz ohne Namen. Ob der Name, den Sie hinzufügen, den Messwert gut erklärt oder ob der Wert selbst sinnvoll gemeldet wird, kann sie nicht beurteilen.

## Wen es betrifft

- Screenreader-Nutzende, die einen Wert hören, ohne zu wissen, worauf er sich bezieht.
- Braillezeilen-Nutzende, die dieselbe nackte Zahl erhalten.
- Menschen mit kognitiven Beeinträchtigungen, die Vorlesewerkzeuge verwenden, um Grafiken auf dem Bildschirm zu verstehen.

## So beheben Sie das

1. Hat die Messanzeige eine sichtbare Beschriftung, geben Sie der Beschriftung eine `id` und verweisen Sie mit `aria-labelledby` an der Messanzeige darauf.
2. Gibt es keine sichtbare Beschriftung, fügen Sie ein `aria-label` hinzu, das den Messwert benennt, etwa „Belegter Speicher“.
3. Erwägen Sie stattdessen das native `<meter>`-Element, beschriftet mit einem `<label for>`.
4. Ist die bloße Zahl allein nicht aussagekräftig, fügen Sie `aria-valuetext` mit einer lesbaren Fassung hinzu, zum Beispiel „7 von 10 GB“.
5. Verwenden Sie keine Messanzeige für den Fortschritt einer Aufgabe; dafür ist `progressbar` gedacht.

## Beispiele

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Belegter Speicher</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 von 10 GB">
  <div class="fill" style="width: 70%"></div>
</div>
```
