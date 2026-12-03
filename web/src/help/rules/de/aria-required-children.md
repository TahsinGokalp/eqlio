---
title: Setzen Sie die richtigen Einträge in zusammengesetzte Widgets und Listen
criteria: 1.3.1
---

## Was das bedeutet

Ein Element hat eine `role`, die bestimmte Rollen bei den untergeordneten Elementen erwartet, doch sein Inhalt passt nicht dazu. Manche Rollen sind nur als Container für bestimmte Einträge sinnvoll: Eine `list` enthält `listitem`-Elemente, eine `listbox` enthält `option`-Elemente, eine `tablist` enthält `tab`-Elemente, ein `menu` enthält Menüpunkte, ein `tree` enthält `treeitem`-Elemente, und eine `table` oder ein `grid` enthält Zeilen. Hier fehlen dem Container die erwarteten Einträge, oder er enthält direkt Elemente mit anderen Rollen.

Assistierende Technik nutzt diese Struktur, um zu sagen, wie viele Einträge es gibt, welcher ausgewählt ist und wie man zwischen ihnen wechselt. Ist sie fehlerhaft, sagt ein Screenreader womöglich „Liste, 0 Einträge“, findet die Optionen gar nicht, oder die erwartete Tastaturbedienung funktioniert nicht.

Die Prüfung untersucht die Rollen im Markup. Ob später per Skript hinzugefügte Einträge den Container richtig füllen, kann sie nicht beurteilen; testen Sie das Widget daher in jedem Zustand.

## Wen es betrifft

- Screenreader-Nutzende, denen Anzahl, Position und Auswahlstatus der Einträge fehlen.
- Braillezeilen-Nutzende, aus demselben Grund.
- Menschen, die mit der Tastatur und assistierender Technik arbeiten, die sich anhand der Struktur zwischen den Einträgen bewegt.

## So beheben Sie das

1. Schlagen Sie nach, welche untergeordneten Rollen die Rolle des Containers verlangt, und geben Sie jedem Eintrag diese Rolle, etwa `role="option"` innerhalb einer `listbox`.
2. Entfernen Sie Elemente zwischen dem Container und seinen Einträgen, die eine eigene Rolle mitbringen. Ein häufiger Fall ist ein `<li>` innerhalb von `role="tablist"`: Das `<li>` behält seine Rolle als Listenelement. Kennzeichnen Sie es daher mit `role="none"` oder bauen Sie das Markup um.
3. Verschieben Sie Überschriften, Schaltflächen und andere nicht dazugehörige Inhalte aus dem Container heraus.
4. Ist der Container absichtlich leer, während Inhalte laden, fügen Sie gegebenenfalls `aria-busy="true"` hinzu und füllen Sie ihn, bevor er angezeigt wird.
5. Verhält sich das Element nicht wirklich wie dieses Widget, entfernen Sie die Rolle und verwenden Sie stattdessen einfaches HTML.

## Beispiele

```html incorrect
<div role="listbox" tabindex="0" aria-label="Größe">
  <div>Klein</div>
  <div>Mittel</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Größe">
  <div role="option" aria-selected="true">Klein</div>
  <div role="option" aria-selected="false">Mittel</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Überblick</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Überblick</button></li>
</ul>
```
