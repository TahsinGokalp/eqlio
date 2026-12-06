---
title: Laden Sie die Seite überhaupt nicht zeitgesteuert neu und leiten Sie nicht zeitgesteuert weiter
criteria: 2.2.4, 3.2.5
---

## Was das bedeutet

Die Seite hat ein `<meta http-equiv="refresh">`-Element mit einer Verzögerung. Nach dieser Anzahl von Sekunden lädt der Browser die Seite neu oder schickt den Nutzer zu einer anderen Adresse, ohne dass der Nutzer das verlangt hat.

Stufe A meldet einen solchen Zeitgeber bereits, wenn er kürzer als 20 Stunden ist. Stufe AAA lässt keine Ausnahme zu: Unterbrechungen müssen vom Nutzer abhängen (2.2.4 Unterbrechungen), und die Seite darf sich nur auf Anforderung des Nutzers ändern (3.2.5 Änderung auf Anfrage). Darum wird hier jede Aktualisierung mit einer Verzögerung gemeldet, egal wie lang. Eine Weiterleitung mit einer Verzögerung von null wird nicht gemeldet, weil sie geschieht, bevor der Nutzer mit der Seite arbeitet.

Dies ist eine Regel der Stufe AAA. WCAG empfiehlt nicht, AAA als allgemeine Vorgabe für ganze Websites zu verlangen, und Ergebnisse dieser Regel ändern die Bewertung nicht.

## Wen es betrifft

- Screenreader-Nutzer, die an den Anfang der Seite zurückgesetzt werden und erneut von vorn zuhören müssen.
- Menschen, die langsam lesen oder mehr Zeit brauchen, etwa Menschen mit kognitiven Beeinträchtigungen oder Lernbehinderungen.
- Menschen mit motorischen Einschränkungen, die länger brauchen, um ein Formular auszufüllen oder einen Link zu erreichen.
- Alle, die mitten in einer Aufgabe unterbrochen werden und bei ihrer Rückkehr eine veränderte Seite vorfinden.

## So beheben Sie das

1. Entfernen Sie das `<meta http-equiv="refresh">`-Element.
2. Ist die Seite umgezogen, verwenden Sie eine serverseitige Weiterleitung (eine HTTP-Antwort 301 oder 302) statt einer zeitgesteuerten.
3. Müssen Inhalte aktualisiert werden, geben Sie dem Nutzer ein sichtbares Bedienelement zum Aktualisieren, oder aktualisieren Sie nur den geänderten Teil, wenn der Nutzer automatische Aktualisierungen einschaltet.

Die Prüfung betrachtet nur das `<meta>`-Element. Per Skript gestartete Zeitgeber findet sie nicht; prüfen Sie diese von Hand.

## Beispiele

```html incorrect
<head>
  <meta http-equiv="refresh" content="86400">
  <title>Tageskarte</title>
</head>
```

```html correct
<head>
  <title>Tageskarte</title>
</head>
<body>
  <button type="button" id="refresh-menu">Aktuelle Tageskarte anzeigen</button>
</body>
```
