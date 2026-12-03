---
title: Geben Sie jeder Seite einen Titel
criteria: 2.4.2
---

## Was das bedeutet

Die Seite hat kein `<title>`-Element im `<head>`, oder der Titel ist leer. Der Seitentitel ist das Erste, was ein Screenreader beim Laden einer Seite ansagt, und er ist der Text, der auf Browser-Tabs, im Verlauf, in Lesezeichen und in Suchergebnissen erscheint.

Ohne ihn können Menschen nicht erkennen, auf welcher Seite sie gelandet sind, und geöffnete Tabs nicht auseinanderhalten. Browser zeigen dann ersatzweise die Adresse an, was selten hilft.

Die automatische Prüfung bestätigt, dass ein nicht leerer Titel vorhanden ist. Ob der Titel die Seite beschreibt, kann sie nicht beurteilen. Ein Titel wie „Unbenannt“, „Startseite“ auf jeder Seite oder überall derselbe Name der Website besteht die Prüfung, lässt die Nutzenden aber trotzdem raten. Prüfen Sie bei Single-Page-Anwendungen auch, ob sich der Titel ändert, wenn die Ansicht wechselt.

## Wen es betrifft

- Screenreader-Nutzende, die den Titel zuerst hören und damit bestätigen, wo sie sind.
- Menschen mit kognitiven Beeinträchtigungen oder Gedächtnisproblemen, die auf klare Titel angewiesen sind, um den Überblick über Tabs und Seiten zu behalten.
- Menschen mit vielen geöffneten Tabs, darunter Tastatur- und Bildschirmlupen-Nutzende, die anhand des Titels zwischen ihnen wechseln.

## So beheben Sie das

1. Fügen Sie auf jeder Seite ein `<title>`-Element im `<head>` hinzu.
2. Beschreiben Sie zuerst den Inhalt der Seite selbst, dann den Namen der Website: „Bestellverlauf – Bäckerei Northwind“.
3. Machen Sie jeden Titel innerhalb der Website eindeutig, damit sich Seiten im Verlauf und in Lesezeichen unterscheiden lassen.
4. Nehmen Sie wichtige Zustände auf, wo es hilft, etwa „Fehler: Kasse“ nach einem fehlgeschlagenen Absenden oder die Schrittnummer in einem mehrstufigen Formular.
5. Aktualisieren Sie in einer Single-Page-Anwendung `document.title` bei jedem Wechsel der Ansicht.
6. Halten Sie Titel knapp; Tabs und Suchergebnisse kürzen lange Titel.

## Beispiele

```html incorrect
<head>
  <meta charset="utf-8">
  <title></title>
</head>
```

```html correct
<head>
  <meta charset="utf-8">
  <title>Bestellverlauf – Bäckerei Northwind</title>
</head>
```
