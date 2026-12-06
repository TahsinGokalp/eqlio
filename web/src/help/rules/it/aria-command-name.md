---
title: Dai un nome a pulsanti, link e voci di menu personalizzati
criteria: 4.1.2
---

## Cosa significa

Un elemento con `role="button"`, `role="link"` o `role="menuitem"` non ha un nome accessibile. Si tratta di controlli personalizzati costruiti con elementi come `<div>` o `<span>`. Poiché non sono pulsanti o link nativi, ricevono un nome solo dal contenuto testuale, da `aria-label`, da `aria-labelledby` o da `title`, e qui nessuno di questi fornisce qualcosa di utilizzabile.

Una causa frequente è un controllo con la sola icona: il contenuto visibile è un SVG o un glifo di un font di icone, quindi non c'è alcun testo che la tecnologia assistiva possa leggere. Uno screen reader annuncia allora solo "pulsante" o "link", e l'utente deve indovinare cosa fa.

La verifica può trovare un controllo senza nome. Non può dire se un nome trovato è chiaro e corretto, quindi serve comunque il controllo di una persona.

## Chi ne risente

- Gli utenti di screen reader, che sentono il ruolo senza alcuna indicazione di cosa fa il controllo.
- Gli utenti del controllo vocale, che non possono attivare un controllo che non sanno nominare.
- Le persone che usano l'elenco di link e pulsanti del browser o della tecnologia assistiva per spostarsi nella pagina.

## Come correggere

1. Se possibile, sostituisci il controllo personalizzato con un `<button>` o un `<a href>` nativo. Offrono già il supporto della tastiera e il ruolo corretto, anche se hanno comunque bisogno di un nome.
2. Se il controllo ha un testo visibile, assicurati che sia vero testo nell'elemento e che non sia nascosto alla tecnologia assistiva.
3. Per un controllo con la sola icona, aggiungi un `aria-label` che dica cosa fa ("Chiudi", "Pagina successiva"), oppure aggiungi al suo interno un testo nascosto visivamente.
4. Se un'etichetta visibile esiste già altrove, collegala con `aria-labelledby`.
5. Contrassegna l'icona decorativa con `aria-hidden="true"`, così non aggiunge rumore.
6. Usa come nome l'azione o la destinazione, non una descrizione dell'icona: "Cerca", non "Lente d'ingrandimento".

## Esempi

```html incorrect
<div role="button" tabindex="0" class="close">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help"></span>
```

```html correct
<div role="button" tabindex="0" class="close" aria-label="Chiudi">
  <svg aria-hidden="true" focusable="false" width="16" height="16"></svg>
</div>
<span role="link" tabindex="0" data-href="/help">Aiuto</span>
```
