---
title: Entfernen Sie blinkenden Text aus dem blink-Element
criteria: 2.2.2
---

## Was das bedeutet

Die Seite verwendet ein `<blink>`-Element. Es war eine nicht standardisierte Möglichkeit, Text blinken zu lassen, und gehört nicht zu HTML. Moderne Browser animieren es nicht mehr, doch jeder Browser und jedes Werkzeug, das es noch tut, gibt den Nutzenden keine Möglichkeit, das Blinken zu stoppen.

WCAG verlangt, dass alles, was länger als fünf Sekunden neben anderen Inhalten automatisch blinkt, scrollt oder sich bewegt, pausiert, gestoppt oder ausgeblendet werden kann. `<blink>` bietet keine solche Steuerung. Auch wo es nicht blinkt, ist es ungültiges Markup, das keine Bedeutung trägt und Werkzeuge verwirren kann, die die Seite verarbeiten.

Die automatische Prüfung findet nur das Element. Ob eine CSS-Animation oder ein Skript an anderer Stelle Text auf dieselbe Weise blinken lässt, kann sie nicht erkennen; suchen Sie danach von Hand.

## Wen es betrifft

- Menschen mit Aufmerksamkeitsstörungen oder kognitiven Beeinträchtigungen, die bewegte Inhalte ablenken und die sich womöglich nicht mehr auf den Rest der Seite konzentrieren können.
- Sehbehinderte Menschen und Menschen mit Leseschwierigkeiten, die Text nicht lesen können, der ständig verschwindet.
- Nutzende einer Bildschirmlupe, die ihre Position verlieren können, wenn sich Inhalte ändern.
- Lichtempfindliche Menschen, für die blinkende Inhalte unangenehm sein können.

## So beheben Sie das

1. Löschen Sie das `<blink>`-Element und setzen Sie seinen Text in ein passendes Element wie `<strong>` oder `<span>`.
2. Wenn Sie auf etwas aufmerksam machen müssen, verwenden Sie statische Hervorhebung: fette Schrift, eine Farbe mit ausreichendem Kontrast, ein Symbol oder eine Überschrift.
3. Bilden Sie den Effekt nicht mit einer CSS-Animation oder einem Skript nach. Ist Bewegung wirklich nötig, beenden Sie sie innerhalb von fünf Sekunden oder bieten Sie eine sichtbare Pause-Schaltfläche an.
4. Berücksichtigen Sie bei jeder Animation, die Sie behalten, die Einstellung `prefers-reduced-motion`.
5. Sorgen Sie dafür, dass die Bedeutung nicht allein von der visuellen Hervorhebung abhängt; Wörter wie „Wichtig:“ helfen allen.

## Beispiele

```html incorrect
<p><blink>Der Sale endet heute Abend!</blink></p>
```

```html correct
<p><strong>Der Sale endet heute Abend!</strong></p>
```
