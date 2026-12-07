---
title: Non riprodurre audio automaticamente senza un modo per fermarlo
criteria: 1.4.2
---

## Che cosa significa

Un elemento `<video>` o `<audio>` ha l'attributo `autoplay` e, all'apertura della pagina, riproduce audio per più di tre secondi, senza un controllo sull'elemento per metterlo in pausa o abbassare il volume.

Un audio che parte da solo si sovrappone a tutto ciò che l'utente sta ascoltando. Per chi usa uno screen reader può coprire proprio la voce di cui ha bisogno per trovare il controllo che lo fermerebbe.

## Chi ne è colpito

- Chi usa uno screen reader, la cui sintesi vocale viene coperta dall'audio della pagina.
- Le persone con disabilità cognitive o dell'attenzione, che si distraggono facilmente con suoni inattesi.
- Chi porta apparecchi acustici o è sensibile ai rumori.
- Chiunque si trovi in un luogo silenzioso, al lavoro o in uno spazio pubblico.

## Come correggere

1. Rimuovi `autoplay` e lascia che sia l'utente ad avviare la riproduzione.
2. Se il contenuto multimediale deve partire da solo, aggiungi l'attributo `muted`, così viene riprodotto senza audio finché l'utente non lo attiva.
3. Aggiungi l'attributo `controls`, oppure tuoi pulsanti di pausa e di volume con etichette chiare, posti prima del contenuto multimediale perché siano facili da trovare.
4. Se l'audio è breve, mantienilo sotto i tre secondi e non ripeterlo in ciclo.
5. Assicurati che il controllo fermi solo l'audio della pagina, non il volume dell'intero dispositivo.

La verifica guarda gli attributi dell'elemento e, dove può, la durata del contenuto multimediale. Non sempre può conoscere in anticipo la durata, né sapere se un controllo personalizzato altrove nella pagina ferma l'audio, quindi può chiederti di confermarlo a mano.

## Esempi

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
