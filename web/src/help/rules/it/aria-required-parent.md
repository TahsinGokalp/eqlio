---
title: Inserisci le voci dei widget nel contenitore a cui appartengono
criteria: 1.3.1
---

## Cosa significa

Un elemento ha un `role` che ha senso solo all'interno di un determinato tipo di contenitore, ma non si trova in uno di essi. Per esempio, un `tab` deve trovarsi in una `tablist`, un `option` in una `listbox` o in un `group` al suo interno, un `listitem` in una `list`, un `menuitem` in un `menu` o in una `menubar`, un `treeitem` in un `tree`, e una `row` in una `table`, `grid`, `treegrid` o `rowgroup`.

La voce e il suo contenitore funzionano come un'unità. La tecnologia assistiva usa il contenitore per comunicare quante voci ci sono, in che posizione si trova quella corrente nell'insieme e quali tasti permettono di spostarsi tra di esse. Una voce isolata può essere annunciata senza quel contesto, con il ruolo sbagliato, o non come un elemento interattivo.

La verifica cerca il contenitore richiesto tra gli antenati della voce. Non può dire se il widget nel suo insieme si comporta come promettono i suoi ruoli, quindi servono comunque prove con la tastiera e con uno screen reader.

## Chi ne risente

- Gli utenti di screen reader, che perdono indicazioni di posizione come "scheda 2 di 4" e possono non riconoscere le voci come parti di un unico controllo.
- Gli utenti di display braille, per lo stesso motivo.
- Gli utenti della tastiera, quando il comportamento atteso dei tasti freccia dipende dal contenitore.

## Come correggere

1. Racchiudi le voci in un elemento con il ruolo di contenitore richiesto, come `role="tablist"` attorno a un insieme di schede.
2. Controlla se ci sono elementi intermedi che aggiungono un proprio ruolo, come un `<ul>` o un `<li>`, e rimuovi il ruolo o impostali su `role="none"`, così la relazione non si interrompe.
3. Se le voci sono generate in un componente separato dal loro contenitore, assicurati che il markup finale le annidi comunque correttamente.
4. Se l'elemento non fa davvero parte di un widget di questo tipo, rimuovi il suo ruolo e usa invece semplice HTML.
5. Dai un nome al contenitore, per esempio con `aria-label`, quando nella pagina c'è più di un widget simile.

## Esempi

```html incorrect
<div class="tabs">
  <button role="tab" aria-selected="true">Panoramica</button>
  <button role="tab" aria-selected="false">Recensioni</button>
</div>
```

```html correct
<div class="tabs" role="tablist" aria-label="Dettagli del prodotto">
  <button role="tab" aria-selected="true">Panoramica</button>
  <button role="tab" aria-selected="false">Recensioni</button>
</div>
```
