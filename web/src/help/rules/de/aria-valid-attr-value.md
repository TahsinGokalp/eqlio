---
title: Verwenden Sie in ARIA-Attributen nur erlaubte Werte
criteria: 4.1.2
---

## Was das bedeutet

Ein ARIA-Attribut an diesem Element hat einen Wert, den die ARIA-Spezifikation nicht erlaubt. Jedes ARIA-Attribut erwartet eine bestimmte Art von Wert: `true` oder `false`, ein Wort aus einer festen Liste, eine Zahl oder die `id` eines anderen Elements. Passt der Wert nicht, ignorieren Browser das Attribut womöglich oder greifen auf einen Standardwert zurück, sodass assistierende Technik falsche oder gar keine Informationen erhält.

Typische Ursachen sind ein Tippfehler (`aria-expanded="ture"`), ein Wort aus der falschen Liste (`aria-live="on"`) oder ein Verweis auf eine `id`, die es auf der Seite nicht gibt (`aria-controls="menu-1"`, obwohl das Menü eine andere `id` hat).

Die automatische Prüfung kann einen Wert mit dem vergleichen, was die Spezifikation erlaubt, und referenzierte `id`-Werte nachschlagen. Ob ein gültiger Wert dem entspricht, was das Bedienelement tatsächlich tut, etwa `aria-expanded="false"` an einem geöffneten Menü, kann sie nicht erkennen; testen Sie das mit assistierender Technik.

## Wen es betrifft

- Screenreader-Nutzende, die womöglich den falschen Zustand hören, etwa ein zugeklapptes Menü als aufgeklappt, oder gar keinen Zustand.
- Nutzende von Braillezeilen und anderer assistierender Technik, die dieselben Eigenschaften ausliest.
- Menschen, die Sprachsteuerung verwenden, wenn ein fehlerhafter Verweis den Namen entfernt, den sie aussprechen würden.

## So beheben Sie das

1. Vergleichen Sie das gemeldete Attribut mit den dafür erlaubten Werten. Boolesche Zustände nehmen `true` oder `false` an; Token-Attribute wie `aria-live` nehmen nur die aufgeführten Wörter an (`off`, `polite`, `assertive`).
2. Korrigieren Sie Schreibweise sowie Groß- und Kleinschreibung. Werte werden kleingeschrieben.
3. Stellen Sie bei Attributen, die auf andere Elemente verweisen (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`), sicher, dass jede genannte `id` auf der Seite existiert. Trennen Sie mehrere `id`-Werte durch Leerzeichen, nicht durch Kommas.
4. Wird der Wert per Skript gesetzt, sorgen Sie dafür, dass das Skript nie eine leere Zeichenkette, `undefined` oder `null` schreibt.
5. Entfernen Sie ein ARIA-Attribut lieber ganz, als es mit einem Platzhalterwert stehen zu lassen.

## Beispiele

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menü</button>
<ul id="main-menu">...</ul>
<div aria-live="on">3 Artikel im Warenkorb</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menü</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">3 Artikel im Warenkorb</div>
```
