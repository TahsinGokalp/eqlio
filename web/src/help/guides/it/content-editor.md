---
title: L'accessibilità per chi gestisce i contenuti
summary: Intestazioni, alternative testuali, testo dei link, tabelle, linguaggio semplice e pubblicazione di documenti e video.
---

Un modello accessibile si può comunque riempire di contenuti che escludono le persone: un'immagine senza alternativa testuale, un link "clicca qui", una tabella costruita con gli spazi, un video senza sottotitoli. Chi redige i contenuti prende queste decisioni ogni giorno, di solito nell'editor di un sistema di gestione dei contenuti più che nel codice. Questa guida presenta ciò che va verificato prima di pubblicare. Gli esempi mostrano l'HTML prodotto dall'editor; nella maggior parte degli editor le stesse scelte sono pulsanti e campi. Ogni sezione rimanda alle regole che lo verificano e ai criteri di successo su cui si basano.

## Struttura la pagina con un titolo e delle intestazioni

Chi usa uno screen reader si orienta saltando da un'intestazione all'altra, come chi vede scorre la pagina con lo sguardo. Le intestazioni aiutano solo se sono vere intestazioni, non testo in grassetto, e se i loro livelli mostrano la struttura. Il titolo della pagina, mostrato nella scheda del browser, è la prima cosa che viene annunciata.

- Dai a ogni pagina un titolo univoco che inizi con ciò che è specifico della pagina: "Orari di apertura – Biblioteca civica".
- Usa un'intestazione di primo livello per l'argomento della pagina, poi intestazioni di secondo livello per le sue sezioni, senza saltare livelli.
- Scegli il livello di un'intestazione in base alla sua posizione nella struttura, non a quanto appare grande.

```html incorrect
<title>Pagina</title>
<p><b>Orari di apertura</b></p>
<h4>Festività</h4>
```

```html correct
<title>Orari di apertura – Biblioteca civica</title>
<h1>Orari di apertura</h1>
<h2>Festività</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Scrivi alternative testuali per le immagini

Un'alternativa testuale sostituisce l'immagine per chi non può vederla. Scrivi ciò che l'immagine dice al lettore in quel punto, in una frase o meno; la stessa foto può richiedere un testo diverso su pagine diverse. Un'immagine solo decorativa riceve un'alternativa vuota, così gli screen reader la saltano.

- Non iniziare con "Immagine di": gli screen reader dicono già che si tratta di un'immagine.
- Per un'immagine che è un link, indica dove porta il link.
- Per un grafico o un'infografica, dai un'alternativa breve e metti le informazioni complete nel testo o in una tabella accanto.
- Non inserire testo nelle immagini; se è inevitabile, ripetilo per intero nell'alternativa.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="I dodici membri del team di assistenza davanti alla nuova sede">
<img src="sales-chart.png" alt="Nel 2026 le vendite sono cresciute in ogni trimestre; i dati sono nella tabella qui sotto.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Fai in modo che il testo del link dica dove porta

Molte persone scorrono i link di una pagina come un elenco, senza il testo che li circonda. "Clicca qui", "Leggi di più" e gli indirizzi nudi suonano tutti uguali in quell'elenco. Il testo del link da solo, o insieme alla sua frase, deve dire dove porta il link.

- Metti dentro il link le parole che dicono qual è la destinazione.
- Indica formato e dimensione di un file da scaricare: "Relazione annuale (PDF, 2 MB)".
- Dai lo stesso testo ai link che portano alla stessa destinazione, e testi diversi ai link che portano a destinazioni diverse.

```html incorrect
<p>La nostra relazione annuale è pronta. <a href="/report.pdf">Clicca qui</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p>Scarica la <a href="/report.pdf">relazione annuale 2026 (PDF, 2 MB)</a>.</p>
<a href="https://example.com/a/b?id=4031">Modulo di richiesta della tessera della biblioteca</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Usa le tabelle per i dati, con celle di intestazione

Uno screen reader legge una tabella di dati cella per cella e annuncia l'intestazione di ogni colonna e riga, purché la tabella abbia vere celle di intestazione. Usa le tabelle solo per i dati, mai per affiancare del testo, e mantienile semplici.

- Marca come celle di intestazione la prima riga e, quando dà il nome alle righe, la prima colonna.
- Dai alla tabella una didascalia, o un'intestazione subito prima, che dica che cosa mostra.
- Evita celle unite e righe vuote usate come spaziatura; dividi una tabella complessa in più tabelle semplici.

```html incorrect
<table>
  <tr><td><b>Giorno</b></td><td><b>Orario</b></td></tr>
  <tr><td>Lunedì</td><td>9:00–17:00</td></tr>
</table>
```

```html correct
<table>
  <caption>Orari di apertura</caption>
  <tr><th scope="col">Giorno</th><th scope="col">Orario</th></tr>
  <tr><th scope="row">Lunedì</th><td>9:00–17:00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Scrivi in modo semplice e indica la lingua

Un testo chiaro aiuta tutti, e alcune persone più di altre: chi ha disabilità cognitive o dell'apprendimento, chi legge in una seconda lingua, chi ha fretta. Anche gli screen reader devono conoscere la lingua del testo per pronunciarlo correttamente.

- Metti per prime le informazioni più importanti; usa frasi brevi e parole di uso comune.
- Spiega abbreviazioni e termini tecnici la prima volta che li usi.
- Dividi i testi lunghi con intestazioni ed elenchi.
- Quando un passaggio è in una lingua diversa da quella della pagina, indicane la lingua; la maggior parte degli editor ha un'impostazione per farlo.

```html incorrect
<p>Le istanze devono essere presentate successivamente alla ricezione della documentazione prevista da parte dell'URP.</p>
<p>Unser Motto: Die Bibliothek gehört allen.</p>
```

```html correct
<p>Invia la domanda dopo che l'Ufficio relazioni con il pubblico ti ha mandato i moduli.</p>
<p>Il nostro motto: <span lang="de">Die Bibliothek gehört allen</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Pubblica documenti e video con cura

Un PDF o un video fa parte della pagina e richiede la stessa cura. Un PDF scansionato è solo l'immagine di un testo; un video senza sottotitoli esclude chiunque non possa sentirlo.

- Preferisci una pagina web a un documento. Quando pubblichi un PDF, esportalo come PDF con tag da un originale con intestazioni, titolo, lingua e alternative testuali.
- Dai a ogni video con parlato dei sottotitoli revisionati, non solo generati automaticamente, e all'audio una trascrizione.
- Descrivi nel video, o in un'audiodescrizione, ciò che viene mostrato e non detto.
- Non lasciare che audio o video partano da soli con il suono.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.it.vtt" srclang="it" label="Italiano">
</video>
<p><a href="welcome-transcript.html">Trascrizione del video di benvenuto</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
