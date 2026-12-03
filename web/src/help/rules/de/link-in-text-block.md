---
title: Heben Sie Links im Text nicht nur durch Farbe hervor
criteria: 1.4.1
---

## Was das bedeutet

Ein Link steht in einem Absatz oder einem anderen Textblock, und das Einzige, was ihn von den umgebenden Wörtern unterscheidet, ist seine Farbe. Er hat keine Unterstreichung, keinen Fettdruck, keinen Rahmen und keinen anderen visuellen Hinweis. Wer die beiden Farben nicht unterscheiden kann, sieht einen normalen Satz und kann nicht erkennen, dass ein Teil davon anklickbar ist.

Farbe allein kann nur genügen, wenn das Kontrastverhältnis zwischen Linkfarbe und Textfarbe mindestens 3:1 beträgt und der Link beim Überfahren mit der Maus oder beim Fokussieren zusätzlich einen Hinweis erhält, der nicht auf Farbe beruht, etwa eine Unterstreichung. Die meisten Linkfarben, die dezent wirken sollen, erreichen diesen Kontrast nicht.

Die Prüfung vergleicht die Farben und sucht nach üblichen visuellen Hinweisen. Nicht jede Gestaltungstechnik, etwa Hintergrundbilder oder Pseudo-Elemente, kann sie erkennen; ob ein gemeldeter Link wirklich schwer zu erkennen ist, muss unter Umständen ein Mensch bestätigen.

## Wen es betrifft

- Menschen mit Farbsehschwächen, die den Farbunterschied unter Umständen nicht sehen.
- Menschen mit Sehbehinderung sowie alle, die auf einem dunklen oder spiegelnden Bildschirm lesen.
- Ältere Menschen, deren Kontrastwahrnehmung oft nachlässt.
- Menschen mit kognitiven Beeinträchtigungen, denen klare, vertraute Linkdarstellungen helfen.

## So beheben Sie das

1. Unterstreichen Sie Links, die im Fließtext stehen. Das ist der einfachste und am weitesten verbreitete Hinweis.
2. Muss das Design ohne Unterstreichung auskommen, verwenden Sie einen anderen sichtbaren Unterschied, der nicht auf Farbe beruht, etwa Fettdruck zusammen mit einem Kontrastverhältnis von 3:1 zum Text, und zusätzlich eine Unterstreichung oder Umrandung beim Überfahren und Fokussieren.
3. Entfernen Sie die Unterstreichung nicht mit `text-decoration: none`, ohne einen anderen Hinweis an ihre Stelle zu setzen.
4. Prüfen Sie auch die Farben besuchter Links; für sie gilt dasselbe.
5. Alleinstehende Links wie Navigationsmenüs oder Schaltflächen fallen nicht unter diese Regel, da schon ihre Position zeigt, dass sie bedienbar sind.

## Beispiele

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
