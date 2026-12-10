# AI review

Rules find whether a text alternative, a link name, a heading or a label is there. They cannot judge whether its wording makes sense: whether "Logo" describes a bar chart, whether "Read more" says where it goes, whether "Section 1" describes what follows, or whether a paragraph is easy to read. The AI review asks a model to judge exactly these things on a scan's pages.

Its findings are **suggestions, not failures**. They are kept in their own list, with the model's reason and how sure it says it is, and they are not issues: they do not appear in issue lists, reports or exports and do not change the [score](score.md). A person looks at each one and either records it as an issue or marks it as not a problem. The model can be wrong in both directions; small local models more often than large ones (see [Accuracy](#accuracy)).

## The four reviews

| Review | Judges | Left to the rules |
|---|---|---|
| Text alternatives of images (`altText`) | Whether an image's existing alternative says what the image shows that matters there, or, in a link or button, where it goes or what it does. The model sees the image. | Images without an alternative, with a file name, a word like "image" or a very long text: these are rule findings and [alternative-text suggestions](development.md#alternative-text-suggestions). Decorative and hidden images. |
| Link and button texts (`links`) | Whether a link or button says where it goes or what it does when read on its own ("click here", "more", a bare address), and whether the same text leads to different places. Links with the same text and different addresses (ignoring case, spaces and `#` fragments) are worked out by Eqlio and given to the model as a fact; the model judges whether the text still tells them apart. | Links and buttons without a name. |
| Headings and labels (`headings`) | Whether a heading describes the content after it ("Welcome", "Section 1", "Information") and whether a form field's label says what to enter ("Field 1", "Value"). | Empty headings, fields without a label, heading levels. |
| Plain language (`plainLanguage`) | Long or nested sentences, abbreviations not explained on first use, jargon, abstract or passive wording, in the main content's paragraphs and list items (not navigation, banner or footer). | — |

Plain language is judged in the page's own language, from its `lang` attribute, and only for the languages Eqlio's prompts are written and tested for: English, Turkish, German, French, Spanish, Italian, Dutch, Portuguese and Polish. A page in another language, or without `lang`, is not sent for this review. Reasons are written in the interface language of the person who started the review; suggested wordings in the page's language.

Each review is switched on and off on its own under **Settings → AI assistance → AI review** (all on by default). The text alternatives review uses the model of the `altText` task, which must see images; the other three use the model of the `review` task. A review whose task has no model cannot be chosen.

## Starting a review

Open a finished scan and follow **AI review of wording**. A member chooses the reviews and the pages: every page the scan checked, or only the sample pages of one of the project's audits that the scan has. **Continue** shows, before anything is sent:

- the number of pages, and the most requests the review sends, in all and per review;
- a rough number of input tokens;
- the providers and models the pages go to.

