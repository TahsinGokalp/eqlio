---
title: Machen Sie anklickbare Elemente mit der Tastatur erreichbar
criteria: 2.1.1
---

## Was das bedeutet

Alles, was sich mit der Maus erledigen lässt, muss auch mit der Tastatur möglich sein. Ein `<div>` oder `<span>`, das auf Klicks reagiert, sieht wie eine Schaltfläche aus, aber der Browser lässt den Tastaturfokus nicht dorthin; Tastaturnutzer können es daher nicht verwenden.

Die Prüfung meldet Elemente zur Überprüfung, die anklickbar wirken, weil sie einen Zeiger als Mauszeiger oder ein `onclick`-Attribut haben, aber keinen Tastaturfokus erhalten können und nichts enthalten, das ihn erhalten kann. Einen Fehler meldet sie nie: Ein Zeiger allein beweist nicht, dass das Element etwas tut, und dieselbe Aktion kann auf anderem Weg möglich sein.

Klick-Handler, die per Skript hinzugefügt werden, sind auf der Seite nicht zu erkennen; die Prüfung kann solche Elemente also übersehen. Probieren Sie die Seite mit der Tastatur aus, um sie zu finden.

## Wen es betrifft

- Tastaturnutzer, die das Bedienelement nicht erreichen oder auslösen können.
- Menschen, die Schaltersteuerungen oder andere tastaturähnliche Eingaben verwenden.
- Screenreader-Nutzer, denen nicht angesagt wird, dass das Element ein Bedienelement ist.
- Nutzer von Sprachsteuerung, die das Element womöglich nicht ansprechen können.

## So beheben Sie das

1. Verwenden Sie `<button>` für Aktionen und `<a href>` für Links. Sie können den Fokus erhalten und funktionieren ohne zusätzlichen Code mit Eingabe und Leertaste.
2. Wenn Sie ein eigenes Bedienelement bauen müssen, geben Sie ihm `tabindex="0"`, eine passende `role` (etwa `role="button"`) und eine Tastenbehandlung für Eingabe und Leertaste.
3. Geben Sie dem Bedienelement einen sichtbaren Fokusindikator und einen zugänglichen Namen.
4. Entfernen Sie den Zeiger als Mauszeiger von Elementen, die beim Klicken nichts tun.

## Beispiele

```html incorrect
<div class="add-to-cart" onclick="addToCart()">In den Warenkorb</div>
```

```html correct
<button type="button" class="add-to-cart" onclick="addToCart()">In den Warenkorb</button>
```
