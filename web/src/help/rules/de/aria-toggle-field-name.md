---
title: Geben Sie jedem eigenen Schalter, Kontrollkästchen und Optionsfeld einen Namen
criteria: 4.1.2
---

## Was das bedeutet

Ein selbst gebautes Bedienelement zum Ein- und Ausschalten hat keinen zugänglichen Namen. Die Prüfung betrifft Elemente mit den Rollen `checkbox`, `switch`, `radio`, `menuitemcheckbox` und `menuitemradio`. Assistierende Technik kann die Art des Bedienelements ansagen und ob es ein- oder ausgeschaltet ist, aber nicht, was damit ein- oder ausgeschaltet wird.

Native `<input type="checkbox">` und `<input type="radio">` erhalten ihren Namen von einem `<label>`. Ein `<div>` oder `<span>` mit einer ARIA-Rolle kann `<label for>` nicht nutzen; sein Name muss daher aus seinem eigenen Text, aus `aria-label` oder `aria-labelledby` kommen. Fehlt all das, hören die Nutzenden etwa „Schalter, aus“ und sonst nichts.

Die automatische Prüfung findet Bedienelemente ganz ohne Namen. Ob ein vorhandener Name die Einstellung gut beschreibt, kann sie nicht beurteilen; das muss ein Mensch lesen.

## Wen es betrifft

- Screenreader-Nutzende, die nicht erkennen, welche Option sie gerade ändern.
- Menschen, die Sprachsteuerung verwenden und keinen Namen haben, den sie zum Bedienen aussprechen können.
- Menschen mit kognitiven Beeinträchtigungen, die auf klare Beschriftungen neben Einstellungen angewiesen sind und davon profitieren, wenn die sichtbare Beschriftung mit dem Bedienelement verbunden ist.

## So beheben Sie das

1. Verwenden Sie nach Möglichkeit ein natives `<input type="checkbox">` oder `<input type="radio">` mit einem `<label>`. Es bringt Namen, Tastaturbedienung und Zustand von sich aus mit.
2. Setzen Sie bei einem selbst gebauten Bedienelement den Beschriftungstext in das Element, oder verweisen Sie mit `aria-labelledby` auf die `id` der sichtbaren Beschriftung daneben.
3. Verwenden Sie `aria-label` nur, wenn es keinen sichtbaren Text gibt, auf den Sie verweisen können, und halten Sie den Wortlaut gleich mit dem, was Sehende sehen.
4. Benennen Sie bei einer Gruppe von Optionsfeldern jede Option und geben Sie auch der Gruppe einen Namen, zum Beispiel mit `role="radiogroup"` und `aria-labelledby`, das auf die Frage verweist.
5. Achten Sie darauf, dass der Name die Einstellung beschreibt („E-Mail-Benachrichtigungen“), nicht den Zustand („Ein“); der Zustand kommt aus `aria-checked`.

## Beispiele

```html incorrect
<span>Dunkler Modus</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Dunkler Modus</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Raster anzeigen</li>
```
