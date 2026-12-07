---
title: L'accessibilità per chi sviluppa
summary: HTML semantico, uso della tastiera, quando fare a meno di ARIA, moduli e gestione del focus.
---

La maggior parte delle barriere nasce nel codice, e la maggior parte si può evitare nel codice. Il browser dà già agli elementi nativi un ruolo, un nome, un comportamento da tastiera e il focus; il lavoro consiste soprattutto nel non toglierli. Questa guida presenta le abitudini che prevengono i problemi che Eqlio trova più spesso. Ogni sezione rimanda alle regole che li verificano e ai criteri di successo su cui si basano.

## Parti dall'elemento che fa già il lavoro

Un `<button>` si raggiunge con Tab, si attiva con Invio e Spazio e viene annunciato come pulsante. Un `<div>` con un gestore del clic non fa nulla di tutto questo finché non lo si ricostruisce a mano, e la versione ricostruita di solito è incompleta. Usa `<a href>` per andare da qualche parte e `<button>` per fare qualcosa. Marca gli elenchi come elenchi, le intestazioni come intestazioni e le aree della pagina con `<header>`, `<nav>`, `<main>` e `<footer>`.

- Dai a ogni pulsante e a ogni link un nome nel suo testo, oppure in `aria-label` quando mostra solo un'icona.
- Non inserire un elemento interattivo dentro un altro, come un pulsante dentro un link.
- Tieni `<li>` dentro `<ul>` o `<ol>`, e `<dt>` e `<dd>` dentro `<dl>`.

```html incorrect
<div class="btn" onclick="save()">Salva</div>
<a href="/cart"><button>Carrello</button></a>
```

```html correct
<button type="button" onclick="save()">Salva</button>
<a href="/cart">Carrello</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Rendi tutto utilizzabile da tastiera

Tutto ciò che si fa con il mouse deve funzionare anche da tastiera, in un ordine logico e senza restare bloccati. I controlli nativi lo fanno già da soli. I widget personalizzati hanno bisogno di `tabindex="0"` per essere raggiunti, di gestori per Invio, Spazio e i tasti freccia dove il modello li prevede, e di un modo per uscirne con Esc o Tab.

- Non usare un `tabindex` positivo: rompe l'ordine della pagina.
- Un'area scorrevole senza contenuto che può ricevere il focus ha bisogno di `tabindex="0"`, perché la tastiera possa scorrerla.
- Prova di persona: metti da parte il mouse e percorri la pagina con Tab, Maiusc+Tab, Invio, Spazio ed Esc.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menu</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menu</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Registro attività">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## Usa ARIA solo dove l'HTML non basta

ARIA cambia ciò che la tecnologia assistiva annuncia; non aggiunge comportamenti. Un ruolo o uno stato sbagliato è peggio di nessuno, perché promette qualcosa che l'elemento non fa. La prima regola di ARIA è non usarla quando esiste un elemento o un attributo nativo.

- Non aggiungere un ruolo che l'elemento ha già, come `role="button"` su un `<button>`.
- Usa solo ruoli, attributi e valori che esistono, e solo sugli elementi che li consentono.
- Non nascondere mai un elemento che può ricevere il focus con `aria-hidden="true"`: chi usa la tastiera lo raggiunge comunque, ma lo screen reader non dice nulla.
- Quando usi un ruolo, aggiungi tutto ciò che richiede, come `aria-checked` su `role="checkbox"`, e tieni aggiornati gli stati nello script.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Inviami gli aggiornamenti</div>
<a href="/help" aria-hidden="true">Aiuto</a>
```

```html correct
<label><input type="checkbox" name="updates"> Inviami gli aggiornamenti</label>
<a href="/help">Aiuto</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Dai un'etichetta a ogni campo del modulo

Un campo ha bisogno di un'etichetta visibile collegata a esso nel codice, così lo screen reader la annuncia e un clic sull'etichetta sposta il focus sul campo. Un segnaposto non è un'etichetta: scompare non appena si inizia a scrivere. Raggruppa i pulsanti di opzione e le caselle di controllo correlati in un `<fieldset>` con una `<legend>`.

- Collega l'etichetta con `<label for>` oppure racchiudendo il campo.
- Metti suggerimenti e messaggi di errore accanto al campo e collegali con `aria-describedby`; imposta `aria-invalid="true"` su un campo con un errore.
- Aggiungi `autocomplete` con un valore valido ai campi che riguardano l'utente, come `email` o `postal-code`.
- Spiega a parole che cosa è andato storto e come correggerlo; un bordo rosso da solo non basta.

```html incorrect
<input type="email" placeholder="E-mail">
<span class="error">Non valido</span>
```

```html correct
<label for="email">E-mail</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">Inserisci un indirizzo e-mail come nome@example.com.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Gestisci il focus quando la pagina cambia

Quando uno script cambia ciò che è sullo schermo, il focus della tastiera deve andare in un punto sensato. Altrimenti chi usa la tastiera o uno screen reader resta su un contenuto che non c'è più, oppure riparte dall'inizio della pagina.

- Quando si apre una finestra di dialogo, sposta il focus al suo interno, tienilo lì finché resta aperta e riportalo al controllo che l'ha aperta quando si chiude. L'elemento nativo `<dialog>` con `showModal()` fa gran parte di questo lavoro.
- Dopo un cambio di pagina lato client, sposta il focus sull'intestazione principale della nuova pagina o su `<main>`, e aggiorna il titolo del documento.
- Come primo elemento che può ricevere il focus, offri un link per saltare al contenuto principale.
- Non lasciare che intestazioni fisse, banner o pulsanti della chat coprano l'elemento con il focus.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">Eliminare il progetto?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Annulla</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