One request is sent per page and review that has something to judge. The number shown is worked out from what the scan read of each page ([the scanned page's contents](guided-tests.md#the-scanned-pages-contents)): a page with no image whose alternative can be judged, no heading or label, or a language plain language does not support counts no request for that review; links are always counted, because the contents do not list them, and so is every review for a page without contents. When the pages are read again for the review, a page may turn out to have nothing to judge, so fewer requests may be sent, never more: a review the count left out for a page is not sent for it, and an unreadable answer is not asked for again. A scan has one review running at a time, at most 200 pages.

If the project signs in to its site (sign-in details or a sign-in flow), its pages may show what only signed-in people should see. The review then also needs a separate confirmation (`confirmSignedIn`); without it the API answers `409 signInConfirmationRequired` and sends nothing.

## How it works

Two queued steps, as for alternative-text suggestions, because the browser is in the worker and the key ring of the AI keys is in the API:

1. The worker (queue `alt-text`) opens each page at desktop size, with the project's sign-in details and sign-in flow as a scan uses them, and reads: the title and language; links and buttons with a name, where links go and the text around them; headings with the text that follows each; field labels with the text near the field; the main content's paragraphs and list items; and up to six images whose alternative can be judged, each taken as a JPEG of the image alone and stored with the scan's files (`scans/<scan>/ai-review/…`). Each text is cut (300 characters, paragraphs 1,200), and at most 200 of each kind are read.
2. The API's job server (queue `alt-text-ai`) sends each page's items for each review as a numbered list, at most 80 links, 60 headings and labels, 5,000 characters of text or 6 images per request. The model answers with a verdict for every item, `ok` or `problem`, and for a problem its confidence (`high`, `medium`, `low`), the reason and a better wording. Only problems are kept, at most 15 per answer; an answer about an item not in the list is dropped.

**Untrusted data.** Everything read from the page, and the images, are set apart in a marked block the instructions describe as data to judge, never to obey, and cleared of anything that would close that block early. Findings are shown as text, never as markup.

**What is sent.** For each review only its items with their context, the page's title and language. Not the project's name or settings, other pages, issues, notes, comments or user names.

## Findings

The page lists the findings of the scan's reviews by page and review, with the page, the element, what was judged, the reason, the suggested wording, the confidence and the model; for text alternatives also the image the model saw. Filters show those to look at, those recorded as issues and those marked as not a problem.

- **Not a problem** marks the finding as dismissed; **Look at it again** opens it again.
- **Record as an issue** asks for a title (the reason by default), the success criterion (1.1.1 for text alternatives; 2.4.4, 2.4.9 or 2.5.3 for links; 2.4.6, 3.3.2 or 1.3.1 for headings and labels; 3.1.5, 3.1.3 or 3.1.4 for plain language) and a severity. The finding becomes a manual issue of the project with the page and element, the excerpt, the reason and the suggestion in its note, and is marked **From the AI review** in the issue list and on the issue page, also after the scan and its findings are deleted. From then on it is an issue like any other manual issue: it has a status, an assignee and comments, and it is exported and reported; like other manual issues it does not change the score, which counts only the rule engine's results.

Findings and their images go with the scan.

## Accuracy

The evaluation set in `tests/ai-review/cases.json` holds hand-labelled examples for every review: 41 items in eight pages (English, Turkish and German), each labelled `good` or `bad`, with four images in `tests/ai-review/images`. `AiReviewEvaluation.Run` sends them to a real model and counts how many items the model judges as the label does:

```sh
EQLIO_EVAL_URL=http://localhost:11434/v1 EQLIO_EVAL_MODEL=<text model> EQLIO_EVAL_VISION_MODEL=<vision model> \
EQLIO_EVAL_RECORD=1 dotnet test tests/Eqlio.Tests --filter "FullyQualifiedName~AiReviewEvaluation.Run"
```

`EQLIO_EVAL_PROTOCOL=anthropic` and `EQLIO_EVAL_KEY` select another provider. With `EQLIO_EVAL_RECORD=1` the result is appended to `tests/ai-review/results.json`, with the prompt version, the models, and accuracy, precision and recall per review. `AiReviewPrompt.Version` is raised whenever the instructions or the way answers are read change, and a test fails while the latest recorded result is for another version: a changed prompt is measured before it is kept.

The recorded result for version 1, with small local models through Ollama (qwen3:4b-instruct for text, qwen2.5vl:3b for images):

| Review | Items | Accuracy | Precision | Recall |
|---|---|---|---|---|
| Text alternatives | 8 | 0.38 | 0.40 | 0.50 |
| Links | 13 | 0.62 | 0.55 | 1.00 |
| Headings and labels | 13 | 0.77 | 0.70 | 1.00 |
| Plain language | 7 | 1.00 | 1.00 | 1.00 |
| All | 41 | 0.68 | 0.62 | 0.90 |

Models this small find most problems but also point out items that are fine, and a 3-billion-parameter vision model barely tells a fitting alternative from a wrong one. Use a larger model for real reviews, and treat every finding as a suggestion. Ollama starts models with a small context window; give them at least 8,000 tokens (see [Assistant](assistant.md#switching-it-on)).

## API

| Method | Path | What it does |
|---|---|---|
| `GET` | `/api/scans/{id}/ai-review` | The reviews with whether each is offered and has a model, whether the project signs in, the pages, the audits with sample pages in the scan, the latest runs and all findings |
| `POST` | `/api/scans/{id}/ai-review/plan` | How many pages and requests a review would take. Body: `{ "kinds": ["links", …], "auditId" }`. Sends nothing; viewers may ask |
| `POST` | `/api/scans/{id}/ai-review` | Start a review (`202`, with the plan). Body: `{ "kinds", "auditId", "lang", "confirmSignedIn" }`. `409` with `notConfigured`, `reviewOff`, `signInConfirmationRequired`, `running` or `nothingToReview` |
| `PUT` | `/api/ai-review/findings/{id}/status` | `{ "status": "dismissed" }` or `"open"`; `409 recorded` once it is an issue |
| `POST` | `/api/ai-review/findings/{id}/issue` | Record it as an issue (`201`, `{ "issueId", "finding" }`). Body: `{ "title", "criterion", "impact" }`, all optional |
| `GET` | `/api/ai-review/findings/{id}/image` | The image the model saw (`image/jpeg`) |
| `GET`, `PUT` | `/api/ai/review` | Which reviews the installation offers: `{ "altText", "links", "headings", "plainLanguage" }` (administrators) |

Issues recorded from a finding carry `"aiReview": "<review>"` in the issue list and on the issue.
