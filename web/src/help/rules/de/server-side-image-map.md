---
title: Ersetzen Sie serverseitige Imagemaps durch echte Links
criteria: 2.1.1
---

## Was das bedeutet

Ein Bild hat innerhalb eines Links das Attribut `ismap`. Das ist eine serverseitige Imagemap: Klickt jemand auf das Bild, sendet der Browser die Klickkoordinaten an den Server, der dann entscheidet, wohin es geht.

Da das Ziel davon abhängt, wo der Mauszeiger landet, lassen sich die Bereiche des Bildes mit der Tastatur weder erreichen noch auswählen. Auch assistierende Technik kann die Bereiche nicht auflisten, weil die Seite nicht angibt, welche es gibt und wohin sie führen.

## Wen es betrifft

- Tastaturnutzer, die dem Link nur als Ganzes folgen können, ohne einen Bereich zu wählen.
- Screenreader-Nutzer, die nicht wissen, dass es die Bereiche gibt.
- Nutzer der Sprachsteuerung und von Schaltersteuerungen, die nicht auf eine genaue Position zeigen können.
- Menschen mit Tremor oder eingeschränkter Feinmotorik, denen es schwerfällt, kleine Klickflächen zu treffen.

## So beheben Sie das

1. Entfernen Sie das Attribut `ismap` und den Link, der darauf beruht.
2. Ersetzen Sie es durch eine clientseitige Imagemap: ein `<map>`-Element mit einem `<area>` pro Bereich, jeweils mit einem `href` und einem `alt`, das das Ziel nennt. Verbinden Sie sie über `usemap` mit dem Bild.
3. Noch besser: Bieten Sie die Auswahl als gewöhnliche Liste von Links neben dem Bild an, oder bauen Sie die Grafik aus einzelnen verlinkten Elementen auf. Das funktioniert auf jedem Gerät.
4. Geben Sie dem Bild selbst eine Textalternative, die beschreibt, was es zeigt.

Die Prüfung findet das Attribut `ismap`. Ob die neuen Links alle Ziele abdecken, die die alte Imagemap bot, prüft sie nicht; vergleichen Sie das von Hand.

## Beispiele

```html incorrect
<a href="/cgi-bin/regions">
  <img src="/images/region-map.png" alt="Vertriebsregionen" ismap>
</a>
```

```html correct
<img src="/images/region-map.png" alt="Vertriebsregionen" usemap="#regions">
<map name="regions">
  <area shape="rect" coords="0,0,150,120" href="/regions/north" alt="Region Nord">
  <area shape="rect" coords="0,120,150,240" href="/regions/south" alt="Region Süd">
</map>
```
