---
title: Sorgen Sie dafür, dass jede Kopfzelle einer Tabelle Daten beschreibt
criteria: 1.3.1
---

## Was das bedeutet

Eine Datentabelle hat eine Kopfzelle, ausgezeichnet mit `<th>` oder einer Kopfzellen-Rolle, die keine Datenzellen beschreibt. Oft hat eine Spaltenüberschrift keine Zellen darunter, eine Zeilenüberschrift keine Zellen daneben, oder `<th>` wurde nur verwendet, um Text fett darzustellen.

Screenreader nutzen Kopfzellen, um Nutzern mitzuteilen, in welcher Zeile und Spalte sie sich befinden. Eine Kopfzelle, die nichts beschreibt, macht die Tabellenstruktur verwirrend und kann bedeuten, dass die tatsächliche Beziehung zwischen Kopfzellen und Daten nicht richtig ausgezeichnet ist.

## Wen es betrifft

- Screenreader-Nutzer, die sich Zelle für Zelle durch Tabellen bewegen und auf Kopfzellen angewiesen sind.
- Nutzer einer Braillezeile, die eine Zelle nach der anderen lesen.
- Menschen, die Lesemodi oder Werkzeuge nutzen, die Tabellen in andere Formate umwandeln.

## So beheben Sie das

1. Suchen Sie die gemeldete Kopfzelle und sehen Sie sich die Zeile und Spalte an, zu der sie gehört.
2. Fehlen Daten, fügen Sie die Zellen hinzu, die unter oder neben die Kopfzelle gehören. Leere `<td>`-Zellen sind in Ordnung, wo es keinen Wert gibt.
3. Gehört die Kopfzelle nicht in die Tabelle, entfernen Sie sie.
4. Ist die Zelle keine Kopfzelle, sondern nur hervorgehobener Text, ändern Sie sie in `<td>` und gestalten Sie sie mit CSS.
5. Dient die Tabelle nur dem Layout, entfernen Sie alle `<th>`-Elemente und geben Sie ihr `role="presentation"`, oder verwenden Sie besser CSS für das Layout.
6. Setzen Sie bei Kopfzellen, die mehrere Spalten oder Zeilen überspannen, `colspan`, `rowspan` und `scope`, damit der Browser ermitteln kann, welche Zellen sie abdecken.

Die Prüfung findet Kopfzellen ohne zugehörige Datenzellen. Ob die Tabellenstruktur zur Bedeutung der Daten passt, muss trotzdem ein Mensch entscheiden.

## Beispiele

```html incorrect
<table>
  <tr><th>Name</th><th>Funktion</th><th>Telefon</th></tr>
  <tr><td>Ana Silva</td><td>Redakteurin</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```

```html correct
<table>
  <tr><th>Name</th><th>Funktion</th></tr>
  <tr><td>Ana Silva</td><td>Redakteurin</td></tr>
  <tr><td>Ben Okafor</td><td>Designer</td></tr>
</table>
```
