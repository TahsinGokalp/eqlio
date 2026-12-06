---
title: Heben Sie Text noch stärker vom Hintergrund ab
criteria: 1.4.6
---

## Was das bedeutet

Die Farbe dieses Textes und die Farbe dahinter liegen für Stufe AAA nicht weit genug auseinander. Stufe AA verlangt ein Kontrastverhältnis von mindestens 4,5:1 für normalen Text und 3:1 für großen Text; Stufe AAA verlangt mindestens 7:1 für normalen Text und 4,5:1 für großen Text. Groß bedeutet 24 CSS-Pixel oder mehr, bei fetter Schrift etwa 18,7 Pixel oder mehr.

Text, der AA erfüllt, aber nicht AAA, ist für viele Menschen lesbar, für Menschen mit geringerer Kontrastempfindlichkeit aber schwerer zu lesen, zum Beispiel für viele sehbehinderte Menschen.

Die automatische Prüfung berechnet das Verhältnis aus den berechneten Farben. Den Hintergrund kann sie nicht immer ermitteln: Text über Bildern, Verläufen, halbtransparenten Ebenen oder Pseudoelementen wird womöglich als „manuell prüfen“ gemeldet statt als bestanden oder nicht bestanden. Prüfen Sie diese Stellen mit einer Pipette nach Augenmaß. Deaktivierte Bedienelemente, Logos und rein dekorativer Text sind ausgenommen.

Dies ist ein Erfolgskriterium der Stufe AAA. WCAG empfiehlt nicht, AAA als allgemeine Vorgabe für ganze Websites zu verlangen, und Ergebnisse dieser Regel ändern die Bewertung nicht.

## Wen es betrifft

- Sehbehinderte Menschen, die starken Kontrast brauchen, um Buchstaben zu unterscheiden.
- Menschen mit Farbsehschwäche, für die manche Farbpaare ähnlicher aussehen als für andere.
- Ältere Menschen, deren Kontrastempfindlichkeit mit dem Alter oft nachlässt.
- Alle, die bei hellem Licht oder auf einem dunklen oder minderwertigen Bildschirm lesen.

## So beheben Sie das

1. Ermitteln Sie die Textfarbe und die tatsächliche Hintergrundfarbe dahinter, einschließlich aller Überlagerungen.
2. Dunkeln Sie den Text ab oder hellen Sie den Hintergrund auf (bei dunklen Designs umgekehrt), bis das Verhältnis 7:1 erreicht, bei großem Text 4,5:1.
3. Prüfen Sie jeden Zustand: Hover, Fokus, besuchte Links, Platzhalter und Fehlermeldungen zählen ebenfalls, wenn sie Text enthalten.
4. Legen Sie bei Text auf Bildern einen deckenden oder halbtransparenten Hintergrund hinter den Text.
5. Aktualisieren Sie die Farbvariablen Ihres Designsystems, damit die Korrektur überall gleichzeitig wirkt.

## Beispiele

```html incorrect
<p style="color: #767676; background: #ffffff;">Kostenlose Rücksendung innerhalb von 30 Tagen.</p>
```

```html correct
<p style="color: #4d4d4d; background: #ffffff;">Kostenlose Rücksendung innerhalb von 30 Tagen.</p>
```
