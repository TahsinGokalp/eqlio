---
title: Geben Sie jedem anklickbaren Bereich einer Imagemap eine Textalternative
criteria: 2.4.4, 4.1.2
---

## Was das bedeutet

Eine Imagemap teilt ein Bild in mehrere anklickbare Bereiche auf. Jeder Bereich wird durch ein `<area>`-Element mit `href` festgelegt. Mindestens einer dieser Bereiche hat keinen Text, den assistierende Technik als Namen verwenden kann: Ihm fehlt das `alt`-Attribut oder das `alt` ist leer, und es gibt auch kein `aria-label` oder `aria-labelledby`, das die Lücke füllt.

Jedes `<area>` verhält sich wie ein Link. Ohne Namen liest ein Screenreader unter Umständen den Dateinamen oder die URL vor oder sagt nur „Link“. Die Nutzerin oder der Nutzer kann dann nicht erkennen, wohin der Link führt. Das `alt` des übergeordneten `<img>` benennt die Bereiche nicht; jeder Bereich braucht einen eigenen Namen.

Die Prüfung findet Bereiche ganz ohne Namen. Ob der Text, den Sie geschrieben haben, wirklich zum beschriebenen Bereich passt, kann sie nicht beurteilen. Vergleichen Sie die Textalternativen deshalb selbst mit dem Bild.

## Wen es betrifft

- Screenreader- und Braillezeilen-Nutzende, die jeden Bereich als Link hören und anhand seines Namens auswählen.
- Menschen, die Sprachsteuerung verwenden und einen sichtbaren oder gesprochenen Namen brauchen, um den richtigen Bereich zu aktivieren.
- Menschen, die mit ausgeschalteten Bildern surfen und anstelle des Bildes womöglich nur den Linktext sehen.

## So beheben Sie das

1. Suchen Sie jedes `<area>` mit `href` innerhalb der `<map>`.
2. Geben Sie jedem Bereich ein `alt`, das sagt, wohin der Link führt oder was er tut, etwa den Namen des Bereichs oder der Seite, die sich öffnet.
3. Machen Sie jeden Namen so eindeutig, dass sich die Bereiche auch ohne Zusammenhang in einer Liste unterscheiden lassen.
4. Behalten Sie auch das `alt` am `<img>` bei; es sollte das Bild als Ganzes beschreiben, zum Beispiel „Plan der Abteilungen im Geschäft“.
5. Wenn die Bereiche einfache Formen haben, ersetzen Sie die Imagemap gegebenenfalls durch normale Links, die über dem Bild liegen, oder durch eine einfache Linkliste daneben. Das lässt sich oft leichter gestalten und funktioniert besser auf kleinen Bildschirmen.
6. Ein `<area>` ohne `href` ist kein Link und wird von dieser Regel nicht geprüft.

## Beispiele

```html incorrect
<img src="/images/floor-plan.png" alt="Grundriss des Geschäfts" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="">
</map>
```

```html correct
<img src="/images/floor-plan.png" alt="Grundriss des Geschäfts" usemap="#plan">
<map name="plan">
  <area shape="rect" coords="0,0,200,150" href="/departments/garden" alt="Gartenabteilung">
  <area shape="rect" coords="200,0,400,150" href="/departments/kitchen" alt="Küchenabteilung">
</map>
```
