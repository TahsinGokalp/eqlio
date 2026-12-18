# QR codes for printed material

A content page links printed material, such as a brochure, poster, form or contract, to its digital versions. A QR code printed on the material opens the page; the page starts with the content's title and the list of what it offers:

| Version | What visitors get |
|---|---|
| Audio version | The listening page of one of the project's [audio versions](audio-versions.md): the whole text with a player. Only a confirmed version is offered; one changed back to unconfirmed disappears from the page until it is confirmed again. |
| Sign-language video | One of the project's [sign-language videos](sign-language.md) in the phone's own video player, with its written text and, when given, the interpreter. |
| Easy-to-read text | A text in short sentences and everyday words, written for the page. |
| Full text | The whole text of the printed content. |
| Large print | The full text (or, without one, the easy-to-read text) in large type. |

A page offers at least one of them. The project page links to **QR codes for printed material**. People with the member role or above make, change and delete content pages; viewers see them and download their codes.

## The short address

Each page gets a short address when it is made, `https://<base>/c/<name>`, and keeps it for good: the name is never changed, and what the page offers can be changed at any time without the printed codes changing. A deleted page's address leads to a page saying that it was not found; a new page never gets an old name.

The name is 8 random characters (letters and digits without `0`, `o`, `1`, `l` and `i`, which are read alike), about 40 bits: short enough to type from paper, too many to come across by trying. **Use a long address that cannot be guessed** gives 26 characters, about 128 bits, for content that only the holders of the printed material should find; it needs no password, and makes the code denser, so it is printed larger. The choice is made once, when the page is made.

| Setting | Meaning |
|---|---|
| `ContentPages:BaseUrl` (`ContentPages__BaseUrl` in Compose) | Where short addresses start, on the organisation's own domain, for example `https://access.example.org`. It must lead to this installation's `/c/` path, for example through the organisation's reverse proxy. An address with a path is refused at start. |
| `PublicUrl` | Used when `ContentPages:BaseUrl` is not set. |

Without either, the address the interface is open at is used, and the page says so: set one of them before printing codes. With Compose, add the setting to the API in a `compose.override.yml` ([install.md](install.md#settings)):

```yaml
services:
  api:
    environment:
      ContentPages__BaseUrl: https://access.example.org
```

**Printed codes live as long as their domain.** A code on paper holds the whole address, domain included. If the domain changes or stops pointing to the installation, every printed code stops working, and paper cannot be updated. Choose a domain the organisation will keep, and when moving the installation keep the old domain forwarding `/c/` to the new one.

## The page visitors open

- Plain HTML, one small file per page with its styles inside; no script, no font or image from elsewhere, and a policy (`default-src 'none'`) that lets nothing else load. The sign-language page loads only its video, from the installation. The audio version's page has the listening page's own script.
- No app and no sign-in. No cookie is set and nothing is sent to other sites (`Referrer-Policy: no-referrer`).
- The first element is the title (`h1`), followed by the list of versions as large links, each with a short description. Every other page has its name, the title and a link back to the list. The page's texts are in the content's language when the interface has it (English, Turkish, German, French, Spanish, Italian, Dutch, Portuguese, Polish), in English otherwise, with the content marked in its own language.
- Made for phones and their screen readers: it reflows down to 320 CSS pixels, links are at least 44 pixels high, focus is visible, light and dark follow the phone's setting.
- Kept out of search engines unless **Let search engines index the page** is ticked: a `noindex` header and meta tag ask them not to list it.
- The only thing recorded is a total: each opening of the first page adds one to its count, shown in the list. No time, address, device or anything else about the visitor is kept.

The tests check the pages with axe-core in every interface language, light and dark, on a phone's width and at 320 CSS pixels, and that they set no cookie and request nothing from another site (`ContentPageBrowserTests`, `ContentPageApiTests`).

## The QR code

The code holds the short address only. Its options:

| Option | |
|---|---|
| Error correction | L (about 7% of the code may be damaged), M (15%), Q (25%, the default for print) or H (30%). A higher level is read even when part of the code is worn or covered, but has more and smaller squares at the same size. |
| Frame | A line around the code and its text, at the edge of the quiet zone. |
| Text under the code | Up to 60 characters, for example "Audio and sign-language version", in up to three lines. |
| Address under the code | The short address without `https://`, for people who type it instead of scanning. |

**Download SVG** gives the code as a vector image in module units, which prints sharply at any size, with its frame and text in a sans-serif font of the printing device. **Download PNG** is made from the same SVG by the browser at 300 dots per inch for the chosen width in print (20 to 100 mm). The code is always black on white with its quiet zone of four modules.

The API also gives a PNG made on the server (`format=png`), with the code and frame only, since text needs a font: up to 4,000 pixels wide, in whole pixels per module and marked as 300 dots per inch.

The tests read the codes back with a QR reader: the server's PNG, the SVG's modules, and the SVG drawn by a browser as the interface makes its PNG, with every error correction level, frame and text, for short and long addresses.

## Printing

The print guide, with sizes, the quiet zone, contrast, a tactile mark and where to put the code, is in [print-guide](print-guide/en.md), in each interface language: [English](print-guide/en.md), [Türkçe](print-guide/tr.md), [Deutsch](print-guide/de.md), [Français](print-guide/fr.md), [Español](print-guide/es.md), [Italiano](print-guide/it.md), [Nederlands](print-guide/nl.md), [Português](print-guide/pt.md), [Polski](print-guide/pl.md). Its main points are also on each content page in the interface.

## API

| Method | Endpoint | |
|---|---|---|
| `GET` | `/api/projects/{id}/content-pages` | The pages, where short addresses start (`baseUrl` and `baseSource`: `contentPages`, `publicUrl` or `request`), and the audio versions and sign-language videos they can offer |
| `POST` | `/api/projects/{id}/content-pages` | `{ title, language, audioVersionId, signLanguageVideoId, easyReadText, fullText, largePrint, indexable, unguessable }` |
| `GET`, `PUT`, `DELETE` | `/api/projects/{id}/content-pages/{pageId}` | The page; `PUT` takes the same fields but `unguessable`, and never changes the address |
| `GET` | `/api/projects/{id}/content-pages/{pageId}/qr` | `format=svg` (default) with `level`, `frame`, `caption` and `address`, or `format=png` with `level`, `frame` and `size` in pixels (100 to 4,000; 1,200 by default) |

The easy-to-read and full texts are Markdown as for audio versions: paragraphs separated by blank lines, `#` headings. A page has a title of up to 200 characters, an easy-to-read text of up to 50,000 and a full text of up to 200,000; a project has at most 500 pages. Deleting a project deletes its pages; deleting an audio version or a video removes it from the pages that offered it.

The visitors' addresses, without a session: `/c/<name>` (the list), `/c/<name>/audio`, `/c/<name>/sign-language`, `/c/<name>/easy-read`, `/c/<name>/text` and `/c/<name>/large-print`; the audio version's sound files at `/c/<name>/audio/<n>`. An address that leads to no page answers `404` with a page in the visitor's language; after 30 such answers in a minute, a client waits for a minute.

The roles of each endpoint are in [roles.md](roles.md).
