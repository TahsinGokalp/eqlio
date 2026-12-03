---
title: Verwenden Sie nur gültige ARIA-Rollenwerte
criteria: 4.1.2
---

## Was das bedeutet

Ein Element hat ein `role`-Attribut, dessen Wert keine echte, verwendbare ARIA-Rolle ist. Das kann ein Tippfehler sein (`navgation`), ein erfundener Wert (`nav`, `card`, `tooltip-trigger`) oder eine abstrakte Rolle. Abstrakte Rollen wie `widget`, `input`, `command`, `landmark`, `section`, `structure`, `range`, `select` und `composite` dienen nur dazu, die Spezifikation zu gliedern; sie dürfen nicht an Elementen verwendet werden.

Browser ignorieren Rollenwerte, die sie nicht kennen. Ist keiner der Werte im Attribut gültig, fällt das Element auf seine native Rolle zurück, bei einem `<div>` oder `<span>` also auf gar keine aussagekräftige Rolle. Gemeint war vermutlich eine Landmark, ein Widget oder eine andere Struktur, doch bei den Nutzenden assistierender Technik kommt sie nie an.

Die Prüfung bestätigt, dass jeder Rollenwert eine gültige, nicht abstrakte Rolle ist. Ob die gewählte Rolle zum Element passt, kann sie nicht beurteilen; das bleibt eine Frage der Einschätzung.

## Wen es betrifft

- Screenreader-Nutzende, denen Landmarks zur Navigation fehlen oder die Bedienelemente ohne die beabsichtigte Rolle hören.
- Braillezeilen-Nutzende, denen dieselben Informationen fehlen.
- Menschen, die Sprachsteuerung verwenden; ihre Befehle hängen davon ab, welche Art von Bedienelement ein Element ist.

## So beheben Sie das

1. Vergleichen Sie die Schreibweise mit der Liste der Rollen in der ARIA-Spezifikation. Rollenwerte werden kleingeschrieben.
2. Ersetzen Sie erfundene oder abstrakte Werte durch die konkrete Rolle, die Sie brauchen, etwa `navigation`, `button` oder `tabpanel`.
3. Noch besser: Verwenden Sie das native Element, das die Rolle bereits hat, also `<nav>`, `<button>`, `<main>`, `<header>` und so weiter.
4. War der Wert nur ein Ansatzpunkt für Gestaltung oder Skripte, verschieben Sie ihn in eine Klasse oder ein Datenattribut.
5. Wenn Sie mehrere Rollen als Ausweichwerte angeben, stellen Sie sicher, dass zumindest die erste gültig und breit unterstützt ist.

## Beispiele

```html incorrect
<div role="nav">
  <a href="/">Startseite</a>
  <a href="/blog">Blog</a>
</div>
<div role="input" contenteditable="true" aria-label="Kommentar"></div>
```

```html correct
<nav>
  <a href="/">Startseite</a>
  <a href="/blog">Blog</a>
</nav>
<div role="textbox" contenteditable="true" aria-label="Kommentar"></div>
```
