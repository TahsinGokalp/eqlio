---
title: Spielen Sie Ton nicht automatisch ab, ohne dass man ihn stoppen kann
criteria: 1.4.2
---

## Was das bedeutet

Ein `<video>`- oder `<audio>`-Element hat das Attribut `autoplay` und spielt beim Öffnen der Seite länger als drei Sekunden Ton ab, und am Element gibt es kein Bedienelement, um ihn anzuhalten oder leiser zu stellen.

Ton, der von selbst startet, konkurriert mit allem anderen, was der Nutzer hört. Für Screenreader-Nutzer kann er genau die Sprachausgabe übertönen, die sie brauchen, um das Bedienelement zu finden, mit dem sie ihn stoppen könnten.

## Wen es betrifft

- Screenreader-Nutzer, deren Sprachausgabe vom Ton der Seite überdeckt wird.
- Menschen mit Aufmerksamkeitsstörungen oder kognitiven Beeinträchtigungen, die sich von unerwartetem Ton leicht ablenken lassen.
- Menschen mit Hörgeräten oder Geräuschempfindlichkeit.
- Alle, die sich an einem ruhigen Ort, bei der Arbeit oder in der Öffentlichkeit befinden.

## So beheben Sie das

1. Entfernen Sie `autoplay` und lassen Sie den Nutzer die Wiedergabe selbst starten.
2. Muss die Wiedergabe von selbst beginnen, fügen Sie das Attribut `muted` hinzu, sodass sie ohne Ton läuft, bis der Nutzer ihn einschaltet.
3. Fügen Sie das Attribut `controls` hinzu, oder eigene, klar beschriftete Schaltflächen für Pause und Lautstärke vor dem Medium, damit sie leicht zu finden sind.
4. Ist der Ton kurz, halten Sie ihn unter drei Sekunden und lassen Sie ihn nicht in Schleife laufen.
5. Stellen Sie sicher, dass das Bedienelement nur den Ton der Seite stoppt, nicht die Lautstärke des ganzen Geräts.

Die Prüfung betrachtet die Attribute des Elements und, wo möglich, die Länge des Mediums. Die Länge kann sie nicht immer im Voraus ermitteln, und ob ein eigenes Bedienelement an anderer Stelle der Seite den Ton stoppt, erkennt sie nicht immer; dann bittet sie Sie unter Umständen, das von Hand zu bestätigen.

## Beispiele

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
