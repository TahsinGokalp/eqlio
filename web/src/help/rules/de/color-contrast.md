---
title: Heben Sie Text deutlich vom Hintergrund ab
criteria: 1.4.3
---

## Was das bedeutet

Die Farbe dieses Textes und die Farbe dahinter liegen zu nah beieinander. WCAG misst den Unterschied als Kontrastverhältnis, von 1:1 (kein Unterschied) bis 21:1 (Schwarz auf Weiß). Normaler Text braucht mindestens 4,5:1. Großer Text braucht mindestens 3:1; groß bedeutet 24 CSS-Pixel oder mehr, bei fetter Schrift etwa 18,7 Pixel oder mehr.

Text unterhalb dieser Werte ist für viele Menschen schwer oder gar nicht lesbar, besonders auf einem Smartphone im Sonnenlicht oder auf einem schlechten Bildschirm.

Die automatische Prüfung berechnet das Verhältnis aus den berechneten Farben. Den Hintergrund kann sie nicht immer ermitteln: Text über Bildern, Verläufen, halbtransparenten Ebenen oder Pseudoelementen wird womöglich als „manuell prüfen“ gemeldet statt eindeutig als bestanden oder nicht bestanden. Prüfen Sie diese Stellen mit einer Pipette nach Augenmaß. Deaktivierte Bedienelemente, Logos und rein dekorativer Text sind ausgenommen.

## Wen es betrifft

- Sehbehinderte Menschen, die starken Kontrast brauchen, um Buchstaben zu unterscheiden.
- Menschen mit Farbsehschwäche, für die manche Farbpaare viel ähnlicher aussehen als für andere.
- Ältere Menschen, deren Kontrastempfindlichkeit mit dem Alter oft nachlässt.
- Alle, die bei hellem Licht oder auf einem dunklen oder minderwertigen Bildschirm lesen.

## So beheben Sie das

1. Ermitteln Sie die Textfarbe und die tatsächliche Hintergrundfarbe dahinter, einschließlich aller Überlagerungen.
2. Dunkeln Sie den Text ab oder hellen Sie den Hintergrund auf (bei dunklen Designs umgekehrt), bis das Verhältnis 4,5:1 erreicht, bei großem Text 3:1.
3. Prüfen Sie jeden Zustand: Hover, Fokus, besuchte Links, Platzhalter und Fehlermeldungen zählen alle, wenn sie Text enthalten.
4. Legen Sie bei Text auf Bildern einen deckenden oder halbtransparenten Hintergrund hinter den Text, statt sich auf eine zufällig dunkle Stelle im Foto zu verlassen.
5. Aktualisieren Sie die Farb-Tokens in Ihrem Designsystem, damit die Korrektur überall gleichzeitig wirkt.
6. Zielen Sie etwas über das Minimum; Rundung und Kantenglättung können dünne Schriften heller wirken lassen, als die Zahlen vermuten lassen.

## Beispiele

```html incorrect
<p style="color: #999999; background: #ffffff;">Kostenlose Rücksendung innerhalb von 30 Tagen.</p>
<button style="color: #ffffff; background: #7fb2f0;">Weiter</button>
```

```html correct
<p style="color: #595959; background: #ffffff;">Kostenlose Rücksendung innerhalb von 30 Tagen.</p>
<button style="color: #ffffff; background: #1f5fae;">Weiter</button>
```
