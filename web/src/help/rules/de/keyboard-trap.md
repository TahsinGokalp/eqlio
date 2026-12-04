---
title: Lassen Sie den Tastaturfokus jeden Teil der Seite verlassen
criteria: 2.1.2
---

## Was das bedeutet

Tastaturnutzer müssen den Fokus allein mit der Tastatur in einen Teil der Seite hinein- und wieder herausbewegen können. Eine Tastaturfalle ist eine Stelle, an der der Fokus hängen bleibt: Die Tabulatortaste führt immer wieder zum selben Element oder kreist in derselben Gruppe von Elementen, und keine Taste führt hinaus. Häufige Ursachen sind eingebettete Player, Editoren und schlecht gebaute Dialoge.

Während des Scans geht ein echter Browser mit der Tabulatortaste durch die Seite und versucht es mit Escape, wenn der Fokus nicht mehr weiterkommt. Die Prüfung meldet einen Fehler, wenn die Tabulatortaste den Fokus auf einem Element hält oder ihn in einem Teil der Seite ohne Schaltfläche oder Link kreisen lässt und Escape ihn nicht freigibt. Zur Überprüfung meldet sie den Teil, wenn der Fokus in einem Teil mit Schaltflächen oder Links kreist und Escape ihn nicht freigibt, denn eines dieser Elemente kann ihn schließen, wie die Schließen-Schaltfläche eines Dialogs.

Die Prüfung verwendet nur Tab und Escape. Ein Widget lässt sich womöglich auf einem anderen, beschriebenen Weg verlassen; ob dieser Weg für die Nutzer klar ist, muss ein Mensch entscheiden. Prüfen Sie die gemeldeten Teile mit der Tastatur.

## Wen es betrifft

- Tastaturnutzer, die den Rest der Seite nicht erreichen und die Seite neu laden oder aufgeben müssen.
- Screenreader-Nutzer, die sich mit der Tastatur durch die Seite bewegen.
- Menschen, die Schaltersteuerungen oder andere tastaturähnliche Eingaben verwenden.

## So beheben Sie das

1. Lassen Sie den Fokus mit Tab und Umschalt+Tab aus jedem Widget heraus, auch aus eingebetteten Playern und Texteditoren.
2. Braucht ein Widget die Tabulatortaste selbst, sagen Sie den Nutzern, bevor sie es betreten, wie sie es verlassen, und sorgen Sie dafür, dass dieser Weg funktioniert.
3. Dialoge, die den Fokus halten, solange sie offen sind, müssen sich mit Escape und mit einer sichtbaren Schließen-Schaltfläche schließen lassen.
4. Geben Sie den Fokus beim Schließen eines Dialogs an das Element zurück, das ihn geöffnet hat.
5. Gehen Sie mit Tab und Umschalt+Tab durch die ganze Seite und prüfen Sie, dass Sie immer weiterkommen.

## Beispiele

```html incorrect
<div class="editor" tabindex="0"
     onkeydown="if (event.key === 'Tab') event.preventDefault()">
  …
</div>
```

```html correct
<div role="dialog" aria-modal="true" aria-labelledby="dialog-title">
  <h2 id="dialog-title">Adresse bearbeiten</h2>
  …
  <button type="button" onclick="closeDialog()">Schließen</button>
</div>
<script>
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') closeDialog()
  })
</script>
```
