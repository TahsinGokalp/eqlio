---
title: Platzieren Sie Widget-Einträge in dem Container, zu dem sie gehören
criteria: 1.3.1
---

## Was das bedeutet

Ein Element hat eine `role`, die nur innerhalb einer bestimmten Art von Container sinnvoll ist, steht aber nicht in einem solchen Container. So muss ein `tab` in einer `tablist` stehen, eine `option` in einer `listbox` oder einer `group` darin, ein `listitem` in einer `list`, ein `menuitem` in einem `menu` oder einer `menubar`, ein `treeitem` in einem `tree` und eine `row` in einer `table`, einem `grid`, einem `treegrid` oder einer `rowgroup`.

Eintrag und Container bilden eine Einheit. Assistierende Technik nutzt den Container, um zu melden, wie viele Einträge es gibt, an welcher Stelle der aktuelle steht und mit welchen Tasten man zwischen ihnen wechselt. Ein verwaister Eintrag wird womöglich ohne diesen Zusammenhang, mit der falschen Rolle oder gar nicht als interaktives Element angesagt.

Die Prüfung sucht den erforderlichen Container unter den übergeordneten Elementen des Eintrags. Ob sich das Widget insgesamt so verhält, wie seine Rollen es versprechen, kann sie nicht beurteilen; Tests mit Tastatur und Screenreader bleiben nötig.

## Wen es betrifft

- Screenreader-Nutzende, denen Positionsangaben wie „Tab 2 von 4“ fehlen und die die Einträge womöglich nicht als Teil eines Bedienelements erkennen.
- Braillezeilen-Nutzende, aus demselben Grund.
- Tastaturnutzende, wenn die erwartete Bedienung mit den Pfeiltasten an den Container gebunden ist.

## So beheben Sie das

1. Umschließen Sie die Einträge mit einem Element, das die erforderliche Container-Rolle hat, etwa `role="tablist"` um eine Gruppe von Tabs.
2. Achten Sie auf dazwischenliegende Elemente mit eigener Rolle, etwa ein `<ul>` oder `<li>`, und entfernen Sie die Rolle oder setzen Sie `role="none"`, damit die Beziehung nicht unterbrochen wird.
3. Werden die Einträge in einer anderen Komponente als ihr Container gerendert, stellen Sie sicher, dass sie im fertigen Markup trotzdem richtig verschachtelt sind.
4. Gehört das Element nicht wirklich zu einem solchen Widget, entfernen Sie seine Rolle und verwenden Sie stattdessen einfaches HTML.
5. Geben Sie dem Container einen Namen, zum Beispiel mit `aria-label`, wenn es auf der Seite mehr als ein ähnliches Widget gibt.

## Beispiele

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Überblick</button>
  <button role="tab" aria-selected="false">Bewertungen</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Produktdetails">
  <button role="tab" aria-selected="true">Überblick</button>
  <button role="tab" aria-selected="false">Bewertungen</button>
</div>
```
