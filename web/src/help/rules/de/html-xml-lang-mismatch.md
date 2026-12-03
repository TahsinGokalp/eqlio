---
title: Geben Sie in lang und xml:lang dieselbe Sprache an
criteria: 3.1.1
---

## Was das bedeutet

Das `<html>`-Element hat sowohl ein `lang`- als auch ein `xml:lang`-Attribut, und beide nennen unterschiedliche Grundsprachen, zum Beispiel `lang="en"` und `xml:lang="fr"`. Das Attribut `xml:lang` stammt noch aus XHTML. Manche Werkzeuge lesen das eine Attribut, manche das andere; bei einem Widerspruch kann unterschiedliche Software die Seite also für unterschiedliche Sprachen halten.

Für einen Screenreader kann das bedeuten, dass die Seite mit der falschen Stimme und Aussprache vorgelesen wird. Für ein Übersetzungswerkzeug oder eine Suchmaschine kann es bedeuten, dass die falsche Ausgangssprache angenommen wird. Das Problem ist der Widerspruch selbst: Es lässt sich nicht zuverlässig vorhersagen, welcher Wert gewinnt.

Die Prüfung vergleicht nur die primären Sprachcodes. `lang="en-US"` zusammen mit `xml:lang="en-GB"` wird nicht gemeldet, weil beides Englisch ist. Ein Mensch muss trotzdem bestätigen, dass die übereinstimmende Sprache auch die ist, in der die Seite geschrieben ist.

## Wen es betrifft

- Screenreader-Nutzer, die den Text unter Umständen mit den Regeln der falschen Sprache hören.
- Menschen, die Sprachausgabe oder Vorlesefunktionen nutzen.
- Nutzer einer Braillezeile, da die Braille-Ausgabe von der Sprache abhängt.
- Menschen, die auf automatische Übersetzung angewiesen sind.

## So beheben Sie das

1. Legen Sie fest, in welcher Sprache die Seite tatsächlich geschrieben ist.
2. Setzen Sie beide Attribute auf diese Sprache, oder entfernen Sie `xml:lang` einfach. Seiten, die als normales HTML ausgeliefert werden, brauchen es nicht.
3. Wird die Seite als XHTML (`application/xhtml+xml`) ausgeliefert, behalten Sie beide Attribute und geben Sie ihnen denselben Wert.
4. Finden Sie heraus, woher die beiden Werte kommen. Oft ist einer fest in einer Vorlage eingetragen, während der andere der Spracheinstellung der Website folgt; lassen Sie beide derselben Einstellung folgen.
5. Prüfen Sie andere Elemente der Seite, die beide Attribute tragen, da dort derselbe Widerspruch auftreten kann.

## Beispiele

```html incorrect
<html lang="en" xml:lang="fr">
```

```html correct
<html lang="en" xml:lang="en">
```
