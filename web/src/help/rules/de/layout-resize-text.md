---
title: Text beim Zoomen auf 200 % vollständig halten
criteria: 1.4.4
---

## Was das bedeutet

Menschen mit Sehbehinderung vergrößern Seiten, um den Text größer zu sehen. Bei 200 % Zoom muss aller Text noch da sein: Nichts davon darf abgeschnitten werden, hinter anderen Inhalten verschwinden oder über anderen Text laufen.

Beim Scan ordnet ein echter Browser die Seite wie bei 200 % Zoom an, mit einem in CSS-Pixeln halb so breiten und halb so hohen Viewport, wie es ein Browser tut. Die Prüfung vergleicht den Text vorher und nachher. Sie meldet jeden Kasten mit verborgenem Überlauf als Fehler, der nun Text abschneidet, den er vorher ganz zeigte, meist ein Kasten mit fester Höhe oder Breite, in den sein Text nicht mehr passt.

Mit Auslassungspunkten oder einer Zeilenbegrenzung gekürzter Text und Text, der nun über anderen Text läuft, bleiben zur Prüfung. Ist die erste Bildschirmgröße des Scans schmaler als 640 Pixel, läuft die Prüfung nicht: Die Hälfte wäre schmaler als die 320 Pixel, die die Reflow-Prüfung schon abdeckt. Die Prüfung testet nicht das Vergrößern nur des Textes, das manche Browser anbieten; probieren Sie das von Hand.

## Wen es betrifft

- Menschen mit Sehbehinderung, die die Seite zum Lesen vergrößern.
- Ältere Menschen, die größeren Text bevorzugen.
- Menschen, die auf kleinen oder entfernten Bildschirmen lesen.

## So beheben Sie das

1. Verwenden Sie relative Einheiten (`rem`, `em`, `%`) für Schriftgrößen und die Kästen, die Text enthalten.
2. Geben Sie Kästen mit Text keine feste `height` oder `width` zusammen mit `overflow: hidden`.
3. Lassen Sie Navigation und Werkzeugleisten bei schmalen Breiten umbrechen oder in ein Menü wandern.
4. Verhindern Sie das Zoomen nicht mit `maximum-scale` oder `user-scalable=no` im Viewport-Meta-Element.
5. Vergrößern Sie die Seite im Browser auf 200 % und prüfen Sie, dass aller Text vollständig zu sehen ist.

## Beispiele

```css incorrect
.teaser {
  width: 50%;
  height: 24px;
  overflow: hidden;
}
```

```css correct
.teaser {
  width: 50%;
  min-height: 1.5rem;
}
```
