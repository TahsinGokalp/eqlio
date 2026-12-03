---
title: Verwenden Sie keine ARIA-Attribute, die für das Element verboten sind
criteria: 4.1.2
---

## Was das bedeutet

Ein Element verwendet ein ARIA-Attribut, das für seine Rolle ausdrücklich verboten ist. Am häufigsten ist das ein Name, `aria-label` oder `aria-labelledby`, an einem Element, das keinen haben darf. Dazu gehören einfache `<div>`- und `<span>`-Elemente ohne Rolle (ihre Rolle ist `generic`), Elemente mit `role="presentation"` oder `role="none"` sowie Rollen auf Textebene wie `paragraph`, `code`, `strong`, `emphasis`, `deletion`, `insertion`, `subscript`, `superscript` und `caption`.

Browser und Screenreader gehen mit diesen Attributen uneinheitlich um. Manche ignorieren die Beschriftung, sodass der Text die Nutzenden nie erreicht; andere lesen sie anstelle des Inhalts vor, sodass der sichtbare Text verloren geht. In beiden Fällen können Sie sich nicht darauf verlassen, was zu hören ist.

Die Prüfung findet das verbotene Attribut. Was damit gemeint war, kann sie nicht erkennen; Sie müssen also entscheiden, wie sich diese Information richtig ausdrücken lässt.

## Wen es betrifft

- Screenreader-Nutzende, denen je nach Software die Beschriftung oder der dadurch ersetzte Inhalt entgeht.
- Braillezeilen-Nutzende, die mit derselben Uneinheitlichkeit zu tun haben.
- Menschen, die Sprachsteuerung verwenden und sich nicht darauf verlassen können, das Element über die Beschriftung anzusteuern.

## So beheben Sie das

1. Fragen Sie sich, wozu die Beschriftung dienen sollte. Ergänzt sie Informationen, die Sehende aus einem Symbol oder Zeichen erhalten, setzen Sie diese Information als sichtbaren oder visuell verborgenen Text in das Element.
2. Ist das Element eigentlich ein Bild aus Text oder Zeichen, etwa eine Sternebewertung, geben Sie ihm `role="img"` und behalten Sie das `aria-label`.
3. Ist das Element eigentlich interaktiv, verwenden Sie ein richtiges Bedienelement wie `<button>`, das einen Namen haben darf.
4. Wiederholt die Beschriftung nur sichtbaren Text, entfernen Sie sie einfach.
5. Entfernen Sie bei `role="none"` oder `role="presentation"` die Rolle oder das Attribut; ein Element kann nicht zugleich aus der Semantik ausgeblendet und benannt sein.

## Beispiele

```html incorrect
<span aria-label="Bewertung: 4 von 5">★★★★☆</span>
<p aria-label="Wichtig">Die Zahlung ist am Ersten des Monats fällig.</p>
```

```html correct
<span role="img" aria-label="Bewertung: 4 von 5">★★★★☆</span>
<p><strong>Wichtig:</strong> Die Zahlung ist am Ersten des Monats fällig.</p>
```
