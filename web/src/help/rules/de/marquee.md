---
title: Ersetzen Sie Lauftext durch statischen Inhalt
criteria: 2.2.2
---

## Was das bedeutet

Die Seite verwendet ein `<marquee>`-Element. Es lässt Text oder Bilder von selbst über den Bildschirm laufen und bietet keine eingebaute Möglichkeit, die Bewegung anzuhalten, zu beenden oder auszublenden. Das Element ist in HTML veraltet, und Browser behandeln es uneinheitlich.

Bewegte Inhalte sind schwer zu lesen und schwer zu ignorieren. Text, der ständig weiterläuft, verpassen langsam Lesende unter Umständen ganz, und die Bewegung zieht die Aufmerksamkeit vom Rest der Seite ab. Inhalte, die sich länger als fünf Sekunden neben anderen Inhalten bewegen, brauchen eine Möglichkeit, sie anzuhalten, zu beenden oder auszublenden, und `<marquee>` hat keine.

Die Prüfung findet das Element selbst. Andere bewegte Inhalte wie CSS-Animationen oder per Skript erzeugte Laufbänder erkennt sie nicht; diese muss ein Mensch anhand derselben Anforderung prüfen.

## Wen es betrifft

- Menschen mit Aufmerksamkeitsstörungen oder kognitiven Beeinträchtigungen, denen es schwerfällt, sich auf den Rest der Seite zu konzentrieren, solange sich etwas bewegt.
- Menschen mit Sehbehinderung oder Leseschwierigkeiten, auch Legasthenie, die bewegten Text nicht schnell genug lesen können.
- Nutzer einer Bildschirmlupe, die nur einen Teil des Bildschirms sehen und bewegten Text verlieren, sobald er aus dem Blickfeld läuft.
- Menschen mit Gleichgewichtsstörungen, denen Bewegung Beschwerden bereiten kann.

## So beheben Sie das

1. Entfernen Sie das `<marquee>`-Element und zeigen Sie seinen Inhalt als normalen, statischen Text.
2. Handelt es sich um Neuigkeiten oder Ankündigungen, zeigen Sie sie als kurze Liste, oder zeigen Sie jeweils einen Eintrag und lassen Sie Nutzer mit Schaltflächen zwischen den Einträgen wechseln.
3. Muss die Bewegung bleiben, setzen Sie sie mit CSS oder Skript um und bieten Sie ein sichtbares Bedienelement zum Anhalten oder Beenden, das mit der Tastatur funktioniert.
4. Berücksichtigen Sie die Media-Query `prefers-reduced-motion` und schalten Sie die Animation für Menschen ab, die weniger Bewegung wünschen.
5. Stellen Sie sicher, dass die vollständige Nachricht verfügbar ist, ohne dass man warten muss, bis sie vorbeigelaufen ist.

## Beispiele

```html incorrect
<marquee>Unsere Büros sind am Montag wegen Wartungsarbeiten geschlossen.</marquee>
```

```html correct
<p class="notice">Unsere Büros sind am Montag wegen Wartungsarbeiten geschlossen.</p>
```
