---
title: Inhalte ohne seitliches Scrollen auf schmale Bildschirme passen lassen
criteria: 1.4.10
---

## Was das bedeutet

Wer einen Desktop-Browser auf 400 % vergrößert, sieht die Seite in einem Viewport, der nur 320 CSS-Pixel breit ist, so breit wie ein kleines Telefon. Die Inhalte müssen dann in eine Spalte umbrechen, die nur nach oben und unten scrollt. Muss man für jede Zeile seitlich scrollen oder wird ein Teil der Inhalte am Rand abgeschnitten, ist die Seite schwer oder gar nicht zu benutzen.

Beim Scan verschmälert ein echter Browser die Seite auf 320 CSS-Pixel. Die Prüfung meldet jedes Element, das über den Rand des Bildschirms hinausragt, als Fehler, jeweils das äußerste. Datentabellen, Code, Karten, Videos, Frames und andere Inhalte, die zwei Dimensionen brauchen, dürfen seitlich scrollen, wie es das Erfolgskriterium erlaubt, und werden nicht gemeldet. Gemeldet wird auch Text, den ein Kasten mit verborgenem Überlauf bei dieser Breite neu abschneidet.

Manche Ergebnisse bleiben zur Prüfung: ein Bild oder eine Zeichnung, die breiter ist als der Bildschirm, ein Teil der Seite, der in einem eigenen Kasten seitlich scrollt, ein Kasten, der seitliche Inhalte wie ein Karussell abschneidet, mit Auslassungspunkten gekürzter Text und Text, der neu über anderen Text läuft. Das kann gewollt sein oder zwei Dimensionen brauchen; ein Mensch entscheidet. Die Prüfung sieht die Seite so, wie sie lädt; Menüs, Dialoge und andere Zustände müssen von Hand geprüft werden.

## Wen es betrifft

- Menschen mit Sehbehinderung, die die Seite zum Lesen vergrößern.
- Menschen, die ein Telefon oder ein schmales Browserfenster benutzen.
- Menschen mit Lese- oder Aufmerksamkeitsschwierigkeiten, die beim Hin- und Herscrollen für jede Zeile die Stelle verlieren.

## So beheben Sie das

1. Verwenden Sie flexible Layouts (Flexbox, Grid) und relative Breiten statt fester Breiten in Pixeln.
2. Lassen Sie Bilder und Medien mit `max-width: 100%` und `height: auto` kleiner werden.
3. Stapeln Sie Spalten, Werkzeugleisten und Navigation bei schmalen Breiten mit Media Queries untereinander.
4. Lassen Sie lange Wörter und Adressen mit `overflow-wrap: anywhere` umbrechen.
5. Setzen Sie breite Datentabellen und Code in einen Container, der selbst seitlich scrollt, damit der Rest der Seite es nicht tut.
6. Vergrößern Sie die Seite in einem 1280 Pixel breiten Desktop-Browser auf 400 % und prüfen Sie, dass nichts seitliches Scrollen braucht.

## Beispiele

```css incorrect
.content {
  width: 960px;
}
```

```css correct
.content {
  max-width: 960px;
}

img {
  max-width: 100%;
  height: auto;
}
```
