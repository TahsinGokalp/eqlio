---
title: Bedienelemente mindestens 44 × 44 CSS-Pixel groß machen
criteria: 2.5.5
---

## Was das bedeutet

Stufe AAA verlangt Klick- und Touch-Ziele von mindestens 44 × 44 CSS-Pixeln. Anders als das Kriterium der Stufe AA (24 × 24 Pixel) gibt es keine Ausnahme für Abstand: Ein kleines Bedienelement wird auch dann gemeldet, wenn um es herum Platz ist.

Die Prüfung misst jedes anklickbare Element der Seite im geladenen Zustand: Links, Schaltflächen, Formularfelder, Elemente mit einer Bedienelement-Rolle, einem Klick-Handler oder einem Tabindex sowie Elemente, die einen Zeiger-Cursor setzen. Links in einem Satz, deren Größe die Textzeile vorgibt, meldet sie nicht. Zur Prüfung bleiben Formularfelder, die der Browser selbst zeichnet, Felder mit einer Beschriftung, die stattdessen angeklickt werden kann, und Elemente, die nur an ihrem Zeiger-Cursor als anklickbar zu erkennen sind. Ob ein anderes Bedienelement auf der Seite dasselbe in ausreichender Größe leistet oder ob eine Größe notwendig ist, muss ein Mensch entscheiden.

Dies ist ein Erfolgskriterium der Stufe AAA. WCAG empfiehlt nicht, AAA als allgemeine Vorgabe für ganze Websites zu verlangen, und Ergebnisse dieser Regel ändern die Bewertung nicht.

## Wen es betrifft

- Menschen mit Tremor, eingeschränkter Feinmotorik oder anderen motorischen Einschränkungen.
- Menschen, die einen Touchscreen, einen Kopfzeiger oder andere Zeigegeräte benutzen.
- Sehbehinderte Menschen, die vergrößern und einen Zeiger weniger genau benutzen.
- Alle, die ein Gerät unterwegs benutzen.

## So beheben Sie das

1. Machen Sie das Bedienelement mindestens 44 × 44 CSS-Pixel groß, mit `min-width`, `min-height` oder Innenabstand.
2. Wird ein kleines Symbol gebraucht, lassen Sie das Symbol klein, vergrößern Sie aber die anklickbare Fläche um es herum mit Innenabstand.
3. Kann ein kleines Bedienelement nicht wachsen, bieten Sie auf derselben Seite ein anderes Bedienelement an, das dasselbe tut und groß genug ist.

## Beispiele

```html incorrect
<button type="button" aria-label="Schließen" style="width: 24px; height: 24px; padding: 0">×</button>
```

```html correct
<button type="button" aria-label="Schließen" style="min-width: 44px; min-height: 44px">×</button>
```
