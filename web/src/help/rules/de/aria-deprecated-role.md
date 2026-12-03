---
title: Ersetzen Sie veraltete ARIA-Rollen durch aktuelle
criteria: 4.1.2
---

## Was das bedeutet

Ein Element verwendet einen `role`-Wert, den die ARIA-Spezifikationen als veraltet gekennzeichnet haben. Veraltete Rollen werden aus Gründen der Abwärtskompatibilität noch aufgeführt, sollen aber nicht mehr verwendet werden. Browser und assistierende Technik stellen ihre Unterstützung womöglich ein oder haben sie nie richtig unterstützt. Beispiele sind `directory` sowie die Rollen für digitales Publizieren `doc-biblioentry` und `doc-endnote`.

Eine veraltete Rolle wird womöglich als etwas Unbestimmtes angesagt oder ganz verworfen, sodass das Element so behandelt wird, als hätte es keine Rolle. In beiden Fällen wird die beabsichtigte Struktur, etwa eine Liste von Einträgen, nicht zuverlässig vermittelt.

Die Prüfung erkennt Rollen, die in den ihr bekannten Spezifikationen veraltet sind. Eine Rolle kann in einer späteren Version veraltet sein; ein Blick in die aktuelle Spezifikation lohnt sich daher, wenn Sie neue Komponenten bauen.

## Wen es betrifft

- Screenreader-Nutzende, die womöglich nicht hören, dass eine Gruppe von Einträgen eine Liste ist oder wie viele Einträge sie hat.
- Braillezeilen-Nutzende, denen dieselben Strukturhinweise fehlen.
- Menschen, die nach Elementtyp navigieren, etwa von Liste zu Liste springen.

## So beheben Sie das

1. Verwenden Sie statt `role="directory"` eine einfache Liste: ein `<ul>` oder `<ol>` mit `<li>`-Einträgen, oder `role="list"` und `role="listitem"`, wenn Sie keine nativen Elemente verwenden können.
2. Entfernen Sie bei `doc-endnote`-Einträgen die Rolle von jeder Anmerkung und setzen Sie die Anmerkungen als Listenelemente in eine Liste innerhalb des Containers mit `role="doc-endnotes"`.
3. Gehen Sie bei `doc-biblioentry`-Einträgen genauso vor, innerhalb eines Containers mit `role="doc-bibliography"`: Listenelemente in einer Liste.
4. Wurde eine Rolle nur als Ansatzpunkt für Gestaltung oder Skripte hinzugefügt, verwenden Sie stattdessen eine Klasse oder ein Datenattribut.
5. Prüfen Sie das Ergebnis mit einem Screenreader, um sicherzugehen, dass die Liste und die Anzahl ihrer Einträge angesagt werden.

## Beispiele

```html incorrect
<ul role="directory">
  <li><a href="#intro">Einleitung</a></li>
  <li><a href="#setup">Einrichtung</a></li>
</ul>
```

```html correct
<ul>
  <li><a href="#intro">Einleitung</a></li>
  <li><a href="#setup">Einrichtung</a></li>
</ul>
```

```html incorrect
<section role="doc-endnotes">
  <div role="doc-endnote" id="note1">Umfragedaten aus dem Jahr 2024.</div>
</section>
```

```html correct
<section role="doc-endnotes">
  <ol>
    <li id="note1">Umfragedaten aus dem Jahr 2024.</li>
  </ol>
</section>
```
