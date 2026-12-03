---
title: Ergänzen Sie Braille-Beschriftungen um ein normales Textäquivalent
criteria: 4.1.2
---

## Was das bedeutet

Ein Element verwendet `aria-braillelabel` oder `aria-brailleroledescription` ohne das normale Attribut, das es ergänzen soll. Mit diesen Braille-Attributen können Sie für Braillezeilen eine kürzere oder besonders formatierte Fassung eines Namens oder einer Rollenbeschreibung angeben. Sie sind als Ergänzung gedacht, nie als einzige Quelle dieser Information.

Die Paare sind:

- `aria-braillelabel` ist nur an einem Element sinnvoll, das bereits einen zugänglichen Namen hat, aus seinem Inhalt, einem `<label>`, `aria-label` oder `aria-labelledby`.
- `aria-brailleroledescription` ist nur zusammen mit einem `aria-roledescription` sinnvoll.

Fehlt die normale Fassung, haben die Sprachausgabe und die meisten anderen Werkzeuge nichts anzusagen, und Braillezeilen, die die neueren Attribute nicht unterstützen, ebenfalls nicht. Nur eine kleine Gruppe von Nutzenden bekäme den Text; für alle anderen ist das Bedienelement unbenannt.

## Wen es betrifft

- Screenreader-Nutzende, die mit Sprachausgabe arbeiten und keinen Namen oder keine eigene Rollenbeschreibung hören.
- Braille-Nutzende, deren Braillezeile oder Screenreader die Braille-Attribute noch nicht unterstützt.
- Menschen, die Sprachsteuerung verwenden und einen Namen brauchen, den sie aussprechen können.

## So beheben Sie das

1. Sorgen Sie bei jedem `aria-braillelabel` zuerst dafür, dass das Element einen richtigen zugänglichen Namen hat. Fügen Sie sichtbaren Text, ein `<label>`, `aria-label` oder `aria-labelledby` hinzu.
2. Fügen Sie zu jedem `aria-brailleroledescription` ein `aria-roledescription` mit dem vollständigen Wortlaut hinzu.
3. Fragen Sie sich, ob Sie das Braille-Attribut überhaupt brauchen. Meist funktioniert der normale Name auch in Braille gut; die Braille-Fassung sollte echten Abkürzungen oder Symbolen vorbehalten bleiben, die Braille-Nutzende erwarten.
4. Halten Sie die Braille-Fassung inhaltlich gleich mit der normalen Fassung; sie sollte eine kürzere Form sein, keine andere Information.
5. Die Prüfung bestätigt, dass eine normale Entsprechung vorhanden ist. Ob der Braille-Text eine sinnvolle Abkürzung ist, kann sie nicht beurteilen. Lassen Sie ihn nach Möglichkeit von jemandem prüfen, der Braille liest.

## Beispiele

```html incorrect
<button type="button" aria-braillelabel="snd">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-brailleroledescription="fol">Quartalsergebnisse</article>
```

```html correct
<button type="button" aria-label="Senden" aria-braillelabel="snd">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</button>
<article aria-roledescription="Folie" aria-brailleroledescription="fol">Quartalsergebnisse</article>
```
