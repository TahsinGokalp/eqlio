---
title: Text bei größeren Abständen lesbar halten
criteria: 1.4.12
---

## Was das bedeutet

Manche Menschen lesen leichter mit mehr Abstand zwischen Zeilen, Absätzen, Buchstaben und Wörtern und stellen ihn mit einer Browsererweiterung oder einem eigenen Stylesheet ein. Die Seite darf dabei keine Inhalte verlieren: Kein Text darf abgeschnitten werden und kein Text darf über anderen Text laufen.

Beim Scan wendet ein echter Browser die Abstände, die das Erfolgskriterium nennt, auf jedes Element an: Zeilenhöhe das 1,5-Fache der Schriftgröße, Abstand nach Absätzen das 2-Fache, Buchstabenabstand das 0,12-Fache und Wortabstand das 0,16-Fache. Die Prüfung vergleicht den Text vorher und nachher. Sie meldet jeden Kasten mit verborgenem Überlauf als Fehler, der nun Text abschneidet, den er vorher ganz zeigte, meist ein Kasten mit fester Höhe oder Breite.

Mit Auslassungspunkten oder einer Zeilenbegrenzung gekürzter Text und Text, der nun über anderen Text läuft, bleiben zur Prüfung: Der ganze Text kann anderswo stehen oder die Überlagerung gewollt sein. Die Prüfung sieht die Seite so, wie sie lädt; prüfen Sie Menüs, Dialoge und Tooltips von Hand.

## Wen es betrifft

- Menschen mit Legasthenie oder Sehbehinderung, die zum Lesen mehr Abstand brauchen.
- Menschen, die eigene Stylesheets oder Lesehilfen benutzen.

## So beheben Sie das

1. Geben Sie Kästen mit Text keine feste `height`; verwenden Sie `min-height` oder lassen Sie sie wachsen.
2. Vermeiden Sie `overflow: hidden` bei Kästen mit Text, wenn der Text nicht auf andere Weise ganz gezeigt wird.
3. Bemessen Sie Schaltflächen, Tabs und Beschriftungen mit Innenabstand statt mit fester Breite und Höhe.
4. Lassen Sie in Navigation und Karten Platz für längere Zeilen, zum Beispiel indem Einträge umbrechen dürfen.
5. Testen Sie mit einem Textabstand-Bookmarklet oder einer Erweiterung und prüfen Sie, dass aller Text sichtbar bleibt.

## Beispiele

```css incorrect
.card-title {
  height: 2.4em;
  overflow: hidden;
}
```

```css correct
.card-title {
  min-height: 2.4em;
}
```
