---
title: Geben Sie jedem Frame einen Namen, der seinen Inhalt beschreibt
criteria: 4.1.2
---

## Was das bedeutet

Ein `<iframe>` oder `<frame>` hat keinen zugänglichen Namen. Es fehlt ein `title`-Attribut oder es ist leer, und auch `aria-label` oder `aria-labelledby` sind nicht vorhanden. Erreicht ein Screenreader den Frame, kann er nur „Frame“ ansagen oder die Adresse der eingebetteten Seite vorlesen, was selten hilft.

Frames enthalten oft wichtige Inhalte: Videos, Karten, Zahlungsformulare, Chatfenster, Werbung. Ein Name lässt Menschen entscheiden, ob sie den Frame betreten oder überspringen, und hilft ihnen, ihn in einer Liste der Frames der Seite wiederzufinden.

Die Prüfung erkennt, ob ein Name vorhanden ist. Ob er aussagekräftig ist, erkennt sie nicht; ein `title` wie „iframe“ oder „frame1“ besteht die Prüfung, hilft aber niemandem. Die Namen sollte daher ein Mensch lesen.

## Wen es betrifft

- Screenreader-Nutzer, die den Namen des Frames hören, wenn sie ihn erreichen oder die Frames einer Seite auflisten.
- Nutzer der Sprachsteuerung, die einen Namen brauchen, den sie sagen können, um zum Frame zu wechseln.
- Nutzer einer Braillezeile, auf der ein Frame ohne Namen nur als bloße Rolle erscheint.

## So beheben Sie das

1. Fügen Sie jedem `<iframe>` und `<frame>` ein `title`-Attribut hinzu.
2. Beschreiben Sie in wenigen Worten, was der Frame enthält oder tut: „Karte mit unserem Standort“, „Formular für die Kartenzahlung“, „Video zur Produktvorstellung“.
3. Vermeiden Sie allgemeine Wörter wie „iframe“, „Einbettung“ oder „Inhalt“ ohne weitere Angabe.
4. Ist der Frame dekorativ oder rein technisch (zum Beispiel ein verborgener Tracking-Frame), verbergen Sie ihn mit `hidden` oder `display: none` für alle und geben Sie ihm keinen fokussierbaren Inhalt, statt ihn ohne Namen zu lassen.
5. Beschreibt bereits eine sichtbare Überschrift die Einbettung, können Sie mit `aria-labelledby` auf sie verweisen, statt den Text in `title` zu wiederholen.
6. Machen Sie den Namen eindeutig, wenn es mehrere Frames auf der Seite gibt.

## Beispiele

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Karte mit unserem Geschäft in der Hafenstraße"></iframe>
```
