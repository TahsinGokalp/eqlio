# Audio versions of documents

An audio version lets people listen to a document. Eqlio takes the document's text apart into sections by its headings, a person checks and corrects them, and a listening page shows the whole text with a list of its sections and a player that reads it a sentence at a time, highlighting the sentence being read. The page can be opened in Eqlio, shared by link with people without an account, and downloaded as one HTML file that works on its own.

An audio version accompanies a document. It does not make the document itself accessible and does not replace tagging a PDF or publishing an accessible version; the interface and every listening page say so. The audio is a companion to the text, never its only form: the whole text is always on the page.

The project page links to **Audio versions**. People with the member role or above make, correct, share and delete versions and ask for server-made audio; viewers open the listening pages and read the text.

## Making a version

| Source | |
|---|---|
| PDF | A PDF with a text layer. A scanned PDF, whose pages are only images, is refused with that reason: it needs text recognition (OCR) first, or its text can be pasted. A PDF that needs a password to open is refused too. Pages that are images among pages with text are named after uploading: their content is missing from the version. |
| HTML | A page or a fragment, in UTF-8. `h1` to `h6` start sections; other block elements are paragraphs. Scripts, styles, navigation, headers, footers, asides and form controls are left out. The page's `lang` and `title` are taken when the form leaves them out. |
| Markdown | `#` headings and underlined headings start sections; emphasis, code marks, link addresses, images and list markers are taken out of the text. |
| Text | Pasted or uploaded plain text: one section of paragraphs separated by blank lines. Headings are added while checking. |

A PDF is told by its first bytes, other files by their extension (`.html`, `.htm`, `.md`, `.markdown`, `.txt`); a file without one of these is read as HTML when it starts with `<`, as text otherwise. The language is a BCP 47 tag (`tr`, `de-CH`); the interface offers its own languages and takes any other tag. Without a title, the document's own title, its first heading, the file name or its first sentence is used.

| Setting (`AudioVersions__…` in Compose) | Meaning | Default |
|---|---|---|
| `AudioVersions:MaxBytes` | The largest file, in bytes | 50 MB |
| `AudioVersions:MaxExportAudioBytes` | The most server-made audio a downloaded page may carry inside it | 200 MB |

A version has at most 500 sections and 1,000,000 characters; a project has at most 500 versions.

### How a PDF is read

The words of each page are put in reading order by their layout (blocks of lines, then the order of the blocks), and each run of lines of the same size and weight becomes a paragraph or a heading:

- The body text is the size most letters have. Short lines (up to three lines, 200 characters) at least 15% larger, or bold where the body is not, are headings; their sizes, largest first, give the heading levels.
- Running headers and footers are left out: text in the top or bottom tenth of a page that repeats, numbers aside, on at least 40% of the pages. Page numbers on their own ("3", "- 3 -", "Page 3 of 10", "Sayfa 3", "Seite 3 von 10") are left out wherever they are in those margins.
- A word broken with a hyphen at the end of a line is joined again, and a paragraph carried over to the next page stays one paragraph when it does not end with a full stop and the next page goes on in lower case.
- Typographic ligatures (ﬀ, ﬁ, ﬂ …) become their letters, which speech engines read correctly.

The structure tree of a tagged PDF is not read; headings are told by their look. Multi-column layouts, tables, footnotes and text boxes may come out in an order a person has to correct, which is why every version is checked before it is shared.

## Checking and correcting

Right after a version is made, its page asks for the text to be compared with the document. Each section has its heading (empty for the text before the first heading), its level and its text, with paragraphs separated by blank lines. Sections can be moved up and down, joined with the section above (its heading becomes a paragraph), removed, and added after any section. The focus stays on the control that was used, and what changed is announced to screen readers.

Ticking **I compared the text, its sections and their order with the document** confirms the version. Only a confirmed version can be shared by link; an unconfirmed one's listening page says that the text has not been checked. A change to the text or the language removes the server-made audio, which no longer matches.

