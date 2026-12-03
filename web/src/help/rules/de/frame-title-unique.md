---
title: Geben Sie jedem Frame einen Titel, der ihn von den anderen unterscheidet
criteria: 4.1.2
---

## Was das bedeutet

Zwei oder mehr `<iframe>`- oder `<frame>`-Elemente auf der Seite haben denselben zugänglichen Namen, meist dasselbe `title`-Attribut. Screenreader können alle Frames einer Seite auflisten und direkt zu einem davon springen. Lauten mehrere Einträge in dieser Liste gleich, zum Beispiel dreimal „Eingebetteter Inhalt“, muss man jeden Frame betreten, um herauszufinden, was er enthält.

Der Name eines Frames ist wie ein Schild an einer Tür. Er hilft nur, wenn die Schilder an verschiedenen Türen verschieden sind. Die Prüfung vergleicht die Namen und meldet exakte Doppelungen. Ob zwei unterschiedliche Namen trotzdem zu vage sind, um sie auseinanderzuhalten, etwa „Video“ und „Videoplayer“, kann sie nicht erkennen; das muss ein Mensch beurteilen.

Laden zwei Frames tatsächlich denselben Inhalt, kann derselbe Name richtig sein. Fragen Sie sich in diesem Fall, ob beide Frames überhaupt auf der Seite sein müssen.

## Wen es betrifft

- Screenreader-Nutzer, die eine Liste der Frames durchsuchen oder von Frame zu Frame springen.
- Nutzer der Sprachsteuerung, die den Namen eines Frames sagen, um den Fokus dorthin zu bewegen.
- Menschen mit kognitiven Beeinträchtigungen, denen klare, unterscheidbare Beschriftungen für jeden Bereich einer Seite helfen.

## So beheben Sie das

1. Suchen Sie die Frames mit gleichem Namen und stellen Sie fest, was jeder davon tatsächlich enthält.
2. Formulieren Sie jeden `title` so, dass er genau diesen Frame beschreibt: „Karte unseres Büros in Berlin“ und „Karte unseres Büros in München“ statt zweimal „Karte“.
3. Halten Sie die Titel kurz und stellen Sie das unterscheidende Wort möglichst weit nach vorn, damit der Unterschied schnell zu hören ist.
4. Werden die Frames aus einer Vorlage erzeugt, übergeben Sie der Vorlage das jeweilige Thema statt eines festen Textes.
5. Ist zusätzlich `aria-label` oder `aria-labelledby` vorhanden, beachten Sie, dass dies `title` überschreibt; machen Sie auch diesen Namen eindeutig.

## Beispiele

```html incorrect
<iframe src="https://video.example/v/123" title="Video"></iframe>
<iframe src="https://video.example/v/456" title="Video"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Video: Ihr Konto einrichten"></iframe>
<iframe src="https://video.example/v/456" title="Video: Ihr Team einladen"></iframe>
```
