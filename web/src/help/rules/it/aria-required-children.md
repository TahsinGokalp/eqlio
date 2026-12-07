---
title: Inserisci il giusto tipo di voci nei widget composti e negli elenchi
criteria: 1.3.1
---

## Cosa significa

Un elemento ha un `role` che prevede determinati ruoli figli, ma il suo contenuto non corrisponde. Alcuni ruoli hanno senso solo come contenitori di voci specifiche: una `list` contiene elementi `listitem`, una `listbox` contiene elementi `option`, una `tablist` contiene elementi `tab`, un `menu` contiene voci di menu, un `tree` contiene elementi `treeitem`, e una `table` o una `grid` contengono righe. Qui il contenitore non ha le voci previste, oppure contiene direttamente elementi con altri ruoli.

La tecnologia assistiva usa questa struttura per dire quante voci ci sono, quale è selezionata e come spostarsi tra di esse. Quando la struttura è rotta, uno screen reader può annunciare "elenco, 0 voci", non trovare affatto le opzioni, oppure il comportamento da tastiera che gli utenti si aspettano può non funzionare.

La verifica esamina i ruoli nel markup. Non può dire se le voci aggiunte in seguito da uno script riempiranno correttamente il contenitore, quindi prova il widget in ogni stato.

## Chi ne risente

- Gli utenti di screen reader, che perdono il numero delle voci, la loro posizione e le informazioni sulla selezione.
- Gli utenti di display braille, per lo stesso motivo.
- Gli utenti che usano la tastiera con una tecnologia assistiva che si basa sulla struttura per spostarsi tra le voci.

## Come correggere

1. Verifica quali ruoli figli richiede il ruolo del contenitore e assegna quel ruolo a ogni voce, come `role="option"` all'interno di una `listbox`.
2. Rimuovi qualsiasi elemento tra il contenitore e le sue voci che aggiunge un proprio ruolo. Un caso frequente è un `<li>` all'interno di `role="tablist"`: il `<li>` mantiene il suo ruolo di elemento dell'elenco, quindi contrassegnalo con `role="none"` o ristruttura il markup.
3. Sposta intestazioni, pulsanti e altri contenuti estranei fuori dal contenitore.
4. Se il contenitore è vuoto di proposito mentre il contenuto si carica, valuta di aggiungere `aria-busy="true"` e di riempirlo prima di mostrarlo.
5. Se l'elemento non si comporta davvero come quel widget, rimuovi il ruolo e usa invece semplice HTML.

## Esempi

```html incorrect
<div role="listbox" tabindex="0" aria-label="Taglia">
  <div>Piccola</div>
  <div>Media</div>
</div>
```

```html correct
<div role="listbox" tabindex="0" aria-label="Taglia">
  <div role="option" aria-selected="true">Piccola</div>
  <div role="option" aria-selected="false">Media</div>
</div>
```

```html incorrect
<ul role="tablist">
  <li><button role="tab" aria-selected="true">Panoramica</button></li>
</ul>
```

```html correct
<ul role="tablist">
  <li role="none"><button role="tab" aria-selected="true">Panoramica</button></li>
</ul>
```
