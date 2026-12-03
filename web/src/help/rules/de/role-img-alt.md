---
title: Benennen Sie Elemente, die als Bild ausgezeichnet sind
criteria: 1.1.1
---

## Was das bedeutet

Ein Element hat `role="img"`, aber keine Textalternative: Es hat kein `aria-label`, kein `aria-labelledby` und keinen `title`. Die Rolle weist assistierende Technik an, das Element mit allem, was darin steht, als ein einziges Bild zu behandeln; Text oder Kindelemente darin sind daher verborgen. Ohne Namen sagt ein Screenreader nur „Bild“ an und sonst nichts.

Das kommt oft bei Symbolen vor, die mit CSS gezeichnet werden, bei Hintergrundbildern, Sternebewertungen, Emojis und Gruppen von Formen, die zusammen ein Bild ergeben.

## Wen es betrifft

- Blinde und sehbehinderte Menschen, die einen Screenreader oder eine Braillezeile verwenden.
- Nutzer der Sprachsteuerung, die einen Namen brauchen, um das Bild anzusprechen.
- Menschen, die Werkzeuge nutzen, die Seiteninhalte vorlesen.

## So beheben Sie das

1. Fügen Sie `aria-label` mit einer kurzen Beschreibung dessen hinzu, was das Bild mitteilt, etwa „Bewertet mit 4 von 5“.
2. Beschreibt bereits sichtbarer Text auf der Seite das Bild, verwenden Sie `aria-labelledby` mit der `id` dieses Textes.
3. Ist das Element dekorativ, entfernen Sie `role="img"` und verbergen Sie es mit `aria-hidden="true"`, statt ihm einen leeren Namen zu geben.
4. Ist das Element ein echtes Bild, erwägen Sie statt der Rolle ein `<img>`-Element mit `alt`.
5. Verlassen Sie sich nicht allein auf `title`: Es wird Tastatur- und Touch-Nutzern nicht angezeigt, und manche Screenreader ignorieren es.

Die Prüfung erkennt, ob ein Name vorhanden ist. Ob der Name das sagt, was ein sehender Nutzer dem Bild entnehmen würde, erkennt sie nicht; das muss ein Mensch prüfen.

## Beispiele

```html incorrect
<div class="stars stars-4" role="img"></div>
<span role="img">🎉</span>
```

```html correct
<div class="stars stars-4" role="img" aria-label="Bewertet mit 4 von 5"></div>
<span role="img" aria-label="Feier">🎉</span>
<span class="flourish" aria-hidden="true"></span>
```
