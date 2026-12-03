---
title: Setzen Sie kein Bedienelement in ein anderes Bedienelement
criteria: 4.1.2
---

## Was das bedeutet

Ein interaktives Element, etwa eine Schaltfläche, enthält ein anderes Element, das den Tastaturfokus erhalten kann, etwa einen Link, ein Formularfeld oder etwas mit `tabindex`. Manche Rollen, darunter `button`, `checkbox`, `tab`, `switch` und `img`, behandeln ihren Inhalt als reinen Text. Assistierende Technik liest sie als eine Einheit, sodass das innere Bedienelement vor ihr verborgen ist.

Die Folge ist ein Fokus-Stopp, den ein Screenreader ohne Namen oder mit einem verwirrenden Namen ansagt, oder ein Bedienelement, das sich gar nicht erreichen oder nutzen lässt. Ein Klick kann außerdem beide Bedienelemente gleichzeitig auslösen, sodass das Ergebnis schwer vorherzusagen ist.

## Wen es betrifft

- Screenreader-Nutzer, die ein Bedienelement ohne Namen oder das innere Bedienelement gar nicht hören.
- Tastaturnutzer, die auf zusätzliche oder unerwartete Tab-Stopps treffen.
- Nutzer der Sprachsteuerung, die das innere Bedienelement nicht über seinen Namen ansprechen können.
- Menschen, die Schaltersteuerungen verwenden und jeden Fokus-Stopp einzeln durchlaufen müssen.

## So beheben Sie das

1. Suchen Sie das äußere Bedienelement und das fokussierbare Element darin.
2. Verschieben Sie das innere Bedienelement nach außen, sodass beide nebeneinanderstehen, jedes mit eigenem Namen.
3. Soll der ganze Bereich als ein einziges Bedienelement wirken, behalten Sie nur eines und machen Sie das innere Element zu reinem Inhalt (ersetzen Sie zum Beispiel einen verschachtelten Link durch Text).
4. Muss das innere Element nur per Maus anklickbar sein, entfernen Sie seinen `tabindex` und verarbeiten Sie den Klick am äußeren Bedienelement.
5. Machen Sie bei einer Karte, die ein Link ist, aber auch Schaltflächen enthält, nur die Überschrift zum Link und stellen Sie die anderen Bedienelemente daneben.

Die Prüfung findet Verschachtelungen im Markup. Welches der beiden Bedienelemente das Design wirklich braucht, muss trotzdem ein Mensch entscheiden.

## Beispiele

```html incorrect
<button type="button">
  Bericht herunterladen
  <a href="/help/reports">Was ist das?</a>
</button>
```

```html correct
<button type="button">Bericht herunterladen</button>
<a href="/help/reports">Was ist das?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  Ich akzeptiere die <a href="/terms">Nutzungsbedingungen</a>
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Ich akzeptiere die Nutzungsbedingungen</label>
<a href="/terms">Nutzungsbedingungen lesen</a>
```
