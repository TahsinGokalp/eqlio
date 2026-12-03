---
title: Setzen Sie Listenelemente in eine Liste
criteria: 1.3.1
---

## Was das bedeutet

Ein `<li>`-Element steht nicht in einem `<ul>`-, `<ol>`- oder `<menu>`-Element (oder einem Element mit `role="list"`). Ein Listenelement hat nur als Teil einer Liste eine Bedeutung. Allein zeichnen Browser vielleicht noch einen Aufzählungspunkt, aber assistierende Technik weiß nicht, zu welcher Liste es gehört, wie viele Einträge es gibt oder wo die Liste beginnt und endet.

Das passiert oft, wenn Listenelemente auf mehrere Komponenten verteilt sind, wenn ein umschließendes `<div>` das Listenelement ersetzt oder wenn die Rolle der übergeordneten Liste mit ARIA geändert wurde, zum Beispiel `<ul role="navigation">`.

Die Prüfung kontrolliert das übergeordnete Element. Ob eine Gruppe von Einträgen so gegliedert ist, wie es das visuelle Design nahelegt, erkennt sie nicht; ein Mensch sollte sich ansehen, wie die Einträge dargestellt werden.

## Wen es betrifft

- Screenreader-Nutzer, die sonst „Liste, 4 Einträge“ hören und von Eintrag zu Eintrag springen könnten.
- Nutzer einer Braillezeile, deren Ausgabe auf der Listenstruktur beruht.
- Menschen, die Lesemodi oder eigene Stylesheets verwenden, die korrektes Markup brauchen, um Inhalte anzuordnen.

## So beheben Sie das

1. Umschließen Sie die `<li>`-Elemente mit einem `<ul>` (für ungeordnete Einträge) oder einem `<ol>` (wenn die Reihenfolge wichtig ist).
2. Gibt eine Komponente einzelne `<li>`-Elemente aus, stellen Sie sicher, dass die übergeordnete Komponente das Listenelement um sie herum ausgibt.
3. Überschreiben Sie nicht die Rolle der übergeordneten Liste. Brauchen Sie eine Navigations-Landmark, umschließen Sie die Liste mit einem `<nav>`-Element, statt der Liste `role="navigation"` zu geben.
4. Gehört der Eintrag gar nicht zu einer Liste, ersetzen Sie das `<li>` durch ein passenderes Element, etwa ein `<p>` oder `<div>`.
5. Behalten Sie das Listen-Markup bei, wenn Sie Aufzählungspunkte mit CSS entfernen; manche Browser lassen die Listensemantik fallen, wenn `list-style: none` gesetzt ist, daher kann `role="list"` am `<ul>` helfen.

## Beispiele

```html incorrect
<div class="menu">
  <li><a href="/">Startseite</a></li>
  <li><a href="/contact">Kontakt</a></li>
</div>
```

```html correct
<nav aria-label="Hauptmenü">
  <ul class="menu">
    <li><a href="/">Startseite</a></li>
    <li><a href="/contact">Kontakt</a></li>
  </ul>
</nav>
```
