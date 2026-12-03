---
title: Verwenden Sie ARIA-Attribute nur dort, wo die Rolle des Elements sie erlaubt
criteria: 4.1.2
---

## Was das bedeutet

Manche ARIA-Attribute sind an einem Element nur unter bestimmten Bedingungen erlaubt. Diese Regel prüft zwei häufige Fälle:

- Ein natives Kontrollkästchen, `<input type="checkbox">`, hat einen `aria-checked`-Wert, der nicht zu seinem tatsächlichen Zustand passt. Der Browser meldet bereits, ob das Kästchen aktiviert ist. `aria-checked` fügt also nichts hinzu und gibt assistierender Technik widersprüchliche Informationen, wenn es veraltet ist.
- Eine Tabellenzeile (`<tr>`) in einer gewöhnlichen Tabelle verwendet Attribute, die nur zu Zeilen in einem Tree Grid gehören, etwa `aria-expanded`, `aria-level`, `aria-posinset` oder `aria-setsize`. Zeilen in einer einfachen Tabelle lassen sich weder aufklappen noch verschachteln, daher werden diese Attribute dort nicht unterstützt.

In beiden Fällen sagt ein Screenreader womöglich den falschen Zustand an oder ignoriert das Attribut, sodass die beabsichtigte Information nie ankommt.

## Wen es betrifft

- Screenreader-Nutzende, die bei einem aktivierten Kästchen womöglich „nicht aktiviert“ hören oder nicht erfahren, dass sich eine Zeile aufklappen lässt.
- Braillezeilen-Nutzende, die denselben falschen oder fehlenden Zustand erhalten.
- Menschen, die Sprachsteuerung verwenden; diese Werkzeuge beschreiben Bedienelemente anhand derselben Informationen.

## So beheben Sie das

1. Entfernen Sie `aria-checked` von nativen Kontrollkästchen und überlassen Sie den Zustand dem `checked`-Attribut und der gleichnamigen Eigenschaft. Für einen „teilweise aktivierten“ Zustand setzen Sie stattdessen per Skript die Eigenschaft `indeterminate` des Elements.
2. Wenn Sie `aria-checked` aus einem bestimmten Grund behalten müssen, sorgen Sie dafür, dass ein Skript es bei jeder Änderung des Kästchens aktualisiert, damit beide nie voneinander abweichen. Das Attribut zu entfernen ist einfacher und sicherer.
3. Prüfen Sie bei Tabellenzeilen, die sich auf- und zuklappen oder verschachteln lassen, ob die Tabelle wirklich ein Tree Grid ist. Wenn ja, setzen Sie `role="treegrid"` am `<table>` und stellen Sie die Tastaturbedienung bereit, die ein Tree Grid braucht.
4. Ist die Tabelle eine einfache Datentabelle, entfernen Sie die Tree-Grid-Attribute von ihren Zeilen und bieten Sie das Ein- und Ausblenden über eine Schaltfläche in einer Zelle an, mit `aria-expanded` an dieser Schaltfläche.
5. Die Prüfung meldet die Abweichung; ein Mensch muss trotzdem bestätigen, dass der verbleibende Zustand dem entspricht, was auf dem Bildschirm zu sehen ist.

## Beispiele

```html incorrect
<input type="checkbox" id="news" checked aria-checked="false">
<label for="news">Newsletter abonnieren</label>
```

```html correct
<input type="checkbox" id="news" checked>
<label for="news">Newsletter abonnieren</label>
```

```html incorrect
<table>
  <tr aria-expanded="false"><td>Rechnungen 2025</td><td>12 Dateien</td></tr>
</table>
```

```html correct
<table>
  <tr>
    <td><button type="button" aria-expanded="false">Rechnungen 2025</button></td>
    <td>12 Dateien</td>
  </tr>
</table>
```