## The listening page

The page has:

- the title, the note that the audio version accompanies the document, and the warning when it is not confirmed;
- the player: **Previous section**, **Previous sentence**, **Play** / **Pause**, **Next sentence**, **Next section**, the speed (0.5× to 2×) and, with the browser's voices, the voice among those of the document's language; a status line read by screen readers when playing starts, a section changes, playing pauses and the document ends;
- the list of sections as links: following one moves the focus to that section and reads on from there;
- the whole text, in the document's language (`lang`), with headings one level below the page's title.

Every control is a native button, select or link, used with the keyboard alone, with a visible focus. The sentence being read is highlighted (also in forced colours) and scrolled into view when it is off screen, without animation when reduced motion is asked for. On screens wide and tall enough, the player stays at the top while the text scrolls, and focused elements are kept clear of it; on small screens it scrolls with the text. Without JavaScript or speech synthesis the page says so and the text is all there. The page's texts are in the document's language when the interface has it, in English otherwise.

The page is one file with inline styles and one inline script, under a policy that allows that script by its hash and the audio files, and nothing else: it loads nothing from other sites and sends nothing anywhere. The tests check it with axe-core in every interface language, light and dark, at 320 CSS pixels and with the keyboard (`ListeningPageTests`).

## Voices

### The browser's voices (the default)

The listening page reads with the speech synthesis of the listener's browser, a sentence at a time. Nothing is made on the server and no text leaves the installation. The voice depends on the listener's device; many systems have English, Turkish and German voices, often as an optional download, and the page offers those of the document's language. When the device has none, the page says that another voice may read.

### Audio made on the server

When the installation has a speech engine, a member can have it make a version's audio: one sound file per heading and sentence, so that the page highlights what it plays. Before anything is sent, a dialog names the host the text goes to and how many characters and files there are. The document's text is sent only then, never on upload. The files are made one version at a time in the API; the page shows the progress and, when it is done, plays them in place of the browser's voices (falling back to them if a file cannot be played).

| Setting (`AudioVersions__Speech__…` in Compose) | Meaning |
|---|---|
| `AudioVersions:Speech:Engine` | `piper` or `openai`; empty (the default) for none |
| `AudioVersions:Speech:Url` | Piper: the server's address (`http://piper:5000`), to which `/synthesize` is added when it has no path. OpenAI-compatible: the API's base address (`https://api.openai.com/v1`), to which `/audio/speech` is added. |
| `AudioVersions:Speech:Voices:<language>` | The voice of a language (`Voices__tr`, `Voices__de`, `Voices__en-GB`): for Piper the voice's file name without `.onnx`. A language without one, and without `Voice`, gets no server-made audio. |
| `AudioVersions:Speech:Voice` | The voice for every other language |
| `AudioVersions:Speech:ApiKey` | OpenAI-compatible: the key sent as a bearer token |
| `AudioVersions:Speech:Model` | OpenAI-compatible: the model (required) |
| `AudioVersions:Speech:Format` | OpenAI-compatible: `mp3` (default), `opus` or `wav` |
| `AudioVersions:Speech:TimeoutSeconds` | How long one sentence may take; 60 by default |

The engine is not part of the images; it runs as its own service or is a service of a provider.

#### Piper on the installation

