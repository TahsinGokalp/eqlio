---
title: Geben Sie jeder Zusammenfassung eines aufklappbaren Abschnitts sichtbaren Text
criteria: 4.1.2
---

## Was das bedeutet

Ein `<summary>`-Element, die anklickbare Überschrift eines `<details>`-Abschnitts, hat keinen Text, den assistierende Technik lesen kann. Es enthält vielleicht nur ein Symbol, ein Bild ohne Textalternative oder gar nichts.

Das `<summary>` wirkt wie eine Schaltfläche, die den Abschnitt öffnet und schließt. Ohne Namen sagt ein Screenreader ein aufklappbares Bedienelement an, kann aber nicht sagen, was es öffnet; der Nutzer muss also jeden Abschnitt öffnen, um herauszufinden, was darin steht.

## Wen es betrifft

- Screenreader-Nutzer, die ein Bedienelement ohne Namen hören.
- Nutzer der Sprachsteuerung, die nichts sagen können, um das Bedienelement zu betätigen.
- Sehende Nutzer, wenn sie nur ein unerklärtes Symbol sehen.

## So beheben Sie das

1. Schreiben Sie kurzen, sichtbaren Text in das `<summary>`, der sagt, was der Abschnitt enthält, etwa „Versandkosten“.
2. Enthält das `<summary>` ein Bild, geben Sie dem Bild eine Textalternative, zum Beispiel ein `alt` am `<img>`.
3. Ist ein Symbol neben dem Text nur Dekoration, verbergen Sie es mit `aria-hidden="true"`.
4. Nur wenn sichtbarer Text nicht möglich ist, fügen Sie dem `<summary>` ein `aria-label` hinzu; sichtbarer Text ist für alle klarer.
5. Sorgen Sie dafür, dass sich die Zusammenfassungen auf der Seite unterscheiden, damit man die Abschnitte auseinanderhalten kann.

Die Prüfung erkennt, ob das `<summary>` einen Namen hat. Ob dieser Name den verborgenen Inhalt beschreibt, muss ein Mensch beurteilen.

## Beispiele

```html incorrect
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg></summary>
  <p>Bestellungen über 50 Euro versenden wir kostenlos.</p>
</details>
```

```html correct
<details>
  <summary><svg aria-hidden="true" width="16" height="16"><use href="#icon-info"></use></svg> Versandkosten</summary>
  <p>Bestellungen über 50 Euro versenden wir kostenlos.</p>
</details>
```
