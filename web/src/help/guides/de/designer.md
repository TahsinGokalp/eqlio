---
title: Barrierefreiheit im Design
summary: Kontrast, Zielgröße, der Fokusindikator, nicht nur Farbe als Signal, und Bewegung.
---

Viele Barrieren werden entschieden, bevor eine Zeile Code entsteht: in den Farben der Palette, der Größe einer Schaltfläche, dem Aussehen des Fokuszustands oder einer Animation, die sich nicht anhalten lässt. Sie im Design zu beheben, kostet weit weniger, als sie später in jeder Komponente zu korrigieren. Dieser Leitfaden beschreibt, was Sie im Design festlegen und in der Spezifikation übergeben sollten. Jeder Abschnitt verweist auf die Regeln, die das prüfen, und auf die zugrunde liegenden Erfolgskriterien.

## Sorgen Sie für ausreichenden Kontrast bei Text und Bedienelementen

Text braucht ein Kontrastverhältnis von mindestens 4,5:1 zu seinem Hintergrund; großer Text (24 px, fett etwa 18,7 px) braucht 3:1. Die Rahmen von Feldern und Schaltflächen, bedeutungstragende Symbole und der Fokusindikator brauchen 3:1 zu ihrer Umgebung. Hellgrauer Platzhaltertext und weißer Text auf einer hellen Markenfarbe sind die häufigsten Fehler.

- Prüfen Sie jedes Paar aus Text- und Hintergrundfarbe der Palette in jedem Theme, bevor die Palette feststeht. Das Farbkontrast-Werkzeug von Eqlio prüft eine ganze Palette auf einmal.
- Prüfen Sie Text auf Bildern und Verläufen an der hellsten Stelle dahinter, oder setzen Sie ihn auf einen einfarbigen Hintergrund.
- Deaktivierte Bedienelemente sind ausgenommen, müssen aber trotzdem als Bedienelemente erkennbar sein.

```css incorrect
.hint { color: #a3a3a3; background: #ffffff; } /* 2.5:1 */
.badge { color: #ffffff; background: #f59e0b; } /* 2.1:1 */
```

```css correct
.hint { color: #595959; background: #ffffff; } /* 7:1 */
.badge { color: #1f2937; background: #f59e0b; } /* 6.8:1 */
```

```related
rules: color-contrast
criteria: 1.4.3, 1.4.11
```

## Machen Sie Ziele groß genug

Kleine, dicht gedrängte Bedienelemente sind schwer zu treffen für Menschen mit Tremor, mit eingeschränkter Feinmotorik oder am Smartphone. Jedes Ziel braucht mindestens 24 × 24 CSS-Pixel oder so viel Abstand, dass ein darauf zentrierter Kreis von 24 Pixeln kein anderes Ziel berührt. Streben Sie auf Touchscreens nach Möglichkeit 44 × 44 an.

- Machen Sie die ganze Zeile, Karte oder Beschriftung anklickbar, nicht nur das kleine Symbol oder den Text darin.
- Lassen Sie Abstand zwischen Symbolschaltflächen in Werkzeugleisten und zwischen Links in dichten Listen.
- Links im Fließtext sind ausgenommen, aber reihen Sie nicht mehrere kurze Links in einer Zeile aneinander.

```css incorrect
.icon-button { width: 16px; height: 16px; margin: 0; }
```

```css correct
.icon-button { min-width: 24px; min-height: 24px; padding: 4px; margin: 4px; }
```

```related
rules: target-size, layout-target-size
criteria: 2.5.8
```

## Gestalten Sie einen gut sichtbaren Fokusindikator

Tastaturnutzer folgen dem Fokus so, wie Mausnutzer dem Zeiger folgen. Fehlt der Fokuszustand oder ändert sich kaum etwas, verlieren sie die Orientierung. Gestalten Sie den Fokuszustand zusammen mit dem Hover-Zustand für jede interaktive Komponente, und achten Sie darauf, dass fixierte Kopfzeilen und Banner ihn nie verdecken.

- Verwenden Sie einen durchgehenden Rahmen von mindestens 2 px Stärke mit 3:1 Kontrast zum Hintergrund und etwas Abstand, damit er das Element nicht berührt.
- Verlassen Sie sich nicht allein auf einen Farbwechsel oder einen schwachen Schatten.
- Zeigen Sie ihn mindestens beim Tastaturfokus; mit `:focus-visible` können Sie ihn bei Mausklicks weglassen.

