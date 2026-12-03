---
title: Geben Sie eigenen Eingabefeldern einen Namen
criteria: 4.1.2
---

## Was das bedeutet

Ein Element mit einer Eingaberolle hat keinen zugänglichen Namen. Betroffen sind die Rollen `combobox`, `listbox`, `searchbox`, `slider`, `spinbutton` und `textbox`. Das sind selbst gebaute Felder, meist aus `<div>`-Elementen mit Skript, die deshalb kein `<label for>` nutzen können wie native Formularelemente. Ihr Name muss aus `aria-label`, `aria-labelledby` oder `title` kommen.

Ein Feld ohne Namen wird nur mit seiner Rolle angesagt, zum Beispiel „Eingabefeld“ oder „Schieberegler“. Die Nutzenden wissen nicht, was sie eingeben oder auswählen sollen. Platzhaltertext oder eine Überschrift in der Nähe zählen nicht, solange sie nicht im Code mit dem Feld verbunden sind.

Die Prüfung findet Felder ganz ohne Namen. Ob ein Name zutreffend ist oder zur sichtbaren Beschriftung passt, kann sie nicht beurteilen; das muss ein Mensch prüfen.

## Wen es betrifft

- Screenreader-Nutzende, die ein Feld erreichen, ohne zu wissen, wofür es da ist.
- Menschen, die Sprachsteuerung verwenden und ein Feld meist durch Aussprechen seiner sichtbaren Beschriftung aktivieren; das funktioniert nur, wenn die Beschriftung auch der Name des Feldes ist.
- Menschen mit kognitiven Beeinträchtigungen, die Werkzeuge verwenden, die Beschriftungen vorlesen oder Formulare vereinfachen.

## So beheben Sie das

1. Erwägen Sie stattdessen ein natives Element: `<input>`, `<select>` oder `<textarea>` mit einem `<label>` deckt die meisten Fälle ab und bringt die Tastaturbedienung gleich mit.
2. Wenn Sie das selbst gebaute Feld behalten, geben Sie ihm eine sichtbare Beschriftung und verbinden Sie sie mit `aria-labelledby`, das auf die `id` der Beschriftung verweist.
3. Ist kein Platz für eine sichtbare Beschriftung, verwenden Sie `aria-label`. Achten Sie aber darauf, dass der Zweck auch für Sehende klar bleibt, zum Beispiel durch ein Symbol mit Tooltip.
4. Lassen Sie den Namen mit dem sichtbaren Beschriftungstext übereinstimmen oder zumindest damit beginnen, damit Sprachbefehle funktionieren.
5. Verlassen Sie sich nicht allein auf `aria-placeholder` oder Platzhaltertext; er ist ein Hinweis, kein Name.

## Beispiele

```html incorrect
<p>Hinweise zur Lieferung</p>
<div role="textbox" contenteditable="true" aria-multiline="true"></div>
```

```html correct
<p id="notes-label">Hinweise zur Lieferung</p>
<div role="textbox" contenteditable="true" aria-multiline="true"
     aria-labelledby="notes-label"></div>
```

```html incorrect
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100"></div>
```

```html correct
<div role="slider" tabindex="0" aria-valuenow="40"
     aria-valuemin="0" aria-valuemax="100" aria-label="Lautstärke"></div>
```
