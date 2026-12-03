---
title: Geben Sie jedem Bild eine Textalternative
criteria: 1.1.1
---

## Was das bedeutet

Ein `<img>`-Element hat keine Textalternative, die assistierende Technik lesen kann: Es hat kein `alt`-Attribut und auch kein `aria-label`, `aria-labelledby` oder `title`. Ohne Textalternative liest ein Screenreader den Dateinamen vor oder überspringt das Bild und hinterlässt eine Lücke, die der Nutzer nicht bemerkt.

Jedes Bild verlangt eine Entscheidung. Trägt es Informationen, sagt die Textalternative, welche Informationen das sind. Ist es nur Dekoration, teilt ein leeres `alt=""` der assistierenden Technik mit, dass sie es auslassen soll.

## Wen es betrifft

- Blinde und sehbehinderte Menschen, die einen Screenreader oder eine Braillezeile verwenden.
- Menschen, die mit abgeschalteten Bildern surfen oder eine langsame Verbindung haben, bei der Bilder nicht geladen werden.
- Nutzer der Sprachsteuerung, die einen Namen brauchen, den sie sagen können, wenn ein Bild ein Link oder eine Schaltfläche ist.

## So beheben Sie das

1. Fügen Sie jedem `<img>` ein `alt`-Attribut hinzu.
2. Beschreiben Sie bei einem informativen Bild mit einer kurzen Formulierung seinen Zweck, nicht sein Aussehen: „Firmenlogo“ hilft weniger als der Name der Firma.
3. Beschreiben Sie bei einem Bild in einem Link oder einer Schaltfläche ohne weiteren Text, wohin der Link führt oder was die Schaltfläche tut.
4. Verwenden Sie bei einem rein dekorativen Bild `alt=""` (ohne Leerzeichen zwischen den Anführungszeichen), oder verlagern Sie es ins CSS.
5. Beginnen Sie nicht mit „Bild von“ oder „Foto von“; Screenreader sagen bereits an, dass es sich um ein Bild handelt.
6. Braucht ein Diagramm oder eine Grafik mehr als einen Satz, halten Sie `alt` kurz und geben Sie die vollständige Beschreibung im Text daneben.

## Beispiele

```html incorrect
<img src="/images/logo.svg">
<a href="/cart"><img src="/icons/cart.svg"></a>
```

```html correct
<img src="/images/logo.svg" alt="Bäckerei Nordwind">
<a href="/cart"><img src="/icons/cart.svg" alt="Warenkorb"></a>
<img src="/images/divider.png" alt="">
```