```css incorrect
button:focus { outline: none; }
```

```css correct
button:focus-visible { outline: 3px solid #1d4ed8; outline-offset: 2px; }
```

```related
rules: keyboard-focus-visible, keyboard-focus-obscured
criteria: 2.4.7, 2.4.11
```

## Verlassen Sie sich nicht allein auf Farbe

Etwa jeder zwölfte Mann sieht manche Farben anders als die meisten Menschen, und in Modi mit erzwungenen Farben und auf manchen Bildschirmen geht Farbe ganz verloren. Was eine Farbe aussagt, muss auch etwas anderes aussagen: Text, ein Symbol, ein Muster oder eine Form.

- Unterstreichen Sie Links im Fließtext, oder heben Sie sie durch mehr als die Farbe vom umgebenden Text ab.
- Kennzeichnen Sie Fehler, Pflichtfelder und Status zusätzlich zur Farbe mit Text oder einem Symbol.
- Beschriften Sie in Diagrammen Linien und Segmente direkt oder verwenden Sie Muster, nicht nur eine Farblegende.

```html incorrect
<p>Lesen Sie zuerst unsere <a href="/terms" style="color: #2563eb; text-decoration: none">Nutzungsbedingungen</a>.</p>
<span style="color: #dc2626">Fehlgeschlagen</span>
```

```html correct
<p>Lesen Sie zuerst unsere <a href="/terms" style="color: #2563eb; text-decoration: underline">Nutzungsbedingungen</a>.</p>
<span style="color: #dc2626"><svg aria-hidden="true">…</svg> Fehlgeschlagen</span>
```

```related
rules: link-in-text-block
criteria: 1.4.1
```

## Lassen Sie Layouts umbrechen und Text wachsen

Menschen zoomen auf 200 % und mehr, vergrößern den Text oder erweitern seine Abstände, um ihn lesen zu können. Ein Design, das nur in einer Größe funktioniert, verdeckt Inhalte oder lässt sie überlappen. Gestalten Sie für eine 320 px breite Ansicht, und lassen Sie Container mit ihrem Text wachsen, statt ihre Höhe festzulegen.

- Bei 320 px scrollt der Inhalt nur in eine Richtung; Datentabellen, Karten und Diagramme dürfen in ihrem eigenen Bereich seitlich scrollen.
- Lassen Sie Platz für übersetzten Text, der ein Drittel länger sein kann als Englisch.
- Deaktivieren Sie das Zoomen auf Mobilgeräten nicht.

```css incorrect
.card { height: 120px; overflow: hidden; }
.page { width: 1200px; }
```

```css correct
.card { min-height: 120px; }
.page { max-width: 1200px; width: 100%; }
```

```related
rules: layout-reflow, layout-resize-text, layout-text-spacing, meta-viewport
criteria: 1.4.4, 1.4.10, 1.4.12
```

## Halten Sie Bewegung ruhig und unter Kontrolle der Nutzer

Bewegte, blinkende oder laufende Inhalte lenken den Blick von der Aufgabe ab, erschweren Menschen mit Aufmerksamkeits- oder Leseschwierigkeiten das Lesen, und große Bewegungen können Menschen mit Gleichgewichtsstörungen übel werden lassen. Alles, was sich länger als fünf Sekunden von selbst bewegt, braucht eine Möglichkeit, es anzuhalten, zu stoppen oder auszublenden, und nichts darf öfter als dreimal pro Sekunde aufblitzen.

- Geben Sie Karussells und automatisch startenden Videos eine sichtbare Pause-Schaltfläche, und starten Sie sie nicht mit Ton.
- Berücksichtigen Sie die Einstellung für reduzierte Bewegung mit einer ruhigeren Alternative, nicht nur mit einer kürzeren Animation.
- Setzen Sie Bewegung ein, um eine Änderung zu erklären, nicht zur Dekoration.

```css incorrect
.banner { animation: slide 4s linear infinite; }
```

```css correct
.banner { animation: slide 4s linear 1; }
@media (prefers-reduced-motion: reduce) {
  .banner { animation: none; }
}
```

```related
rules: blink, marquee, no-autoplay-audio
criteria: 1.4.2, 2.2.2, 2.3.1
```
