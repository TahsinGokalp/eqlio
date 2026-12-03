---
title: Stellen Sie Untertitel für Videos bereit
criteria: 1.2.2
---

## Was das bedeutet

Ein `<video>`-Element hat kein `<track>`-Element mit `kind="captions"`. Enthält das Video Sprache oder wichtige Geräusche, können Menschen, die den Ton nicht hören, ihm nicht folgen.

Untertitel zeigen die gesprochenen Worte zeitgleich mit dem Video als Text und vermerken auch wichtige Geräusche wie Musik, Lachen oder eine Türklingel. Untertitel, die nur den Dialog übersetzen, sind nicht dasselbe, weil sie davon ausgehen, dass man die übrigen Geräusche hört.

## Wen es betrifft

- Gehörlose und schwerhörige Menschen.
- Menschen, die ohne Ton schauen, zum Beispiel in einer Bibliothek, in öffentlichen Verkehrsmitteln oder mit defektem Lautsprecher.
- Menschen, die die gesprochene Sprache nicht fließend beherrschen oder Lesen besser verstehen.
- Menschen mit bestimmten kognitiven Beeinträchtigungen oder Aufmerksamkeitsstörungen, denen es hilft, die Worte zu sehen und zu hören.

## So beheben Sie das

1. Erstellen Sie eine Untertiteldatei, meist im Format WebVTT, die alle Sprache, Sprecherwechsel und wichtigen Geräusche abdeckt.
2. Binden Sie sie mit `<track kind="captions" src="…" srclang="…" label="…">` in das Video ein. Fügen Sie `default` hinzu, wenn die Untertitel von Anfang an eingeschaltet sein sollen.
3. Gleichen Sie die Untertitel mit dem Ton ab: Automatisch erzeugte Untertitel enthalten oft Fehler und müssen überarbeitet werden.
4. Hat das Video keinen Ton oder keine bedeutsamen Geräusche, sind keine Untertitel nötig; kennzeichnen Sie es als stumm oder geben Sie an, dass es keinen Ton hat.
5. Ist das Video selbst eine Medienalternative zu Text, der bereits auf der Seite steht, und ist es klar als solche gekennzeichnet, sind keine Untertitel erforderlich.

Die Prüfung sucht nur nach einer Untertitelspur. Ob die Untertitel korrekt, vollständig und synchron sind, erkennt sie nicht, und fest ins Bild eingebrannte Untertitel sieht sie nicht. Diese muss ein Mensch prüfen.

## Beispiele

```html incorrect
<video controls src="/media/product-tour.mp4"></video>
```

```html correct
<video controls src="/media/product-tour.mp4">
  <track kind="captions" src="/media/product-tour.de.vtt" srclang="de" label="Deutsch" default>
</video>
```
