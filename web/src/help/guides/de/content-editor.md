---
title: Barrierefreiheit in der Redaktion
summary: Überschriften, Textalternativen, Linktexte, Tabellen, einfache Sprache und das Veröffentlichen von Dokumenten und Videos.
---

Auch eine barrierefreie Vorlage lässt sich mit Inhalten füllen, die Menschen ausschließen: ein Bild ohne Textalternative, ein Link „Hier klicken“, eine Tabelle aus Leerzeichen, ein Video ohne Untertitel. Die Redaktion entscheidet darüber jeden Tag, meist im Editor eines Content-Management-Systems statt im Code. Dieser Leitfaden beschreibt, was Sie vor dem Veröffentlichen prüfen sollten. Die Beispiele zeigen das HTML, das Ihr Editor erzeugt; in den meisten Editoren sind dieselben Entscheidungen Schaltflächen und Felder. Jeder Abschnitt verweist auf die Regeln, die das prüfen, und auf die zugrunde liegenden Erfolgskriterien.

## Gliedern Sie die Seite mit einem Titel und Überschriften

Screenreader-Nutzer springen von Überschrift zu Überschrift, um sich zurechtzufinden, so wie sehende Menschen eine Seite überfliegen. Überschriften helfen nur, wenn sie echte Überschriften sind, kein fetter Text, und wenn ihre Ebenen die Struktur abbilden. Der Seitentitel, der im Browser-Tab steht, wird als Erstes angesagt.

- Geben Sie jeder Seite einen eindeutigen Titel, der mit dem Seitenspezifischen beginnt: „Öffnungszeiten – Stadtbibliothek“.
- Verwenden Sie eine Überschrift der ersten Ebene für das Thema der Seite, dann Überschriften der zweiten Ebene für ihre Abschnitte, ohne Ebenen zu überspringen.
- Wählen Sie die Ebene einer Überschrift nach ihrer Stelle in der Struktur, nicht danach, wie groß sie aussieht.

```html incorrect
<title>Seite</title>
<p><b>Öffnungszeiten</b></p>
<h4>Feiertage</h4>
```

```html correct
<title>Öffnungszeiten – Stadtbibliothek</title>
<h1>Öffnungszeiten</h1>
<h2>Feiertage</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Schreiben Sie Textalternativen für Bilder

Eine Textalternative ersetzt das Bild für Menschen, die es nicht sehen können. Schreiben Sie, was das Bild den Lesenden an dieser Stelle mitteilt, in einem Satz oder kürzer; dasselbe Foto kann auf verschiedenen Seiten verschiedene Texte brauchen. Ein rein dekoratives Bild erhält eine leere Alternative, damit Screenreader es überspringen.

- Beginnen Sie nicht mit „Bild von“; Screenreader sagen bereits an, dass es sich um ein Bild handelt.
- Sagen Sie bei einem Bild, das ein Link ist, wohin der Link führt.
- Geben Sie bei einem Diagramm oder einer Infografik eine kurze Alternative und stellen Sie die vollständigen Informationen in den Text oder eine Tabelle daneben.
- Setzen Sie keinen Text in Bilder; wenn es sein muss, wiederholen Sie ihn vollständig in der Alternative.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="Die zwölf Mitglieder des Support-Teams vor dem neuen Büro">
<img src="sales-chart.png" alt="Der Umsatz stieg 2026 in jedem Quartal; die Zahlen stehen in der Tabelle unten.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Formulieren Sie Linktexte, die das Ziel nennen

Viele Menschen gehen die Links einer Seite als Liste durch, ohne den umgebenden Text. „Hier klicken“, „Mehr lesen“ und nackte Adressen klingen in dieser Liste alle gleich. Der Linktext allein oder zusammen mit seinem Satz muss sagen, wohin der Link führt.

- Setzen Sie die Wörter, die das Ziel benennen, in den Link.
- Nennen Sie Format und Größe eines Downloads: „Jahresbericht (PDF, 2 MB)“.
- Geben Sie Links zum selben Ziel denselben Text und Links zu verschiedenen Zielen verschiedene Texte.

```html incorrect
<p>Unser Jahresbericht ist fertig. <a href="/report.pdf">Hier klicken</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p>Laden Sie den <a href="/report.pdf">Jahresbericht 2026 (PDF, 2 MB)</a> herunter.</p>
<a href="https://example.com/a/b?id=4031">Antrag auf einen Bibliotheksausweis</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Verwenden Sie Tabellen für Daten, mit Kopfzellen

