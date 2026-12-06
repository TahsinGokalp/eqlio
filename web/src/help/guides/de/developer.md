---
title: Barrierefreiheit in der Entwicklung
summary: Semantisches HTML, Bedienung per Tastatur, wann Sie auf ARIA verzichten, Formulare und Fokussteuerung.
---

Die meisten Barrieren entstehen im Code, und die meisten lassen sich im Code vermeiden. Der Browser gibt nativen Elementen bereits eine Rolle, einen Namen, Tastaturverhalten und Fokus; die Arbeit besteht vor allem darin, ihnen das nicht wieder wegzunehmen. Dieser Leitfaden beschreibt die Gewohnheiten, die den Problemen vorbeugen, die Eqlio am häufigsten findet. Jeder Abschnitt verweist auf die Regeln, die das prüfen, und auf die zugrunde liegenden Erfolgskriterien.

## Beginnen Sie mit dem Element, das die Aufgabe schon erfüllt

Ein `<button>` ist mit Tab erreichbar, wird mit Enter und Leertaste ausgelöst und als Schaltfläche angesagt. Ein `<div>` mit Klick-Handler kann nichts davon, bis Sie es von Hand nachbauen, und der Nachbau ist meist unvollständig. Verwenden Sie `<a href>`, um irgendwohin zu gelangen, und `<button>`, um etwas auszulösen. Zeichnen Sie Listen als Listen und Überschriften als Überschriften aus, und die Seitenbereiche mit `<header>`, `<nav>`, `<main>` und `<footer>`.

- Geben Sie jeder Schaltfläche und jedem Link einen Namen im Text oder, wenn nur ein Symbol zu sehen ist, in `aria-label`.
- Verschachteln Sie keine interaktiven Elemente, etwa eine Schaltfläche in einem Link.
- Setzen Sie `<li>` nur in `<ul>` oder `<ol>`, `<dt>` und `<dd>` nur in `<dl>`.

```html incorrect
<div class="btn" onclick="save()">Speichern</div>
<a href="/cart"><button>Warenkorb</button></a>
```

```html correct
<button type="button" onclick="save()">Speichern</button>
<a href="/cart">Warenkorb</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Machen Sie alles per Tastatur bedienbar

Alles, was mit der Maus geht, muss auch mit der Tastatur gehen, in sinnvoller Reihenfolge und ohne hängen zu bleiben. Native Bedienelemente leisten das von selbst. Eigene Widgets brauchen `tabindex="0"`, damit sie erreichbar sind, Tastenbehandlung für Enter, Leertaste und Pfeiltasten, wo das Muster sie erwartet, und einen Ausweg mit Escape oder Tab.

- Verwenden Sie keinen positiven `tabindex`; er bringt die Reihenfolge der Seite durcheinander.
- Ein scrollbarer Bereich ohne fokussierbaren Inhalt braucht `tabindex="0"`, damit man ihn per Tastatur scrollen kann.
- Testen Sie selbst: Legen Sie die Maus weg und gehen Sie mit Tab, Umschalt+Tab, Enter, Leertaste und Escape durch die Seite.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menü</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menü</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Aktivitätsprotokoll">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## Setzen Sie ARIA nur ein, wo HTML nicht ausreicht

ARIA ändert, was assistierende Technik ansagt; Verhalten fügt es nicht hinzu. Eine falsche Rolle oder ein falscher Zustand ist schlimmer als keiner, denn er verspricht etwas, das das Element nicht tut. Die erste Regel von ARIA lautet: Verwenden Sie es nicht, wenn es ein natives Element oder Attribut gibt.

- Vergeben Sie keine Rolle, die ein Element schon hat, etwa `role="button"` auf einem `<button>`.
- Verwenden Sie nur Rollen, Attribute und Werte, die es gibt, und nur auf Elementen, die sie erlauben.
- Verbergen Sie niemals ein fokussierbares Element mit `aria-hidden="true"`; Tastaturnutzer erreichen es weiterhin, aber Screenreader sagen nichts.
- Wenn Sie eine Rolle verwenden, ergänzen Sie alles, was sie verlangt, etwa `aria-checked` bei `role="checkbox"`, und halten Sie die Zustände per Skript aktuell.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Neuigkeiten erhalten</div>
<a href="/help" aria-hidden="true">Hilfe</a>
```

```html correct
<label><input type="checkbox" name="updates"> Neuigkeiten erhalten</label>
<a href="/help">Hilfe</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Beschriften Sie jedes Formularfeld

Ein Feld braucht eine sichtbare Beschriftung, die im Code mit ihm verbunden ist, damit Screenreader sie ansagen und ein Klick auf die Beschriftung den Fokus ins Feld setzt. Ein Platzhalter ist keine Beschriftung: Er verschwindet, sobald jemand tippt. Fassen Sie zusammengehörige Optionsfelder und Kontrollkästchen in einem `<fieldset>` mit `<legend>` zusammen.

- Verbinden Sie die Beschriftung mit `<label for>` oder indem Sie das Feld darin einschließen.
- Setzen Sie Hinweise und Fehlermeldungen neben das Feld und verbinden Sie sie mit `aria-describedby`; setzen Sie `aria-invalid="true"` auf ein Feld mit Fehler.
- Ergänzen Sie `autocomplete` mit einem gültigen Wert bei Feldern zur Person, etwa `email` oder `postal-code`.
- Sagen Sie in Text, was schiefgelaufen ist und wie man es behebt; ein roter Rahmen allein genügt nicht.

```html incorrect
<input type="email" placeholder="E-Mail">
<span class="error">Ungültig</span>
```

```html correct
<label for="email">E-Mail</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">Geben Sie eine E-Mail-Adresse wie name@example.com ein.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Steuern Sie den Fokus, wenn sich die Seite ändert

Wenn ein Skript ändert, was auf dem Bildschirm steht, muss der Tastaturfokus an eine sinnvolle Stelle. Sonst bleiben Tastatur- und Screenreader-Nutzer bei Inhalten zurück, die es nicht mehr gibt, oder beginnen wieder oben auf der Seite.

- Setzen Sie beim Öffnen eines Dialogs den Fokus hinein, halten Sie ihn dort, solange er offen ist, und geben Sie ihn beim Schließen an das Bedienelement zurück, das ihn geöffnet hat. Das native Element `<dialog>` mit `showModal()` erledigt das meiste davon.
- Setzen Sie nach einem Seitenwechsel im Client den Fokus auf die Hauptüberschrift der neuen Seite oder auf `<main>` und aktualisieren Sie den Dokumenttitel.
- Geben Sie der Seite als erstes fokussierbares Element einen Sprunglink zum Hauptinhalt.
- Achten Sie darauf, dass fixierte Kopfzeilen, Banner oder Chat-Schaltflächen das fokussierte Element nicht verdecken.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">Projekt löschen?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Abbrechen</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
