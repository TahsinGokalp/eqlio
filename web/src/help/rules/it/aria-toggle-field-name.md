---
title: Dai un nome a ogni interruttore, casella di controllo e pulsante di opzione personalizzato
criteria: 4.1.2
---

## Cosa significa

Un elemento costruito come controllo personalizzato attivo/disattivo non ha un nome accessibile. La verifica riguarda gli elementi con i ruoli `checkbox`, `switch`, `radio`, `menuitemcheckbox` e `menuitemradio`. La tecnologia assistiva può annunciare il tipo di controllo e se è attivo o disattivo, ma non che cosa attiva o disattiva.

Gli elementi nativi `<input type="checkbox">` e `<input type="radio">` ricevono il nome da un `<label>`. Un `<div>` o uno `<span>` con un ruolo ARIA non può usare `<label for>`, quindi il nome deve venire dal suo testo, da `aria-label` o da `aria-labelledby`. Quando manca tutto questo, l'utente sente qualcosa come "interruttore, disattivato" e nient'altro.

La verifica automatica trova i controlli senza alcun nome. Non può giudicare se un nome esistente descrive bene l'impostazione; deve leggerlo una persona.

## Chi ne risente

- Gli utenti di screen reader, che non sanno quale opzione stanno modificando.
- Gli utenti del controllo vocale, che non hanno un nome da pronunciare per azionare il controllo.
- Le persone con disabilità cognitive, che si basano su etichette chiare accanto alle impostazioni e traggono vantaggio dal fatto che l'etichetta visibile sia collegata al controllo.

## Come correggere

1. Quando puoi, usa un `<input type="checkbox">` o un `<input type="radio">` nativo con un `<label>`. Ottiene un nome, il supporto della tastiera e lo stato senza lavoro aggiuntivo.
2. Per un controllo personalizzato, inserisci il testo dell'etichetta all'interno dell'elemento, oppure collega con `aria-labelledby` l'`id` dell'etichetta visibile accanto a esso.
3. Usa `aria-label` solo quando non c'è un testo visibile a cui fare riferimento, e mantieni la stessa formulazione che vedono gli utenti vedenti.
4. Per un gruppo di pulsanti di opzione, dai un nome a ogni opzione e anche al gruppo, per esempio con `role="radiogroup"` e `aria-labelledby` che punta alla domanda.
5. Controlla che il nome descriva l'impostazione ("Notifiche via email"), non lo stato ("Attivo"); lo stato viene da `aria-checked`.

## Esempi

```html incorrect
<span>Modalità scura</span>
<div role="switch" aria-checked="false" tabindex="0"></div>
```

```html correct
<span id="dark-label">Modalità scura</span>
<div role="switch" aria-checked="false" tabindex="0" aria-labelledby="dark-label"></div>
```

```html incorrect
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg></li>
```

```html correct
<li role="menuitemcheckbox" aria-checked="true"><svg aria-hidden="true"></svg> Mostra griglia</li>
```
