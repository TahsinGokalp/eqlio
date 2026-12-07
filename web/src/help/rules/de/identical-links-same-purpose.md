---
title: Lassen Sie Links mit demselben Namen zum selben Ziel führen
criteria: 2.4.9
---

## Was das bedeutet

Die Seite hat mehrere Links mit demselben zugänglichen Namen, die zu verschiedenen Zielen führen, oder Links mit demselben Namen und unterschiedlichem Zweck. Stufe AAA verlangt, dass sich der Zweck jedes Links allein aus dem Linktext erkennen lässt, ohne den umgebenden Satz, Absatz oder das Listenelement.

Viele Screenreader-Nutzer bewegen sich auf einer Seite, indem sie alle ihre Links auflisten. In dieser Liste erscheinen „Weiterlesen“, „Details“ oder „Hier klicken“ mehrmals ohne Zusammenhang, und niemand kann erkennen, welcher Link der richtige ist.

Die automatische Prüfung vergleicht Links mit gleichem Namen und lässt einen Menschen die prüfen, die zu verschiedenen Adressen führen. Ob zwei Adressen wirklich dieselbe Ressource sind und ob ein Name seinen Link gut genug beschreibt, muss ein Mensch beurteilen.

Dies ist ein Erfolgskriterium der Stufe AAA. WCAG empfiehlt nicht, AAA als allgemeine Vorgabe für ganze Websites zu verlangen, und Ergebnisse dieser Regel ändern die Bewertung nicht.

## Wen es betrifft

- Screenreader-Nutzer, die mit einer Linkliste navigieren oder von Link zu Link springen.
- Nutzer der Sprachsteuerung, die den Linktext sagen, um einem Link zu folgen.
- Menschen mit kognitiven Beeinträchtigungen, denen ein Linktext hilft, der für sich allein verständlich ist.

## So beheben Sie das

1. Schreiben Sie einen Linktext, der sagt, wohin der Link führt oder was er tut, zum Beispiel „Mehr über unsere Rückgaberegeln“.
2. Muss der sichtbare Text kurz bleiben, ergänzen Sie die fehlenden Wörter im Link selbst, zum Beispiel mit visuell verborgenem Text im Link.
3. Geben Sie Links, die zum selben Ziel führen, denselben Namen, und Links, die zu verschiedenen Zielen führen, verschiedene Namen.
4. Vermeiden Sie allgemeine Namen wie „Hier klicken“, „Mehr“ und „Details“ ohne weiteren Text.

## Beispiele

```html incorrect
<h2>Rücksendungen</h2>
<p>Sie können Artikel innerhalb von 30 Tagen zurücksenden. <a href="/returns">Weiterlesen</a></p>
<h2>Lieferung</h2>
<p>Wir liefern innerhalb von zwei Werktagen. <a href="/delivery">Weiterlesen</a></p>
```

```html correct
<h2>Rücksendungen</h2>
<p>Sie können Artikel innerhalb von 30 Tagen zurücksenden. <a href="/returns">Mehr über Rücksendungen</a></p>
<h2>Lieferung</h2>
<p>Wir liefern innerhalb von zwei Werktagen. <a href="/delivery">Mehr über die Lieferung</a></p>
```
