---
title: Machen Sie den Inhalt von Frames per Tastatur erreichbar
criteria: 2.1.1
---

## Was das bedeutet

Ein `<iframe>` oder `<frame>` hat `tabindex="-1"`, aber das Dokument darin enthält Links, Schaltflächen, Formularfelder oder andere Elemente, die den Fokus erhalten können. Ein negativer `tabindex` nimmt den Frame aus der Tab-Reihenfolge, und in mehreren Browsern bedeutet das auch, dass die Tabulatortaste nie in das eingebettete Dokument wechselt. Alles Bedienbare darin lässt sich dann nur noch mit Maus oder Touch nutzen.

Oft wird `tabindex="-1"` gesetzt, damit eine Einbettung den Fokus nicht „an sich reißt“, oder weil man den Frame für dekorativ hält. Enthält der Frame aber etwas, das man bedienen kann, etwa einen Videoplayer, eine Karte, ein Zahlungsformular oder ein Chat-Widget, sperrt diese Annahme Tastaturnutzer aus.

Die Prüfung kann nur in Frames hineinsehen, deren Inhalt sie lesen darf. Ein Frame von einem anderen Ursprung wird unter Umständen übersprungen; Einbettungen von Drittanbietern sollte daher ein Mensch mit der Tabulatortaste durchgehen.

## Wen es betrifft

- Menschen, die nur die Tastatur verwenden, darunter viele mit motorischen Einschränkungen oder Tremor.
- Screenreader-Nutzer, die sich mit der Tastatur durch die Seite bewegen und die Bedienelemente im Frame unter Umständen nie hören.
- Menschen, die Schaltersteuerungen oder andere Eingabegeräte verwenden, die wie eine Tastatur arbeiten.
- Geübte Nutzer, die einfach lieber die Tastatur verwenden und einen Teil der Seite nicht mehr erreichen.

## So beheben Sie das

1. Entfernen Sie `tabindex="-1"` vom Frame, wenn sein Inhalt etwas Fokussierbares enthält. Frames gehören von selbst zur Tab-Reihenfolge; einen `tabindex` brauchen sie selten.
2. Soll der Frame wirklich für alle verborgen sein, verbergen Sie ihn vollständig mit dem Attribut `hidden` oder mit `display: none`, statt ihn nur aus der Tab-Reihenfolge zu nehmen.
3. Ist der eingebettete Inhalt rein dekorativ und hat keine Bedienelemente, stellen Sie sicher, dass auch das Dokument im Frame keine fokussierbaren Elemente enthält. Dann muss der Frame nicht übersprungen werden.
4. Gehen Sie nach der Änderung mit der Tabulatortaste durch die Seite und prüfen Sie, dass der Fokus in den Frame gelangt, sich in sinnvoller Reihenfolge durch seine Bedienelemente bewegt und wieder herauskommt.
5. Sehen Sie bei Einbettungen von Drittanbietern in deren Einstellungen nach; manche bieten eine Option, mit der ihre Bedienelemente per Tastatur erreichbar bleiben.

## Beispiele

```html incorrect
<iframe src="/embeds/booking-form.html"
        title="Tisch reservieren"
        tabindex="-1"></iframe>
```

```html correct
<iframe src="/embeds/booking-form.html"
        title="Tisch reservieren"></iframe>
```
