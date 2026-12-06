# Documents

A site scan lists the PDF, Word, Excel and PowerPoint files its pages link to. This is discovery, not a check: documents do not count in the score, and each one still has to be checked on its own. The list says so at the top.

## What is found

While a page is checked in the first screen size, the scanner reads every `a` and `area` link whose address ends in a document extension:

| Type | Extensions |
|---|---|
| PDF | `.pdf` |
| Word | `.doc`, `.docx`, `.docm`, `.dot`, `.dotx`, `.rtf`, `.odt` |
| Excel | `.xls`, `.xlsx`, `.xlsm`, `.xlsb`, `.ods` |
| PowerPoint | `.ppt`, `.pptx`, `.pptm`, `.pps`, `.ppsx`, `.odp` |

For each link it keeps the page and the text a reader hears for the link: `aria-labelledby`, `aria-label`, the link's text, the text alternatives of its images, or its `title`, in that order (up to 300 characters). A document linked from several pages is listed once, with every page. Addresses are normalised as page addresses are, so `report.pdf#page=2` is the same document as `report.pdf`. Links whose address has no extension (for example `/download?id=3`) are not recognised as documents. At most 500 documents are listed per scan (`Scanner:MaxDocuments`).

Documents are never visited as pages. Page scans and user-flow scans do not look for documents.

## What is asked

After the last page, the worker asks about each document, through the same filtering proxy as the browser and with the same wait between requests as the pages:

- Word, Excel and PowerPoint files: a `HEAD` request for the size (`Content-Length`) and type (`Content-Type`). A server that refuses `HEAD` (405 or 501) is asked for one byte with a `Range` header instead, and the size is read from `Content-Range`. The file itself is never downloaded.
- PDF files: a `GET` with `Range: bytes=0-65535` (`Scanner:DocumentPeekBytes`, at most 1 MiB, 0 for none). A server that ignores the range still sends no more than that: the response is closed once those bytes are read.

Documents on another site are listed without a request (`offSite`), and so are documents `robots.txt` does not allow, unless the project ignores it (`robots`). An address the scan target checks refuse (for example an internal one) is `blocked`. An error status is `httpError` with the status, a server that cannot be reached `unreachable`.

A scan that stops half-way asks about the remaining documents when it resumes.

## First look at a PDF

From the first bytes only, the scanner looks for the document catalog, also inside compressed object streams:

- **Tagged:** the catalog has a `/StructTreeRoot`.
- **Language:** the catalog has a `/Lang`; its value is shown.
- **Title:** an information dictionary with a non-empty `/Title`, or a `dc:title` in the XMP metadata.

A linearised PDF ("fast web view") keeps its catalog at the start, so these are usually answered. Other files often keep it at the end, beyond the bytes read; what was not seen is **unknown**, not "no". Only when the whole file fits in the bytes read does a missing title count as "no". Encrypted files show whether a language is set but not its value.

## Link texts

A link to a document should tell the reader the file's type and size, so nobody opens a large file or an unexpected program by surprise. When a link's text names neither, or only one of them, the list shows a suggestion next to that page's link. It is a suggestion, not a failure, and does not create an issue. The type counts as named when the text contains the type's name or extension (`PDF`, `Word`, `DOCX`, `Excel`, `PowerPoint` and so on); the size when it contains a number with a unit (`1.2 MB`, `340 KB`, `2,5 Mo`, `800 bytes`).

## Interface and API

The scan page links to the list when the scan found documents, and the project page links to the documents of its latest completed site scan. The list filters by type and downloads as CSV, one row per document and linking page.

- `GET /api/scans/{id}/documents?type=pdf|word|excel|powerPoint`: the documents with their pages, the count of each type and whether some are still waiting.
- `GET /api/scans/{id}/documents/export?type=…&lang=…&delimiter=comma|semicolon`: the CSV file. Columns: `document`, `type`, `status`, `problem`, `http_status`, `content_type`, `size_bytes`, `tagged`, `title`, `language`, `page`, `link_text`, `link_names_type`, `link_names_size`. The first look columns are `yes`, `no` or `unknown`, and empty for other types.

Both are open to viewers. Documents are stored with the scan and deleted with it.
