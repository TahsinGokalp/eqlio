---
title: Geben Sie jedem Formularfeld eine Beschriftung
criteria: 4.1.2
---

## Was das bedeutet

Ein Formularfeld wie `<input>`, `<select>` oder `<textarea>` hat keinen zugänglichen Namen. Nichts teilt assistierender Technik mit, wofür das Feld da ist: Es ist mit keinem `<label>`-Element verbunden, hat kein `aria-label` oder `aria-labelledby` und keinen `title`. Ein Screenreader sagt dann nur „Eingabefeld“ oder „Kombinationsfeld“, und der Nutzer muss raten, was er eingeben soll.

Platzhaltertext ist kein verlässlicher Ersatz. Er verschwindet, sobald man zu tippen beginnt, hat oft einen geringen Kontrast und wird von Browsern und assistierender Technik nicht einheitlich als Beschriftung behandelt.

Die Prüfung erkennt, ob ein Feld einen Namen hat. Ob der Name klar ist und zu dem passt, was das Feld wirklich abfragt, erkennt sie nicht; ein Mensch sollte die Beschriftungen im Zusammenhang lesen.

## Wen es betrifft

- Screenreader-Nutzer, die den Text in der Nähe nicht sehen und auf den Namen des Feldes angewiesen sind.
- Nutzer der Sprachsteuerung, die die Beschriftung eines Feldes sagen, um dorthin zu wechseln.
- Menschen mit kognitiven Beeinträchtigungen oder Gedächtnisproblemen, für die die Beschriftung beim Tippen sichtbar bleiben muss.
- Menschen mit motorischen Einschränkungen, denen ein anklickbares `<label>` hilft, weil es die Zielfläche vergrößert.

## So beheben Sie das

1. Fügen Sie für jedes Feld ein sichtbares `<label>` hinzu und verbinden Sie es über `for` und eine passende `id`, oder setzen Sie das Feld in das `<label>` hinein.
2. Lassen Sie den Text der Beschriftung sagen, was einzugeben ist: „E-Mail-Adresse“, „Geburtsdatum“.
3. Passt eine sichtbare Beschriftung wirklich nicht ins Design, etwa bei einem einzelnen Suchfeld neben einer Schaltfläche „Suchen“, verwenden Sie `aria-label` oder verweisen Sie mit `aria-labelledby` auf vorhandenen Text.
4. Verlassen Sie sich nicht allein auf `placeholder`. Sie können es für einen Beispielwert behalten, fügen Sie aber zusätzlich eine echte Beschriftung hinzu.
5. Beschriften Sie bei einer Gruppe von Optionsfeldern oder Kontrollkästchen jede Option einzeln und fassen Sie die Gruppe in einem `<fieldset>` mit einer `<legend>` zusammen.
6. Verborgene Inputs (`type="hidden"`) brauchen keine Beschriftung.

## Beispiele

```html incorrect
<p>E-Mail</p>
<input type="email" name="email" placeholder="sie@example.com">
```

```html correct
<label for="email">E-Mail</label>
<input type="email" id="email" name="email" placeholder="sie@example.com">
```
