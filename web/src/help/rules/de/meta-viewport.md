---
title: Lassen Sie das Zoomen der Seite zu
criteria: 1.4.4
---

## Was das bedeutet

Das `<meta name="viewport">`-Element der Seite hindert Menschen daran, die Seite zu vergrößern. Es setzt entweder `user-scalable=no` (oder `0`) oder setzt `maximum-scale` so niedrig, dass die Seite nicht auf die doppelte Größe vergrößert werden kann.

Auf Smartphones und Tablets ist das Zoomen mit zwei Fingern oft die einzige Möglichkeit, kleinen Text lesbar zu machen. Schaltet eine Seite es ab, haben Menschen, die größeren Text brauchen, keinen Weg dorthin. Manche mobilen Browser ignorieren diese Einstellungen inzwischen, viele Apps und eingebettete Browser beachten sie aber noch; die Seite sollte sich also nicht darauf verlassen.

## Wen es betrifft

- Menschen mit Sehbehinderung, die Text zum Lesen vergrößern.
- Ältere Menschen und alle, die auf einem kleinen Bildschirm bei schlechtem Licht lesen.
- Menschen mit Leseschwierigkeiten oder kognitiven Beeinträchtigungen, denen größerer Text leichter fällt.
- Menschen, die hineinzoomen, um kleine Details in Bildern, Karten oder Diagrammen zu sehen.

## So beheben Sie das

1. Entfernen Sie `user-scalable=no` bzw. `user-scalable=0` aus dem Attribut `content`.
2. Entfernen Sie `maximum-scale`, oder setzen Sie es auf mindestens `2` (ein Wert von `5` oder mehr ist besser, damit man weit über die doppelte Größe hinaus zoomen kann).
3. Behalten Sie `width=device-width, initial-scale=1` bei; das brauchen die meisten responsiven Seiten.
4. Prüfen Sie, ob das Layout beim Zoomen noch funktioniert: Text sollte neu umbrechen und weder abgeschnitten werden noch überlappen.
5. Wurde das Zoomen abgeschaltet, damit ein Layout nicht springt, etwa wenn ein Formularfeld den Fokus erhält, beheben Sie stattdessen die Ursache, zum Beispiel mit einer Schriftgröße von mindestens 16px für Formularfelder.

Die Prüfung liest nur die Viewport-Einstellungen. Ob die Seite bei 200 % Zoom noch gut funktioniert, erkennt sie nicht; testen Sie das selbst.

## Beispiele

```html incorrect
<meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no">
```

```html correct
<meta name="viewport" content="width=device-width, initial-scale=1">
```
