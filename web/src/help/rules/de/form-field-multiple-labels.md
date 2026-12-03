---
title: Verwenden Sie ein label-Element pro Formularfeld
criteria: 3.3.2
---

## Was das bedeutet

Ein Formularfeld ist mit mehr als einem `<label>`-Element verbunden, entweder über mehrere `<label for>`-Elemente mit demselben Ziel oder über eine Mischung aus einem umschließenden `<label>` und einem `<label for>`. Browser und assistierende Technik gehen damit uneinheitlich um: Manche lesen alle Beschriftungen vor, manche nur die erste und manche nur die letzte. Die Nutzenden hören womöglich einen unvollständigen oder verwirrenden Namen für das Feld.

Das passiert oft, wenn ein Hinweis oder eine Fehlermeldung als zweites `<label>` ausgezeichnet ist oder wenn ein Design die Beschriftung für kleine Bildschirme wiederholt.

Die automatische Prüfung zählt die Beschriftungen, die auf ein Feld verweisen. Welche davon den eigentlichen Namen trägt oder ob der zusätzliche Text ein Hinweis ist, der an eine andere Stelle gehört, kann sie nicht erkennen; entscheiden Sie das anhand des Inhalts.

## Wen es betrifft

- Screenreader-Nutzende, die womöglich nur einen Teil der Beschriftung hören oder einen Hinweis, wo sie den Namen des Feldes erwarten.
- Menschen, die Sprachsteuerung verwenden und womöglich nicht wissen, welchen Beschriftungstext sie sagen sollen, um das Feld zu erreichen.
- Menschen mit kognitiven Beeinträchtigungen, die von einer klaren, einheitlichen Beschriftung pro Feld profitieren.

## So beheben Sie das

1. Behalten Sie pro Feld ein `<label>`, das den Namen des Feldes enthält.
2. Machen Sie Hinweistexte, Formatbeispiele und Fehlermeldungen zu gewöhnlichen Elementen, etwa einem `<span>` oder `<p>`, und verbinden Sie sie über `aria-describedby` am Feld.
3. Muss eine Beschriftung wirklich mehrere sichtbare Textteile kombinieren, verwenden Sie `aria-labelledby` mit einer Liste von `id`-Werten statt zusätzlicher `<label>`-Elemente.
4. Kombinieren Sie für dasselbe Feld kein umschließendes `<label>` mit einem separaten `<label for>`.
5. Gibt es eine doppelte Beschriftung für eine andere Bildschirmgröße, blenden Sie ein einziges Element per CSS ein oder aus, statt zwei zu haben.

## Beispiele

```html incorrect
<label for="dob">Geburtsdatum</label>
<input id="dob" type="text" autocomplete="bday">
<label for="dob">Verwenden Sie das Format TT.MM.JJJJ</label>
```

```html correct
<label for="dob">Geburtsdatum</label>
<input id="dob" type="text" autocomplete="bday" aria-describedby="dob-hint">
<p id="dob-hint">Verwenden Sie das Format TT.MM.JJJJ</p>
```
