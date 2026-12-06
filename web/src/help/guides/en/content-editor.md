---
title: Accessibility for content editors
summary: Headings, text alternatives, link text, tables, plain language, and publishing documents and video.
---

An accessible template can still be filled with content that shuts people out: an image without a text alternative, a "click here" link, a table built from spaces, a video without captions. Editors decide these things every day, usually in the editor of a content management system rather than in code. This guide covers what to check before you publish. The examples show the HTML your editor produces; the same choices are buttons and fields in most editors. Each section links to the rules that check it and to the success criteria behind them.

## Structure the page with a title and headings

Screen reader users jump from heading to heading to find their way, the way sighted readers scan. Headings only help when they are real headings, not bold text, and when their levels show the structure. The page title, shown in the browser tab, is the first thing announced.

- Give every page a unique title that starts with what is specific to the page: "Opening hours – City Library".
- Use one first-level heading for the page's topic, then second-level headings for its sections, without skipping levels.
- Choose a heading level by its place in the structure, not by how large it looks.

```html incorrect
<title>Page</title>
<p><b>Opening hours</b></p>
<h4>Holidays</h4>
```

```html correct
<title>Opening hours – City Library</title>
<h1>Opening hours</h1>
<h2>Holidays</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Write text alternatives for images

A text alternative replaces the image for people who cannot see it. Write what the image tells the reader in this place, in a sentence or less; the same photo may need different text on different pages. An image that only decorates gets an empty alternative, so screen readers skip it.

- Do not start with "Image of"; screen readers already say that it is an image.
- For an image that is a link, say where the link goes.
- For a chart or infographic, give a short alternative and put the full information in the text or a table next to it.
- Do not put text in images; if you must, repeat all of it in the alternative.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="The twelve members of the support team in front of the new office">
<img src="sales-chart.png" alt="Sales rose every quarter in 2026; the figures are in the table below.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Make link text say where it goes

Many people go through the links of a page as a list, without the text around them. "Click here", "Read more" and bare addresses all sound the same in that list. The link text alone, or together with its sentence, must tell where the link leads.

- Put the words that say what the target is inside the link.
- Mention a download's format and size: "Annual report (PDF, 2 MB)".
- Give links to the same target the same text, and links to different targets different text.

```html incorrect
<p>Our annual report is ready. <a href="/report.pdf">Click here</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p>Download the <a href="/report.pdf">annual report 2026 (PDF, 2 MB)</a>.</p>
<a href="https://example.com/a/b?id=4031">Application form for a library card</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Use tables for data, with header cells

A screen reader reads a data table cell by cell and announces the header of each column and row, as long as the table has real header cells. Use tables for data only, never to place text side by side, and keep them simple.

- Mark the first row, and the first column where it names the rows, as header cells.
- Give the table a caption or a heading just before it that says what it shows.
- Avoid merged cells and empty rows used as spacing; split a complex table into several simple ones.

```html incorrect
<table>
  <tr><td><b>Day</b></td><td><b>Hours</b></td></tr>
  <tr><td>Monday</td><td>9:00–17:00</td></tr>
</table>
```

```html correct
<table>
  <caption>Opening hours</caption>
  <tr><th scope="col">Day</th><th scope="col">Hours</th></tr>
  <tr><th scope="row">Monday</th><td>9:00–17:00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Write plainly and mark the language

Clear text helps everyone, and many people more than most: people with cognitive or learning disabilities, people reading in a second language, people in a hurry. Screen readers also need to know the language of the text to pronounce it correctly.

- Put the most important information first; use short sentences and everyday words.
- Explain abbreviations and technical terms the first time you use them.
- Break long text up with headings and lists.
- When a passage is in another language than the page, mark its language; most editors have a setting for this.

```html incorrect
<p>Applications must be submitted subsequent to the receipt of the requisite documentation by the CSD.</p>
<p>Il nostro motto: la biblioteca è di tutti.</p>
```

```html correct
<p>Send your application after the Customer Service Desk has sent you the forms.</p>
<p>Our motto: <span lang="it">la biblioteca è di tutti</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Publish documents and video with care

A PDF or a video is part of the page, and it needs the same care. A scanned PDF is only a picture of text; a video without captions shuts out everyone who cannot hear it.

- Prefer a web page to a document. When you publish a PDF, export it from a source with headings, a title, a language and text alternatives, as a tagged PDF.
- Give every video with speech captions that are edited, not just automatically created, and a transcript for audio.
- Describe in the video, or in an audio description, what is shown and not said.
- Do not let audio or video start playing with sound on its own.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.en.vtt" srclang="en" label="English">
</video>
<p><a href="welcome-transcript.html">Transcript of the welcome video</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
