---
title: Non mettere un controllo dentro un altro controllo
criteria: 4.1.2
---

## Che cosa significa

Un elemento interattivo, come un pulsante, contiene un altro elemento che può ricevere il focus della tastiera, come un link, un campo del modulo o qualcosa con `tabindex`. Alcuni ruoli, tra cui `button`, `checkbox`, `tab`, `switch` e `img`, trattano il loro contenuto come testo semplice. La tecnologia assistiva li legge come un'unica cosa, quindi il controllo interno le resta nascosto.

Il risultato è una fermata del focus che lo screen reader annuncia senza nome o con un nome confuso, oppure un controllo che non si può raggiungere né usare. Un clic può anche attivare entrambi i controlli insieme, quindi l'esito è difficile da prevedere.

## Chi ne è colpito

- Chi usa uno screen reader, che può sentire un controllo senza nome o non sentire affatto il controllo interno.
- Chi usa la tastiera, che incontra fermate di tabulazione in più o inattese.
- Chi usa il controllo vocale, che non può indicare per nome il controllo interno.
- Chi usa un sensore (switch), che deve passare per ogni fermata del focus.

## Come correggere

1. Individua il controllo esterno e l'elemento al suo interno che può ricevere il focus.
2. Sposta fuori il controllo interno, così i due stanno uno accanto all'altro, ciascuno con il proprio nome.
3. Se l'intera area deve funzionare come un solo controllo, mantieni un solo controllo e trasforma l'elemento interno in contenuto semplice (per esempio, sostituisci un link annidato con del testo).
4. Se l'elemento interno deve essere solo cliccabile con il mouse, rimuovi il suo `tabindex` e gestisci il clic sul controllo esterno.
5. Per una scheda che è un link ma contiene anche dei pulsanti, rendi link solo l'intestazione e lascia gli altri controlli accanto a essa.

La verifica trova l'annidamento nel markup. Una persona deve comunque decidere quale dei due controlli serva davvero al design.

## Esempi

```html incorrect
<button type="button">
  Scarica il report
  <a href="/help/reports">Che cos'è?</a>
</button>
```

```html correct
<button type="button">Scarica il report</button>
<a href="/help/reports">Che cos'è?</a>
```

```html incorrect
<div role="checkbox" aria-checked="false" tabindex="0">
  Accetto i <a href="/terms">termini</a>
</div>
```

```html correct
<input type="checkbox" id="terms">
<label for="terms">Accetto i termini</label>
<a href="/terms">Leggi i termini</a>
```
