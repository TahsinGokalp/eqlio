---
title: Laden Sie die Seite nicht zeitgesteuert neu und leiten Sie nicht zeitgesteuert weiter
criteria: 2.2.1
---

## Was das bedeutet

Die Seite hat ein `<meta http-equiv="refresh">`-Element mit einer Verzögerung. Nach dieser Anzahl von Sekunden lädt der Browser die Seite neu oder schickt den Nutzer zu einer anderen Adresse, und der Nutzer kann das weder verhindern noch verlangsamen noch mehr Zeit anfordern.

Eine solche zeitgesteuerte Änderung kann die Seite wegziehen, während jemand noch liest oder ein Formular ausfüllt. Die Position auf der Seite geht verloren, und alles Eingegebene ist unter Umständen weg. Eine Weiterleitung mit einer Verzögerung von null wird nicht gemeldet, weil sie geschieht, bevor der Nutzer mit der Seite arbeitet. Verzögerungen von 20 Stunden oder mehr werden ebenfalls nicht gemeldet, weil die Zeitbegrenzung lang genug ist, um niemanden zu stören.

## Wen es betrifft

- Screenreader-Nutzer, die an den Anfang der Seite zurückgesetzt werden und erneut von vorn zuhören müssen.
- Menschen, die langsam lesen oder mehr Zeit brauchen, etwa Menschen mit kognitiven Beeinträchtigungen oder Lernbehinderungen.
- Menschen mit motorischen Einschränkungen, die länger brauchen, um ein Formular auszufüllen oder einen Link zu erreichen.
- Alle, die mitten in einer Aufgabe unterbrochen werden und bei ihrer Rückkehr eine veränderte Seite vorfinden.

## So beheben Sie das

1. Entfernen Sie das `<meta http-equiv="refresh">`-Element.
2. Ist die Seite umgezogen, verwenden Sie eine serverseitige Weiterleitung (eine HTTP-Antwort 301 oder 302) statt einer zeitgesteuerten.
3. Müssen Inhalte aktualisiert werden, aktualisieren Sie per Skript nur den geänderten Teil und kündigen Sie die Änderung zurückhaltend an, statt die ganze Seite neu zu laden.
4. Ist ein Neuladen wirklich nötig, geben Sie dem Nutzer ein sichtbares Bedienelement zum Neuladen, oder lassen Sie ihn die automatische Aktualisierung abschalten, verlängern oder vor dem Start ein längeres Intervall festlegen.
5. Zeigen Sie einen Hinweis „Sie werden weitergeleitet“ an, geben Sie zusätzlich einen Link, dem der Nutzer folgen kann, wenn er bereit ist.

Die Prüfung betrachtet nur das `<meta>`-Element. Per Skript gestartete Zeitgeber findet sie nicht; prüfen Sie diese von Hand.

## Beispiele

```html incorrect
<head>
  <meta http-equiv="refresh" content="30">
  <title>Live-Ergebnisse</title>
</head>
```

```html correct
<head>
  <title>Live-Ergebnisse</title>
</head>
<body>
  <button type="button" id="refresh-scores">Ergebnisse aktualisieren</button>
</body>
```

```html incorrect
<meta http-equiv="refresh" content="5; url=/new-location">
```

```html correct
<p>Diese Seite ist umgezogen. <a href="/new-location">Zur neuen Seite</a>.</p>
```
