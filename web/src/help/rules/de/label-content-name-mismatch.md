---
title: Nehmen Sie die sichtbare Beschriftung in den zugänglichen Namen auf
criteria: 2.5.3
---

## Was das bedeutet

Ein Link, eine Schaltfläche oder ein anderes Bedienelement zeigt Text auf dem Bildschirm, aber sein zugänglicher Name enthält diesen Text nicht. Meist ersetzt ein `aria-label` oder `aria-labelledby` die sichtbaren Wörter durch etwas anderes. Zum Beispiel steht auf einer Schaltfläche „Senden“, sie hat aber `aria-label="Formular übermitteln"`.

Nutzer der Spracherkennung betätigen Bedienelemente, indem sie sagen, was sie sehen: „Klicke Senden“. Ist „Senden“ nicht Teil des Namens, schlägt der Befehl fehl, oder die Software muss auf langsamere Methoden wie nummerierte Einblendungen ausweichen. Auch Screenreader-Nutzer, die den Bildschirm sehen können, werden verwirrt, wenn sie etwas anderes hören, als angezeigt wird.

Die Prüfung vergleicht den sichtbaren Text mit dem zugänglichen Namen und meldet Fälle, in denen der sichtbare Text im Namen fehlt. Symbole, Abkürzungen oder Zeichen, die anders ausgesprochen werden, kann sie nicht immer richtig behandeln; Grenzfälle muss ein Mensch beurteilen.

## Wen es betrifft

- Menschen, die den Computer per Sprache steuern, oft wegen motorischer Einschränkungen oder einer Überlastungsverletzung.
- Screenreader-Nutzer mit Sehrest, die eine Beschriftung hören und eine andere sehen.
- Menschen mit kognitiven Beeinträchtigungen, die widersprüchliche Beschriftungen zusätzlich verwirren.

## So beheben Sie das

1. Lassen Sie den zugänglichen Namen wortgetreu mit dem sichtbaren Text beginnen. Aus „Senden“ kann „Senden an den Support“ werden, aber nicht „Übermitteln“.
2. Ist zusätzlicher Kontext nötig, fügen Sie ihn nach den sichtbaren Wörtern an oder stellen Sie ihn als visuell verborgenen Text daneben, statt den ganzen Namen zu überschreiben.
3. Entfernen Sie `aria-label`, wenn der sichtbare Text allein schon ein guter Name ist; das Element erhält seinen Namen dann aus seinem Inhalt.
4. Behalten Sie Wortreihenfolge und Schreibweise bei. Satzzeichen sowie Groß- und Kleinschreibung spielen kaum eine Rolle, geänderte Wörter aber schon.
5. Behandeln Sie Text, der nur aus einem Symbol oder Zeichen besteht, gesondert; die Regel gilt vor allem für echte Wörter auf dem Bildschirm.

## Beispiele

```html incorrect
<button aria-label="Formular übermitteln">Senden</button>
<a href="/news" aria-label="Neueste Meldungen">Weitere Neuigkeiten</a>
```

```html correct
<button>Senden</button>
<a href="/news" aria-label="Weitere Neuigkeiten zu Produktveröffentlichungen">Weitere Neuigkeiten</a>
```
