---
title: Animationen anhalten, wenn weniger Bewegung gewünscht wird
criteria: 2.2.2, 2.3.3
---

## Was das bedeutet

Viele Menschen schalten im Betriebssystem oder im Browser die Einstellung für weniger Bewegung ein, weil bewegte Inhalte sie ablenken oder ihnen Übelkeit verursachen. Seiten können diese Einstellung mit dem Media Feature `prefers-reduced-motion` abfragen. Inhalte, die sich länger als fünf Sekunden von selbst bewegen, müssen sich anhalten, beenden oder ausblenden lassen, und Bewegung, die durch eine Interaktion ausgelöst wird, sollte sich abschalten lassen.

Diese Prüfung läuft nur, wenn im Projekt der Modus „Reduzierte Bewegung“ eingeschaltet ist. Beim Scan lädt ein echter Browser die Seite und schaltet dann `prefers-reduced-motion: reduce` ein, ohne sie neu zu laden. Die Prüfung meldet CSS-Animationen und Web Animations, die danach endlos oder noch länger als fünf Sekunden weiterlaufen. Außerdem beobachtet sie die Seite etwa 1,5 Sekunden lang und meldet Elemente, die sich in einem stillstehenden Elternelement weiter bewegen oder ein- und ausblenden, etwa einen Laufticker oder ein Karussell, das ein Skript bewegt.

Alle Ergebnisse bleiben zur Prüfung, keines wird als Fehler gemeldet. Eine Schaltfläche zum Anhalten oder Beenden erfüllt das Erfolgskriterium 2.2.2 auch dann, wenn die Seite die Einstellung nicht beachtet, und 2.3.3 ist ein Kriterium der Stufe AAA. Weil die Einstellung erst nach dem Laden eingeschaltet wird, gilt ein Skript, das sie nur beim Laden der Seite abfragt, als eines, das sie nicht beachtet. Videos prüfen die Medienprüfungen, nicht diese Regel.

## Wen es betrifft

- Menschen mit Gleichgewichtsstörungen, denen schwindlig oder übel wird, wenn Inhalte sich bewegen, zoomen oder gleiten.
- Menschen mit Aufmerksamkeits- oder Leseschwierigkeiten, die sich nicht auf den Text konzentrieren können, während sich daneben etwas bewegt.
- Menschen mit Migräne, bei denen Bewegung einen Anfall auslösen kann.

## So beheben Sie das

1. Setzen Sie Animationen, die nicht wesentlich sind, in `@media (prefers-reduced-motion: no-preference)`, oder schalten Sie sie in `@media (prefers-reduced-motion: reduce)` ab.
2. Fragen Sie in Skripten `matchMedia('(prefers-reduced-motion: reduce)')` ab, bevor Sie eine Bewegung starten, und reagieren Sie auf das Ereignis `change`, damit die Bewegung auch anhält, wenn die Einstellung später geändert wird.
3. Geben Sie Karussells, Lauftickern und anderen Inhalten, die sich länger als fünf Sekunden bewegen, eine sichtbare Schaltfläche zum Anhalten oder Beenden.
4. Schalten Sie die Einstellung für weniger Bewegung selbst ein und prüfen Sie, dass sich auf der Seite nichts weiter bewegt.

## Beispiele

```css incorrect
.ticker {
  animation: scroll 20s linear infinite;
}
```

```css correct
@media (prefers-reduced-motion: no-preference) {
  .ticker {
    animation: scroll 20s linear infinite;
  }
}
```

```js incorrect
setInterval(showNextSlide, 4000);
```

```js correct
const reduce = matchMedia('(prefers-reduced-motion: reduce)');
let timer;

function update() {
  clearInterval(timer);
  if (!reduce.matches) {
    timer = setInterval(showNextSlide, 4000);
  }
}

reduce.addEventListener('change', update);
update();
```