[Piper](https://github.com/OHF-Voice/piper1-gpl) (GPL-3.0-or-later) runs on the CPU and makes a sentence in a fraction of a second. Its HTTP server loads the voices in a directory; each voice is an `.onnx` file with its `.onnx.json`, downloaded from the [Piper voices](https://huggingface.co/rhasspy/piper-voices). A Compose service next to the API:

```yaml
services:
  piper:
    image: python:3.12-slim
    command: sh -c "pip install 'piper-tts[http]' && python -m piper_tts.http_server -m /voices/en_GB-alba-medium.onnx --data-dir /voices"
    volumes:
      - ./voices:/voices:ro
  api:
    environment:
      AudioVersions__Speech__Engine: piper
      AudioVersions__Speech__Url: http://piper:5000
      AudioVersions__Speech__Voices__en: en_GB-alba-medium
      AudioVersions__Speech__Voices__de: de_DE-thorsten-medium
```

Piper answers a voice it does not have with its default voice, so the names in `Voices` must match the files. Every voice has its own licence, that of the recordings it was trained on, given in its model card. Check it before use: for example, `de_DE-thorsten-medium` is CC0 and `en_GB-alba-medium` CC BY 4.0, but Piper's only Turkish voice, `tr_TR-dfki-medium`, was trained on recordings licensed CC BY-NC-SA 4.0, which do not allow commercial use. For Turkish, the browser's voices or an OpenAI-compatible service are the choices without that limit.

#### An OpenAI-compatible service

Any service with the `/audio/speech` endpoint of the OpenAI API: the provider itself, or a local server that offers the same endpoint. The text is sent to that service under its terms.

```yaml
      AudioVersions__Speech__Engine: openai
      AudioVersions__Speech__Url: https://api.openai.com/v1
      AudioVersions__Speech__ApiKey: ${SPEECH_API_KEY:?}
      AudioVersions__Speech__Model: gpt-4o-mini-tts
      AudioVersions__Speech__Voice: alloy
```

The key is read from the configuration only; it is never stored in the database or shown in the interface.

The engines that were considered, with their licences and languages, are in [decisions.md](decisions.md#speech-engines-considered).

## Sharing and exporting

**Share by link** makes a read-only link to a confirmed version's listening page, with the same lifetimes, passwords, list and revocation as [shared reports](reports.md#sharing-by-link) (`ReportSharing__Enabled` turns both off). The link opens the page and its server-made audio at `/shared/<secret>/audio/<n>`; behind a password, the audio plays for twelve hours after the password was given. A version changed back to unconfirmed shows nothing through its links until it is confirmed again, and deleting a version deletes its links.

**Download as HTML** gives the listening page as one file that works offline with the browser's voices. When the server made the audio, **Download with the audio** puts the sound files inside the page as `data:` addresses, up to `AudioVersions:MaxExportAudioBytes`; such a file can be large.

## Storage and deletion

The text and sections are kept in the database. The sound files are kept under `audio-versions/<project>/<version>/` in the storage directory, count in the project's storage under **Settings → Storage**, and are removed with their audio, their version or their project.

## API

| Method | Endpoint | |
|---|---|---|
| `GET` | `/api/projects/{id}/audio-versions` | The versions, the upload limit, the speech engine (its host and languages) and whether sharing is on |
| `POST` | `/api/projects/{id}/audio-versions` | A form with `file` and, if wanted, `language` and `title`; `409` with `scanned`, `encrypted`, `unreadable` or `noText` |
| `POST` | `/api/projects/{id}/audio-versions/text` | `{ text, format: text \| markdown \| html, language, title }` |
| `GET`, `PUT`, `DELETE` | `/api/projects/{id}/audio-versions/{versionId}` | The version with its sections; `PUT` takes `{ title, language, sections: [{ heading, level, text }], confirmed }` |
| `POST`, `DELETE` | `/api/projects/{id}/audio-versions/{versionId}/audio` | Make (`409` with `notConfigured` or `noVoice`) or remove the server-made audio |
| `GET` | `/api/projects/{id}/audio-versions/{versionId}/page` | The listening page |
| `GET` | `/api/projects/{id}/audio-versions/{versionId}/audio/{n}` | The sound of the `n`th heading or sentence, from 0 |
| `GET` | `/api/projects/{id}/audio-versions/{versionId}/export` | The page as a file; `?audio=true` with the audio inside |
| `POST` | `/api/projects/{id}/audio-versions/{versionId}/shares` | A link, as for reports; `409` with `notConfirmed` |

The roles of each endpoint are in [roles.md](roles.md).