Ein Screenreader liest eine Datentabelle Zelle für Zelle und sagt die Kopfzelle jeder Spalte und Zeile an, sofern die Tabelle echte Kopfzellen hat. Verwenden Sie Tabellen nur für Daten, nie um Text nebeneinander zu setzen, und halten Sie sie einfach.

- Zeichnen Sie die erste Zeile als Kopfzellen aus, und die erste Spalte, wenn sie die Zeilen benennt.
- Geben Sie der Tabelle eine Tabellenbeschriftung oder eine Überschrift direkt davor, die sagt, was sie zeigt.
- Vermeiden Sie verbundene Zellen und leere Zeilen als Abstand; teilen Sie eine komplexe Tabelle in mehrere einfache auf.

```html incorrect
<table>
  <tr><td><b>Tag</b></td><td><b>Uhrzeit</b></td></tr>
  <tr><td>Montag</td><td>9:00–17:00</td></tr>
</table>
```

```html correct
<table>
  <caption>Öffnungszeiten</caption>
  <tr><th scope="col">Tag</th><th scope="col">Uhrzeit</th></tr>
  <tr><th scope="row">Montag</th><td>9:00–17:00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Schreiben Sie verständlich und kennzeichnen Sie die Sprache

Klarer Text hilft allen, manchen Menschen aber besonders: Menschen mit kognitiven Beeinträchtigungen oder Lernschwierigkeiten, Menschen, die in einer Fremdsprache lesen, Menschen in Eile. Screenreader müssen außerdem die Sprache des Textes kennen, um ihn richtig auszusprechen.

- Stellen Sie das Wichtigste an den Anfang; verwenden Sie kurze Sätze und Wörter aus dem Alltag.
- Erklären Sie Abkürzungen und Fachbegriffe, wenn Sie sie zum ersten Mal verwenden.
- Gliedern Sie lange Texte mit Überschriften und Listen.
- Ist ein Abschnitt in einer anderen Sprache als die Seite, kennzeichnen Sie seine Sprache; die meisten Editoren haben dafür eine Einstellung.

```html incorrect
<p>Die Einreichung von Anträgen hat nach Erhalt der erforderlichen Unterlagen durch den KSS zu erfolgen.</p>
<p>Il nostro motto: la biblioteca è di tutti.</p>
```

```html correct
<p>Senden Sie Ihren Antrag, nachdem Ihnen der Kundenservice die Formulare geschickt hat.</p>
<p>Unser Motto: <span lang="it">la biblioteca è di tutti</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Veröffentlichen Sie Dokumente und Videos mit Sorgfalt

Ein PDF oder ein Video ist Teil der Seite und braucht dieselbe Sorgfalt. Ein gescanntes PDF ist nur ein Bild von Text; ein Video ohne Untertitel schließt alle aus, die es nicht hören können.

- Bevorzugen Sie eine Webseite gegenüber einem Dokument. Wenn Sie ein PDF veröffentlichen, exportieren Sie es als getaggtes PDF aus einer Quelle mit Überschriften, Titel, Sprache und Textalternativen.
- Geben Sie jedem Video mit Sprache Untertitel, die überarbeitet und nicht nur automatisch erzeugt sind, und reinen Audioinhalten ein Transkript.
- Beschreiben Sie im Video oder in einer Audiodeskription, was gezeigt, aber nicht gesagt wird.
- Lassen Sie Audio oder Video nicht von selbst mit Ton abspielen.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.de.vtt" srclang="de" label="Deutsch">
</video>
<p><a href="welcome-transcript.html">Transkript des Begrüßungsvideos</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
