---
title: Geben Sie jedem Tab einen zugänglichen Namen
criteria: 4.1.2
---

## Was das bedeutet

Ein Element mit `role="tab"` hat keinen zugänglichen Namen. Mit einem Tab wechselt man zwischen den Bereichen einer Registerkartengruppe. Hat er keinen Namen, sagt ein Screenreader nur „Tab, 2 von 4“, und die Nutzenden müssen raten, was jeder Tab öffnet.

Das passiert meist, wenn ein Tab nur ein Symbol zeigt, wenn sein Text vor assistierender Technik verborgen ist oder wenn `aria-labelledby` auf eine `id` verweist, die es auf der Seite nicht gibt.

Die automatische Prüfung erkennt, dass ein Name fehlt. Ob ein gefundener Name klar ist, kann sie nicht beurteilen. Prüfen Sie daher, ob der Name jedes Tabs zur Überschrift oder zum Inhalt des zugehörigen Bereichs passt.

## Wen es betrifft

- Screenreader-Nutzende, die jeden Tab ohne Beschriftung angesagt bekommen und die Bereiche nicht auseinanderhalten können.
- Menschen, die Sprachsteuerung verwenden und einen sichtbaren Namen brauchen, den sie aussprechen können, um den Tab zu wechseln.
- Braillezeilen-Nutzende, die dieselbe leere Ansage in Textform erhalten.

## So beheben Sie das

1. Setzen Sie sichtbaren Text in jedes Element mit `role="tab"`. Das ist die einfachste und robusteste Lösung und hilft auch Sehenden.
2. Zeigt ein Tab nur ein Symbol, fügen Sie ein `aria-label` mit einem kurzen Namen hinzu oder setzen Sie visuell verborgenen Text in den Tab. Kennzeichnen Sie das Symbol selbst mit `aria-hidden="true"`, damit es nicht doppelt vorgelesen wird.
3. Wenn Sie `aria-labelledby` verwenden, stellen Sie sicher, dass jede darin genannte `id` existiert und Text enthält.
4. Halten Sie die Namen der Tabs kurz und unterscheidbar. Zwei Tabs namens „Details“ in derselben Gruppe sind so verwirrend wie gar keine Namen.
5. Achten Sie darauf, dass sichtbarer Text und zugänglicher Name übereinstimmen oder der Name zumindest mit den sichtbaren Wörtern beginnt, damit Menschen mit Sprachsteuerung sagen können, was sie sehen.
6. Prüfen Sie bei der Gelegenheit auch den Rest des Tab-Musters: Die Tabs stehen in einem Element mit `role="tablist"`, und jeder Tab verweist mit `aria-controls` auf seinen Bereich.

## Beispiele

```html incorrect
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2" aria-labelledby="missing-id"></button>
</div>
```

```html correct
<div role="tablist">
  <button role="tab" aria-selected="true" aria-controls="p1" aria-label="Überblick"><svg aria-hidden="true"></svg></button>
  <button role="tab" aria-selected="false" aria-controls="p2">Einstellungen</button>
</div>
```
