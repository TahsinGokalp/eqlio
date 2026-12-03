---
title: Verwenden Sie gültige autocomplete-Werte in Feldern für persönliche Daten
criteria: 1.3.5
---

## Was das bedeutet

Ein Formularfeld hat ein `autocomplete`-Attribut, dessen Wert der Browser nicht kennt, oder der Wert passt nicht zur Art des Feldes. HTML legt eine feste Menge von Token fest, etwa `name`, `email`, `tel`, `street-address` und `postal-code`. Verwendet ein Feld eines davon richtig, können Browser es aus gespeicherten Angaben ausfüllen, und Hilfsprogramme können vertraute Symbole oder Beschriftungen hinzufügen.

Ein erfundener Wert (`autocomplete="mail"`), ein Tippfehler, Token in der falschen Reihenfolge oder ein Token, das nicht zum Eingabetyp passt (etwa `autocomplete="email"` an einem Kontrollkästchen), verhindern all das.

Die automatische Prüfung kann bestätigen, dass ein Wert gültig ist und zum Feldtyp passt. Ob einem Feld, das persönliche Daten abfragt, `autocomplete` ganz fehlt oder ob das Token beschreibt, was das Feld wirklich abfragt, kann sie nicht erkennen. Prüfen Sie beides von Hand.

## Wen es betrifft

- Menschen mit motorischen Beeinträchtigungen, für die Tippen langsam oder anstrengend ist und denen automatisches Ausfüllen spürbar Mühe erspart.
- Menschen mit kognitiven Beeinträchtigungen oder Gedächtnisproblemen, denen es womöglich schwerfällt, sich an Angaben wie eine Postleitzahl zu erinnern oder sie richtig zu schreiben.
- Menschen, die Werkzeuge verwenden, die bekannten Feldtypen Symbole oder vereinfachte Beschriftungen hinzufügen.
- Mobile Nutzende, die von weniger Tastatureingaben profitieren.

## So beheben Sie das

1. Wählen Sie für jedes Feld, das nach Angaben zur Person fragt, das Token, das zu seinem Zweck passt: `given-name`, `family-name`, `email`, `tel`, `bday`, `country-name`, `postal-code` und so weiter.
2. Korrigieren Sie Schreibweise und Reihenfolge. Optionale Teile stehen vorn: ein Abschnittsname (`section-…`), dann `shipping` oder `billing`, dann bei Kontaktfeldern `home`, `work` oder `mobile`, dann das Feld-Token.
3. Stellen Sie sicher, dass das Token zum Eingabetyp passt; `tel` gehört in ein Text- oder Telefonfeld, nicht in ein Zahlenfeld.
4. Verwenden Sie `autocomplete="off"` nur, wenn es einen echten Grund gibt, etwa bei einem Einmalcode; der Wert ist gültig, nimmt aber den Nutzen weg.
5. Verwenden Sie `autocomplete` nicht, um eigene Kennzeichnungen zu speichern; nehmen Sie stattdessen ein `data-`-Attribut.

## Beispiele

```html incorrect
<label for="em">E-Mail</label>
<input id="em" type="email" autocomplete="e-mail">
<label for="zip">Postleitzahl</label>
<input id="zip" type="text" autocomplete="postal-code shipping">
```

```html correct
<label for="em">E-Mail</label>
<input id="em" type="email" autocomplete="email">
<label for="zip">Postleitzahl</label>
<input id="zip" type="text" autocomplete="shipping postal-code">
```
