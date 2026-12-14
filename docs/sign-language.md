# Sign-language videos

A project can keep sign-language videos that an interpreter recorded, each with the written text it signs, and bind them to the places on the site they belong to: a page, a section of a page, a document or a video. The [visitor toolbar](toolbar.md#sign-language) then offers each video where it belongs, and each video can also be embedded on its own with an accessible player. Eqlio does not make sign-language videos: it stores, binds and plays recorded ones. No automatic avatar is part of this.

The project page links to **Sign language**, where people with the member role or above upload videos, edit their details, bind them and delete them; viewers only read.

## Uploading

| Field | |
|---|---|
| Video file | MP4 or WebM. The type is told by the file's first bytes, not by its name or the type the browser sends: an MP4 file must be an ISO base media file of a video brand with a movie header (QuickTime files and images in the same container, such as AVIF and HEIF, are refused); a WebM file must be a Matroska file of the WebM document type. |
| Title | Required, at most 200 characters |
| Sign language | One of: Turkish Sign Language (TİD, `tsm`), German Sign Language (DGS, `gsg`), Austrian Sign Language (ÖGS, `asq`), Swiss German Sign Language (DSGS, `sgg`), American Sign Language (ASL, `ase`), British Sign Language (BSL, `bfi`), French Sign Language (LSF, `fsl`), Spanish Sign Language (LSE, `ssp`), Italian Sign Language (LIS, `ise`), Sign Language of the Netherlands (NGT, `dse`), Portuguese Sign Language (LGP, `psr`), Polish Sign Language (PJM, `pso`), International Sign (IS, `ils`). The ISO 639-3 code is also the player's `lang`. |
| Interpreter | Optional, shown with the video when the interpreter wants to be named |
| Written text | Required, at most 20,000 characters: the text the video signs, shown with the video for people who do not sign |

The file is streamed to disk as it arrives and counted, so a file over the limit is refused without being kept. Limits (settings of the API, `SignLanguage__…` in Compose):

| Setting | Meaning | Default |
|---|---|---|
| `SignLanguage:MaxBytes` | The largest file, in bytes | 500 MB |
| `SignLanguage:MaxSeconds` | The longest video, read from the file's header (the MP4 movie header or the WebM `Info` element) | 1200 (20 minutes) |
| `SignLanguage:Ffmpeg` | The ffmpeg program for smaller copies, a name on the path or a full path; see below | none |
| `SignLanguage:Heights` | The heights of the smaller copies | 720, 360 |
| `SignLanguage:FfmpegTimeoutSeconds` | How long one copy may take | 1800 |

A WebM file that a browser recorded often gives no length; it is accepted, and its length shows as "not given in the file". A project keeps at most 500 videos, and a video at most 100 bindings.

A reverse proxy in front of Eqlio must allow request bodies as large as `MaxBytes` (nginx: `client_max_body_size`, see [install.md](install.md#behind-a-reverse-proxy)).

The files are kept in the storage directory under `sign-language/<project>/<video>/` and count toward the project's files under **Storage**. Deleting a video deletes its files and bindings; deleting the project deletes all of them.

### Smaller copies

There is no adaptive streaming. When `SignLanguage:Ffmpeg` names an ffmpeg program, the API makes an H.264 MP4 copy of each upload at each height in `SignLanguage:Heights` (never larger than the upload), one video at a time, in the background; a copy that fails leaves the video with the uploaded file only. The player starts with the largest copy up to 720 pixels high and offers the others, and the upload, under **Quality**. Without ffmpeg, visitors get the uploaded file, so upload a file of a size fit for the web.

ffmpeg is not part of the images. Two things to weigh before adding it:

- **Licence.** ffmpeg is LGPL 2.1 or later, but distribution builds that include the x264 H.264 encoder, which the copies use, are GPL 2 or later. Eqlio runs ffmpeg as a separate program and does not link it, so Eqlio's own licence is not affected; whoever ships an image with ffmpeg ships it under its own licence, with its source offer.
- **Image size.** Installing the distribution's ffmpeg package into the API image (Ubuntu based) added about 0.9 GB in a measurement, most of it libraries ffmpeg pulls in. A smaller static build can be mounted instead, for example with a `compose.override.yml` that mounts the program into the API container and sets `SignLanguage__Ffmpeg` to its path.

## Bindings

| Kind | Address | Where the toolbar offers the video |
|---|---|---|
| Page | the page's address | on that page |
| Section | the page's address, and either the text of the heading the section starts with or a CSS selector of its element | on that page, when the heading (any `h1`–`h6` or `role="heading"` with that text, ignoring case and runs of spaces) or the selector's element is found |
| Document | the document's address, such as a PDF | on every page with a link to it |
| Video | the address of the video file on the page | on every page with a `video` element playing that file; the sign-language video then plays along with it |

Addresses are compared without case in the scheme and host, without a default port, a fragment or a trailing slash (except for the root); the query is kept, because it can name another page. The toolbar compares them the same way, so `https://Example.com/contact/#map` matches a binding to `https://example.com/contact`. Links and video sources on the page are resolved against the page's address first.

A video bound to a video of the page follows it: when the page's video plays, pauses, seeks or changes speed, the sign-language video does the same, once the visitor has opened it. It never starts before that.

## Coverage

The sign-language page shows:

- whether the home page (the project's start address) has a video for the whole page. In Germany, BITV 2.0 asks public bodies for explanations in German Sign Language on the home page; that is audit item [BITV-4.1](bitv.md), which remains a manual check;
- how many pages of the latest completed scan have a video for the whole page;
- the pages with a video, whole or for sections, and how many documents and videos are bound.

## What visitors load

Visitors' browsers load these from the installation, without a session and without cookies; the answers allow any origin (`Access-Control-Allow-Origin: *`, `Cross-Origin-Resource-Policy: cross-origin`):

| Address | |
|---|---|
| `/sign-language/<project>/manifest.json` | The list: every video of the project with its title, sign language, interpreter, written text, length, sources and bindings. Cached for five minutes. |
| `/sign-language/<project>/videos/<video>/original.mp4` (or `.webm`), `…/720.mp4`, `…/360.mp4` | The files, with range requests, cached for a day |
| `/sign-language/<project>/videos/<video>/player` | The embeddable player page (below) |

The project's id in the address is the only key: anyone who has it can read the list. The videos are meant for the public site, so upload only videos and texts that may be public. Requests from visitors leave no record in Eqlio.

The list has this shape; source addresses are relative to the list's own address:

```json
{
  "version": 1,
  "videos": [
    {
      "id": "0193…",
      "title": "Welcome",
      "lang": "gsg",
      "interpreter": "A. Interpreter",
      "transcript": "Welcome to our site.",
      "duration": 42.5,
      "sources": [
        { "src": "videos/0193…/original.mp4", "type": "video/mp4", "height": null },
        { "src": "videos/0193…/720.mp4", "type": "video/mp4", "height": 720 }
      ],
      "bindings": [
        { "kind": "page", "url": "https://example.com/", "selector": null, "heading": null },
        { "kind": "section", "url": "https://example.com/contact", "selector": null, "heading": "Opening hours" }
      ]
    }
  ]
}
```

### Without the installation

A site that hosts the toolbar itself can host the list too: download it from the sign-language page (or the toolbar section), put it next to the script as `eqlio-sign-language.json` and put each video file at the address the list names, relative to the list (`videos/<video>/original.mp4` next to it). The list can also point at the organisation's own storage: a source may be any `http` or `https` address. The toolbar then asks Eqlio for nothing.

## The embeddable player

Each video has an embed code on the sign-language page:

```html
<iframe src="https://eqlio.example.org/sign-language/<project>/videos/<video>/player"
  title="Sign language: Welcome" width="480" height="420" allow="fullscreen"></iframe>
```

The player page may be framed by any site (`frame-ancestors *`) and loads nothing but the toolbar script and the video from the installation (`default-src 'none'`); it shows no toolbar. `?lang=de` sets the language of its controls (any interface language; English otherwise).

A page can also place the player itself, without a frame, with the toolbar script:

```html
<div data-eqlio-sign-video="<video id>" data-manifest="/eqlio-sign-language.json"></div>
<script src="/eqlio-toolbar.js" data-toolbar="off"></script>
```

`data-toolbar="off"` shows only the players; without it the toolbar shows as well. `data-manifest` can be left out when the script tag has `data-sign-language`.

The player is described with the toolbar: [toolbar.md](toolbar.md#sign-language).

## API

| Method and path | |
|---|---|
| `GET /api/projects/{id}/sign-language` | The videos with their bindings, the sign languages, the limits, whether copies are made, and the coverage |
| `POST /api/projects/{id}/sign-language` | Upload: a `multipart/form-data` body with `file`, `title`, `language`, `transcript` and `interpreter` |
| `PUT /api/projects/{id}/sign-language/{videoId}` | Change title, sign language, interpreter and written text |
| `DELETE /api/projects/{id}/sign-language/{videoId}` | Delete the video with its files and bindings |
| `POST /api/projects/{id}/sign-language/{videoId}/bindings` | Bind: `{ "kind": "section", "url": "…", "heading": "…" }` (or `selector`) |
| `DELETE /api/projects/{id}/sign-language/{videoId}/bindings/{bindingId}` | Remove a binding |

Reading needs the viewer role, changes the member role ([roles.md](roles.md)).
