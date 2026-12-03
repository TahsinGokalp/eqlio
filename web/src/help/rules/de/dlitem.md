---
title: Setzen Sie Begriffe und Beschreibungen in eine Definitionsliste
criteria: 1.3.1
---

## Was das bedeutet

Ein `<dt>`- oder `<dd>`-Element steht nicht in einem `<dl>`. Diese Elemente haben nur als Teil einer Beschreibungsliste eine Bedeutung: `<dt>` benennt einen Begriff und `<dd>` gibt dessen Beschreibung oder Wert an. Außerhalb eines `<dl>` sind sie ungültig, und Browser stellen sie nicht als Listenelemente bereit, sodass die Verbindung zwischen Begriff und Beschreibung verloren geht.

Ein `<div>`, das einen Begriff und seine Beschreibung umschließt, ist erlaubt, aber nur, wenn dieses `<div>` selbst ein direktes Kindelement eines `<dl>` ist. Das Problem tritt oft auf, wenn eine Komponente `<dt>`- und `<dd>`-Paare ausgibt und das umgebende `<dl>` fehlt oder durch ein anderes Element ersetzt wurde.

Die automatische Prüfung findet die falsch platzierten Elemente. Ob Sie eine Beschreibungsliste oder etwas anderes gemeint haben, kann sie nicht entscheiden; das ist eine Frage des Inhalts.

## Wen es betrifft

- Screenreader-Nutzende, die nicht mehr hören, dass der Inhalt eine Liste ist, wie viele Einträge sie hat oder welcher Wert zu welchem Begriff gehört.
- Braillezeilen-Nutzende, denen dieselbe Struktur fehlt.
- Menschen, die Werkzeuge verwenden, die Seiten umgestalten oder vereinfachen und dafür gültiges Markup brauchen.

## So beheben Sie das

1. Umschließen Sie die `<dt>`- und `<dd>`-Elemente mit einem `<dl>`.
2. Wenn Sie ein Paar für die Gestaltung mit einem `<div>` gruppieren, stellen Sie sicher, dass dieses `<div>` direkt im `<dl>` steht und nur `<dt>`- und `<dd>`-Elemente enthält.
3. Prüfen Sie Vorlagen und Komponenten, die Paare einzeln ausgeben, und fügen Sie das `<dl>` in der übergeordneten Komponente hinzu, die sie rendert.
4. Besteht der Inhalt nicht wirklich aus Begriffen und Beschreibungen, ersetzen Sie `<dt>` und `<dd>` durch Überschriften und Absätze oder durch eine einfache Liste.

## Beispiele

```html incorrect
<div class="specs">
  <dt>Gewicht</dt>
  <dd>1,2 kg</dd>
</div>
```

```html correct
<dl class="specs">
  <dt>Gewicht</dt>
  <dd>1,2 kg</dd>
</dl>
```

```html incorrect
<ul>
  <li><dt>Farbe</dt><dd>Waldgrün</dd></li>
</ul>
```

```html correct
<dl>
  <div><dt>Farbe</dt><dd>Waldgrün</dd></div>
</dl>
```
