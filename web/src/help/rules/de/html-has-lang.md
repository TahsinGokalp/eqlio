---
title: Geben Sie die Sprache der Seite am html-Element an
criteria: 3.1.1
---

## Was das bedeutet

Das `<html>`-Element hat kein `lang`-Attribut, oder es ist leer. Ohne dieses Attribut müssen Browser und assistierende Technik raten, in welcher Sprache die Seite geschrieben ist. Screenreader greifen meist auf die Standardstimme des Nutzers zurück, sodass eine deutsche Seite unter Umständen mit englischen Ausspracheregeln vorgelesen wird und schwer oder gar nicht zu verstehen ist.

Die Spracheinstellung wirkt sich auch auf anderes aus: welche Wörterbücher für Silbentrennung und Rechtschreibprüfung gelten, wie Übersetzungswerkzeuge die Seite behandeln und welche Schriftzeichen für manche Schriftsysteme gewählt werden.

Die Prüfung stellt nur fest, dass ein `lang`-Wert vorhanden ist. Ob der Wert zur tatsächlichen Sprache des Textes passt, erkennt sie nicht; das sollte jemand bestätigen, der den Inhalt kennt.

## Wen es betrifft

- Screenreader-Nutzer, die die richtige Stimme und die richtigen Ausspracheregeln brauchen, um den Text zu verstehen.
- Menschen, die Sprachausgabe oder Vorlesefunktionen als Lesehilfe nutzen, darunter viele Menschen mit Legasthenie.
- Menschen, die auf automatische Übersetzung angewiesen sind, die besser funktioniert, wenn die Ausgangssprache bekannt ist.
- Nutzer einer Braillezeile, da die Braille-Übersetzungstabellen von der Sprache abhängen.

## So beheben Sie das

1. Fügen Sie dem `<html>`-Element ein `lang`-Attribut mit der Hauptsprache der Seite hinzu, etwa `lang="en"`, `lang="tr"` oder `lang="de"`.
2. Verwenden Sie ein gültiges Sprach-Tag. Ein Regionscode ist optional (`en-GB`, `pt-BR`); fügen Sie ihn nur hinzu, wenn die regionale Variante wichtig ist.
3. Setzen Sie den Wert auf einer mehrsprachigen Website pro Seite aus derselben Quelle, die auch die Sprache des Inhalts bestimmt, damit beides nie auseinanderläuft.
4. Fügen Sie Abschnitten in einer anderen Sprache innerhalb der Seite `lang` an dem Element hinzu, das sie umschließt, zum Beispiel `<blockquote lang="fr">`.
5. Stellen Sie sicher, dass Single-Page-Anwendungen das Attribut aktualisieren, wenn Nutzer die Sprache ohne Neuladen der Seite wechseln.

## Beispiele

```html incorrect
<!DOCTYPE html>
<html>
  <head><title>Öffnungszeiten</title></head>
  <body>...</body>
</html>
```

```html correct
<!DOCTYPE html>
<html lang="de">
  <head><title>Öffnungszeiten</title></head>
  <body>...</body>
</html>
```
