---
title: Geben Sie jedem Link einen Text, der sein Ziel nennt
criteria: 2.4.4, 4.1.2
---

## Was das bedeutet

Ein Link hat keinen zugänglichen Namen. Er enthält vielleicht nur ein Bild ohne `alt`-Text, ein Icon-Font-Symbol oder SVG ohne Beschriftung, oder gar nichts. Ein Screenreader sagt dann „Link“ und eventuell die Adresse an, und der Nutzer kann nicht wissen, wohin der Link führt.

Links sind einer der wichtigsten Wege, sich auf einer Website zu bewegen. Screenreader-Nutzer rufen oft eine Liste aller Links einer Seite auf und wählen daraus einen aus; jeder Linkname muss daher verständlich sein, möglichst sogar ohne den umgebenden Zusammenhang.

Die Prüfung findet Links ganz ohne Namen. Ob ein Name wie „Hier klicken“ oder „Mehr“ klar genug ist, kann sie nicht beurteilen; solche Links bestehen die Prüfung, sollten aber von einem Menschen geprüft werden, besonders wenn mehrere Links auf der Seite denselben vagen Text haben.

## Wen es betrifft

- Screenreader-Nutzer, die beim Erreichen des Links nichts Brauchbares hören.
- Nutzer der Sprachsteuerung, die einen Namen brauchen, den sie sagen können, um dem Link zu folgen.
- Tastaturnutzer mit Sehbehinderung, die vergrößern und nur einen Teil des Zusammenhangs um einen Link sehen.
- Menschen mit kognitiven Beeinträchtigungen, denen ein Linktext hilft, der das Ziel klar nennt.

## So beheben Sie das

1. Schreiben Sie beschreibenden Text in das `<a>`-Element: „Jahresbericht 2024 herunterladen“ statt „Herunterladen“.
2. Geben Sie bei einem Bildlink dem `<img>` ein `alt`, das das Ziel oder die Aktion beschreibt.
3. Fügen Sie bei einem Symbol-Link visuell verborgenen Text in den Link oder ein `aria-label` am `<a>` ein, und verbergen Sie das Symbol selbst mit `aria-hidden="true"`.
4. Vermeiden Sie mehrere Links mit gleichem Text, die zu verschiedenen Zielen führen. Machen Sie jeden davon eindeutig, oder ergänzen Sie Kontext, der zum Namen gehört.
5. Entfernen Sie leere `<a>`-Elemente, die aus Vorlagen oder alten Sprungmarken übrig geblieben sind.
6. Stellen Sie sicher, dass der Link ein `href` hat; ein `<a>` ohne `href` ist gar kein Link.

## Beispiele

```html incorrect
<a href="/account"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png"></a>
```

```html correct
<a href="/account" aria-label="Ihr Konto"><svg class="icon-user" aria-hidden="true">...</svg></a>
<a href="/home"><img src="/logo.png" alt="Startseite der Stadtbibliothek am See"></a>
```
