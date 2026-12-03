---
title: Ergänzen Sie die Zustände und Eigenschaften, die eine Rolle braucht
criteria: 4.1.2
---

## Was das bedeutet

Ein Element hat eine `role`, die bestimmte ARIA-Zustände oder -Eigenschaften braucht, und mindestens einer davon fehlt. So brauchen `role="checkbox"` und `role="switch"` ein `aria-checked`, `role="slider"` braucht `aria-valuenow` und `role="combobox"` braucht `aria-expanded`. Native Elemente wie `<input type="checkbox">` liefern diese Information von sich aus; selbst gebaute Widgets aus `<div>` oder `<span>` müssen sie im Code bereitstellen.

Ohne das erforderliche Attribut kann assistierende Technik den aktuellen Zustand des Widgets nicht melden. Ein Screenreader sagt womöglich „Kontrollkästchen“, ohne zu sagen, ob es aktiviert ist, oder „Schieberegler“ ohne Wert. Die Nutzenden können dann nicht erkennen, in welchem Zustand das Bedienelement ist oder ob ihre Aktion etwas verändert hat.

Die Prüfung findet fehlende Attribute. Ob die gesetzten Werte während der Bedienung aktuell gehalten werden, kann sie nicht beurteilen; das muss weiterhin getestet werden.

## Wen es betrifft

- Screenreader-Nutzende, die nicht hören, ob ein Bedienelement ein- oder ausgeschaltet, geöffnet oder geschlossen ist oder welchen Wert es hat.
- Braillezeilen-Nutzende, denen dieselbe Zustandsinformation fehlt.
- Menschen, die Sprachsteuerung oder Schaltersteuerung verwenden; ihre Werkzeuge beschreiben das Bedienelement womöglich falsch.

## So beheben Sie das

1. Verwenden Sie nach Möglichkeit stattdessen das native Element: `<input type="checkbox">`, `<input type="range">` oder `<select>`. Dann verwaltet der Browser den Zustand für Sie.
2. Wenn Sie das selbst gebaute Widget behalten, fügen Sie jedes erforderliche Attribut mit einem gültigen Anfangswert hinzu, etwa `aria-checked="false"`.
3. Aktualisieren Sie das Attribut per Skript bei jeder Zustandsänderung, ob per Maus, Tastatur oder Touch.
4. Prüfen Sie, ob die `role` die beabsichtigte ist. Ergibt ein erforderliches Attribut für Ihr Widget keinen Sinn, braucht das Widget womöglich eine andere Rolle.
5. Testen Sie das Widget mit einem Screenreader, um sicherzugehen, dass der Zustand angesagt wird und sich bei der Bedienung ändert.

## Beispiele

```html incorrect
<div role="checkbox" tabindex="0">Per E-Mail über neue Versionen informieren</div>
<div role="combobox" tabindex="0" aria-controls="city-list">Stadt auswählen</div>
```

```html correct
<div role="checkbox" tabindex="0" aria-checked="false">Per E-Mail über neue Versionen informieren</div>
<div role="combobox" tabindex="0" aria-controls="city-list" aria-expanded="false">Stadt auswählen</div>
```
