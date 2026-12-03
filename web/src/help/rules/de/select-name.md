---
title: Beschriften Sie jede Auswahlliste
criteria: 4.1.2
---

## Was das bedeutet

Ein `<select>`-Element hat keinen zugänglichen Namen. Kein `<label>` ist mit ihm verbunden, und es hat weder `aria-label` noch `aria-labelledby`. Ein Screenreader sagt ein Kombinationsfeld und die ausgewählte Option an, aber nicht, wofür die Auswahl gedacht ist.

Sehende Nutzer können den Zweck vielleicht aus dem Text in der Nähe oder der ersten Option erraten, etwa „Bitte wählen …“. Assistierende Technik stellt diesen Zusammenhang nicht her, und die erste Option ist nicht mehr zu sehen, sobald etwas anderes ausgewählt ist.

## Wen es betrifft

- Screenreader-Nutzer, die eine Liste hören, ohne zu erfahren, wofür sie da ist.
- Nutzer der Sprachsteuerung, die eine sichtbare Beschriftung brauchen, die sie sagen können, um das Feld auszuwählen.
- Menschen mit kognitiven Beeinträchtigungen, denen eine klare, dauerhaft sichtbare Beschriftung hilft.
- Maus- und Touch-Nutzer, die auf ein richtiges `<label>` klicken können, um das Feld zu fokussieren.

## So beheben Sie das

1. Fügen Sie ein sichtbares `<label>` mit einem `for`-Attribut hinzu, das der `id` des `<select>` entspricht, oder setzen Sie das `<select>` in das `<label>` hinein.
2. Gibt es im Design sichtbaren Text, der als Beschriftung dient, etwa eine Spaltenüberschrift einer Tabelle, verweisen Sie mit `aria-labelledby` darauf.
3. Verwenden Sie `aria-label` nur, wenn wirklich kein Platz für sichtbaren Text ist, und machen Sie den Zweck aus dem Zusammenhang klar.
4. Verlassen Sie sich nicht auf eine Platzhalter-Option wie „Bitte wählen …“ oder auf `title` als einzige Beschriftung.
5. Halten Sie den Beschriftungstext kurz und so, wie er zu sehen ist, damit Nutzer der Sprachsteuerung ihn sagen können.

Die Prüfung erkennt, ob ein Name vorhanden ist. Ob der Name klar ist, erkennt sie nicht; das muss ein Mensch beurteilen.

## Beispiele

```html incorrect
<p>Land</p>
<select id="country">
  <option value="">Bitte wählen …</option>
  <option value="de">Deutschland</option>
</select>
```

```html correct
<label for="country">Land</label>
<select id="country">
  <option value="">Bitte wählen …</option>
  <option value="de">Deutschland</option>
</select>
```
