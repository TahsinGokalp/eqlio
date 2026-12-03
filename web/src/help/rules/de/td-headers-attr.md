---
title: Lassen Sie headers-Attribute auf Kopfzellen derselben Tabelle verweisen
criteria: 1.3.1
---

## Was das bedeutet

Eine Tabellenzelle hat ein `headers`-Attribut, aber einer oder mehrere der `id`-Werte darin passen zu keiner Zelle derselben Tabelle. Die `id` ist vielleicht falsch geschrieben, gehört zu einer Zelle in einer anderen Tabelle, fehlt ganz oder verweist auf die Zelle selbst.

Das Attribut `headers` nennt die Kopfzellen, die eine Datenzelle beschreiben, damit ein Screenreader sie ansagen kann, während sich der Nutzer durch die Tabelle bewegt. Ist der Bezug fehlerhaft, hört der Nutzer die falschen Kopfzellen oder gar keine und verliert den Überblick, was ein Wert bedeutet.

## Wen es betrifft

- Screenreader-Nutzer, die auf die angesagten Kopfzellen angewiesen sind, um jeden Wert zu verstehen.
- Nutzer einer Braillezeile, die eine Zelle nach der anderen lesen.
- Menschen, die Werkzeuge nutzen, die Tabellen in andere Formate umwandeln, etwa Lesemodi.

## So beheben Sie das

1. Prüfen Sie für jede `id` im `headers`-Attribut, ob es in derselben Tabelle eine Kopfzelle mit genau dieser `id` gibt. Die Werte unterscheiden Groß- und Kleinschreibung und werden durch Leerzeichen getrennt.
2. Korrigieren Sie falsch geschriebene Werte und entfernen Sie Werte, die es nicht mehr gibt.
3. Stellen Sie sicher, dass eine Zelle nicht ihre eigene `id` nennt.
4. Geben Sie jeder Kopfzelle eine eindeutige `id` und verwenden Sie für diese Zellen `<th>`.
5. Bei einer einfachen Tabelle mit einer Zeile Spaltenüberschriften und eventuell einer Spalte Zeilenüberschriften können Sie `headers` meist entfernen und stattdessen `<th>` mit `scope` verwenden.

Die Prüfung stellt fest, ob die Verweise aufgelöst werden. Ob die gewählten Kopfzellen für jede Zelle die richtigen sind, erkennt sie nicht; lesen Sie die Tabelle mit einem Screenreader oder prüfen Sie die Zuordnung von Hand.

## Beispiele

```html incorrect
<table>
  <tr><th id="item">Artikel</th><th id="price">Preis</th></tr>
  <tr><td headers="itme">Tee</td><td headers="cost">3,50</td></tr>
</table>
```

```html correct
<table>
  <tr><th id="item">Artikel</th><th id="price">Preis</th></tr>
  <tr><td headers="item">Tee</td><td headers="price">3,50</td></tr>
</table>
```
