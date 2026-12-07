---
title: Usa solo valori consentiti negli attributi ARIA
criteria: 4.1.2
---

## Cosa significa

Un attributo ARIA di questo elemento ha un valore che la specifica ARIA non consente. Ogni attributo ARIA si aspetta un certo tipo di valore: `true` o `false`, una parola da un elenco fisso, un numero, oppure l'`id` di un altro elemento. Quando il valore non è adatto, i browser possono ignorare l'attributo o ricorrere a un valore predefinito, così la tecnologia assistiva riceve informazioni sbagliate o mancanti.

Le cause tipiche sono un errore di battitura (`aria-expanded="ture"`), una parola dell'elenco sbagliato (`aria-live="on"`) o un riferimento a un `id` che non è presente nella pagina (`aria-controls="menu-1"` quando il menu ha un `id` diverso).

La verifica automatica può confrontare un valore con ciò che la specifica consente e cercare i valori `id` a cui si fa riferimento. Non può dire se un valore valido corrisponde a ciò che il controllo sta davvero facendo, come `aria-expanded="false"` su un menu aperto; provalo con la tecnologia assistiva.

## Chi ne risente

- Gli utenti di screen reader, che possono sentire lo stato sbagliato, come un menu chiuso indicato come espanso, o nessuno stato.
- Gli utenti di display braille e di altre tecnologie assistive che leggono le stesse proprietà.
- Gli utenti del controllo vocale, quando un riferimento non valido elimina il nome che pronuncerebbero.

## Come correggere

1. Confronta l'attributo segnalato con i valori consentiti per esso. Gli stati booleani accettano `true` o `false`; i token come `aria-live` accettano solo le parole elencate (`off`, `polite`, `assertive`).
2. Correggi ortografia e maiuscole. I valori si scrivono in minuscolo.
3. Per gli attributi che puntano ad altri elementi (`aria-labelledby`, `aria-describedby`, `aria-controls`, `aria-owns`), assicurati che ogni `id` elencato esista nella pagina. Separa più valori `id` con spazi, non con virgole.
4. Se il valore viene impostato da uno script, assicurati che lo script non scriva mai una stringa vuota, `undefined` o `null`.
5. Rimuovi del tutto un attributo ARIA invece di lasciarlo con un valore segnaposto.

## Esempi

```html incorrect
<button aria-expanded="yes" aria-controls="nav-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="on">3 articoli nel carrello</div>
```

```html correct
<button aria-expanded="true" aria-controls="main-menu">Menu</button>
<ul id="main-menu">...</ul>
<div aria-live="polite">3 articoli nel carrello</div>
```
