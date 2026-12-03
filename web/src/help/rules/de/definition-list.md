---
title: Beschränken Sie Definitionslisten auf Begriffe und Beschreibungen
criteria: 1.3.1
---

## Was das bedeutet

Ein `<dl>`-Element enthält etwas anderes als das, was eine Beschreibungsliste enthalten darf. Ein `<dl>` ist eine Liste von Name-Wert-Gruppen: Jede Gruppe hat einen oder mehrere `<dt>`-Begriffe, gefolgt von einer oder mehreren `<dd>`-Beschreibungen. Direkt in einem `<dl>` dürfen nur `<dt>`- und `<dd>`-Elemente stehen, `<div>`-Elemente, die jeweils eine ganze Gruppe umschließen, sowie `<script>` oder `<template>`.

Steht ein `<p>`, ein `<span>`, eine Überschrift oder loser Text direkt in der Liste, oder kommt ein `<dd>` vor jedem `<dt>`, ist die Struktur fehlerhaft. Assistierende Technik meldet dann womöglich die falsche Anzahl von Einträgen, überspringt Inhalte oder ordnet Begriffe nicht ihren Beschreibungen zu.

Die automatische Prüfung betrachtet die Struktur des Markups. Ob eine Beschreibungsliste überhaupt die richtige Wahl ist, kann sie nicht beurteilen; ein Mensch muss entscheiden, ob der Inhalt wirklich aus Begriffen und Werten besteht.

## Wen es betrifft

- Screenreader-Nutzende, die anhand der Listenstruktur hören, wie viele Einträge es gibt und welche Beschreibung zu welchem Begriff gehört.
- Braillezeilen-Nutzende, die dieselbe Struktur in anderer Form erhalten.
- Menschen, die Lese- oder Umformatierungswerkzeuge verwenden, die auf korrektes Markup angewiesen sind.

## So beheben Sie das

1. Stellen Sie sicher, dass jedes Kindelement des `<dl>` ein `<dt>`, ein `<dd>`, ein `<div>`, ein `<script>` oder ein `<template>` ist.
2. Ordnen Sie jede Gruppe richtig: zuerst der Begriff oder die Begriffe in `<dt>`, dann die Beschreibung oder die Beschreibungen in `<dd>`.
3. Verschieben Sie Überschriften, Absätze und andere Inhalte aus dem `<dl>` heraus oder in ein `<dd>` hinein.
4. Brauchen Sie einen Container für die Gestaltung, verwenden Sie ein `<div>` um genau eine Gruppe und setzen Sie nur `<dt>`- und `<dd>`-Elemente hinein.
5. Besteht der Inhalt nicht aus Begriffen und Werten, verwenden Sie stattdessen eine einfache Liste oder Absätze.

## Beispiele

```html incorrect
<dl>
  <h3>Versand</h3>
  <dd>2 bis 4 Werktage</dd>
  <dt>Lieferzeit</dt>
  <span>Rückgabe: 30 Tage</span>
</dl>
```

```html correct
<h3>Versand</h3>
<dl>
  <dt>Lieferzeit</dt>
  <dd>2 bis 4 Werktage</dd>
  <div><dt>Rückgabe</dt><dd>30 Tage</dd></div>
</dl>
```
