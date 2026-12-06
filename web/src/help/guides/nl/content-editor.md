---
title: Toegankelijkheid voor contentredacteuren
summary: Koppen, tekstalternatieven, linktekst, tabellen, begrijpelijke taal, en documenten en video publiceren.
---

Een toegankelijke template kan nog steeds worden gevuld met content die mensen buitensluit: een afbeelding zonder tekstalternatief, een link "klik hier", een tabel die met spaties is opgebouwd, een video zonder ondertitels. Redacteuren beslissen daar elke dag over, meestal in de editor van een contentmanagementsysteem en niet in code. Deze gids behandelt wat je controleert voordat je publiceert. De voorbeelden tonen de HTML die je editor maakt; in de meeste editors zijn dezelfde keuzes knoppen en velden. Elk gedeelte linkt naar de regels die het controleren en naar de succescriteria erachter.

## Geef de pagina structuur met een titel en koppen

Gebruikers van een schermlezer springen van kop naar kop om hun weg te vinden, zoals ziende lezers een pagina scannen. Koppen helpen alleen als het echte koppen zijn, geen vette tekst, en als hun niveaus de structuur laten zien. De paginatitel, die in het browsertabblad staat, wordt als eerste gemeld.

- Geef elke pagina een unieke titel die begint met wat specifiek is voor die pagina: "Openingstijden – Stadsbibliotheek".
- Gebruik één kop van het eerste niveau voor het onderwerp van de pagina, en daarna koppen van het tweede niveau voor de onderdelen, zonder niveaus over te slaan.
- Kies een kopniveau op basis van de plek in de structuur, niet op basis van hoe groot het eruitziet.

```html incorrect
<title>Pagina</title>
<p><b>Openingstijden</b></p>
<h4>Feestdagen</h4>
```

```html correct
<title>Openingstijden – Stadsbibliotheek</title>
<h1>Openingstijden</h1>
<h2>Feestdagen</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Schrijf tekstalternatieven voor afbeeldingen

Een tekstalternatief vervangt de afbeelding voor mensen die haar niet kunnen zien. Schrijf in een zin of minder wat de afbeelding de lezer op deze plek vertelt; dezelfde foto kan op verschillende pagina's een andere tekst nodig hebben. Een afbeelding die alleen versiert, krijgt een leeg alternatief, zodat schermlezers haar overslaan.

- Begin niet met "Afbeelding van"; schermlezers zeggen al dat het een afbeelding is.
- Zeg bij een afbeelding die een link is waar de link heen gaat.
- Geef bij een grafiek of infographic een kort alternatief en zet de volledige informatie in de tekst of in een tabel ernaast.
- Zet geen tekst in afbeeldingen; moet het toch, herhaal dan alle tekst in het alternatief.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="De twaalf leden van het supportteam voor het nieuwe kantoor">
<img src="sales-chart.png" alt="De verkoop steeg in 2026 elk kwartaal; de cijfers staan in de tabel hieronder.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Laat linktekst zeggen waar de link heen gaat

Veel mensen gaan de links van een pagina als lijst langs, zonder de tekst eromheen. "Klik hier", "Lees meer" en kale adressen klinken in die lijst allemaal hetzelfde. De linktekst alleen, of samen met de zin waarin hij staat, moet vertellen waar de link heen leidt.

- Zet de woorden die zeggen wat het doel is in de link.
- Noem het formaat en de grootte van een download: "Jaarverslag (pdf, 2 MB)".
- Geef links naar hetzelfde doel dezelfde tekst, en links naar verschillende doelen verschillende tekst.

```html incorrect
<p>Ons jaarverslag is klaar. <a href="/report.pdf">Klik hier</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p>Download het <a href="/report.pdf">jaarverslag 2026 (pdf, 2 MB)</a>.</p>
<a href="https://example.com/a/b?id=4031">Aanvraagformulier voor een bibliotheekpas</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Gebruik tabellen voor gegevens, met kopcellen

Een schermlezer leest een datatabel cel voor cel en meldt de kop van elke kolom en rij, zolang de tabel echte kopcellen heeft. Gebruik tabellen alleen voor gegevens, nooit om tekst naast elkaar te zetten, en houd ze eenvoudig.

- Markeer de eerste rij, en de eerste kolom als die de rijen benoemt, als kopcellen.
- Geef de tabel een tabelbijschrift of een kop er vlak voor die zegt wat ze toont.
- Vermijd samengevoegde cellen en lege rijen als tussenruimte; splits een complexe tabel op in meerdere eenvoudige.

```html incorrect
<table>
  <tr><td><b>Dag</b></td><td><b>Tijden</b></td></tr>
  <tr><td>Maandag</td><td>9.00–17.00</td></tr>
</table>
```

```html correct
<table>
  <caption>Openingstijden</caption>
  <tr><th scope="col">Dag</th><th scope="col">Tijden</th></tr>
  <tr><th scope="row">Maandag</th><td>9.00–17.00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Schrijf begrijpelijk en geef de taal aan

Duidelijke tekst helpt iedereen, en sommige mensen meer dan anderen: mensen met een cognitieve beperking of leerbeperking, mensen die in een tweede taal lezen, mensen met haast. Schermlezers moeten ook de taal van de tekst kennen om die goed uit te spreken.

- Zet de belangrijkste informatie voorop; gebruik korte zinnen en alledaagse woorden.
- Leg afkortingen en vaktermen uit de eerste keer dat je ze gebruikt.
- Deel lange tekst op met koppen en lijsten.
- Is een passage in een andere taal dan de pagina, geef dan de taal aan; de meeste editors hebben daar een instelling voor.

```html incorrect
<p>Aanvragen dienen te worden ingediend na ontvangst van de vereiste documentatie door de KCB.</p>
<p>Il nostro motto: la biblioteca è di tutti.</p>
```

```html correct
<p>Stuur je aanvraag op nadat de klantenservicebalie je de formulieren heeft gestuurd.</p>
<p>Ons motto: <span lang="it">la biblioteca è di tutti</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Publiceer documenten en video zorgvuldig

Een pdf of een video is deel van de pagina en verdient dezelfde zorg. Een gescande pdf is alleen een afbeelding van tekst; een video zonder ondertitels sluit iedereen buiten die het geluid niet kan horen.

- Kies liever een webpagina dan een document. Publiceer je een pdf, exporteer die dan als getagde pdf uit een bron met koppen, een titel, een taal en tekstalternatieven.
- Geef elke video met spraak ondertitels die zijn nagekeken, niet alleen automatisch gemaakt, en geef een transcript bij audio.
- Beschrijf in de video, of in een audiodescriptie, wat er wordt getoond maar niet gezegd.
- Laat audio of video niet vanzelf met geluid beginnen.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.nl.vtt" srclang="nl" label="Nederlands">
</video>
<p><a href="welcome-transcript.html">Transcript van de welkomstvideo</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
