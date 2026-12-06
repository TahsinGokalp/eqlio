# Guided tests

Many success criteria can only be checked by a person, and the checklist's short guide per criterion assumes the person knows what to look for. The guided tests are for someone who does not: each test is a short series of steps, and each step says what to do, what to expect and asks a yes or no question. The answers become results of the audit's checklist ([audits.md](audits.md#the-checklist)).

Open an audit and choose **Open the guided tests**, or follow the link on the checklist.

## The tests

| Test | Steps | Criteria it checks |
|---|---|---|
| Keyboard | The link to skip to the content, reaching and using every control, keyboard traps, focus order, a visible focus, focus hidden behind other content, changes on focus, single-key shortcuts | 2.1.1, 2.1.2, 2.1.4, 2.4.1, 2.4.3, 2.4.7, 2.4.11, 3.2.1 |
| Forms | Whether the page has a form; field labels, item by item; required fields; error messages; suggestions to fix an error; changes while filling in; autocomplete; information asked twice | 3.3.2, 3.3.1, 3.3.3, 3.2.2, 1.3.5, 3.3.7; partly 1.3.1, 1.4.1, 2.5.3, 4.1.2 |
| Images | Whether the page has images; the text alternative of each image, item by item; images in links; charts and diagrams; images of text | 1.4.5; partly 1.1.1, 2.4.4 |
| Headings and page structure | The page title, the page language, each heading, item by item, the heading outline, landmarks, the reading order | 2.4.2, 3.1.1, 2.4.6, 1.3.2; partly 1.3.1 |
| Media | Sound playing on its own, moving content, flashing; whether the page has video or audio; captions, item by item; transcripts; audio description or a media alternative; audio description; live captions; the player's controls | 1.4.2, 2.2.2, 2.3.1, 1.2.1, 1.2.2, 1.2.3, 1.2.4, 1.2.5; partly 2.1.1, 4.1.2 |

A criterion outside the audit's standard (a Level AA criterion in a Level A audit, for example) is shown but never recorded.

### Content as plain files

The steps are data, in two kinds of file:

- `web/src/guided/tests.json`: the tests and their steps, with what each step checks. Read by the interface and built into the server, which works out the results from it.
- `web/src/locales/<language>/guided.json`, under `tests`: the wording of every test and step in every interface language ([languages.md](languages.md)). Each step has a `title` (the question), `do` (what to do), `expect` (what to expect) and, for a step that lists the page's items, `item` (the question asked of each). A translation is changed without touching code; the tests check that every step has all its texts in every language.

A step in `tests.json` has:

| Field | Meaning |
|---|---|
| `id` | The step's name, unique within its test; the key of its texts |
| `kind` | `question` (the default) or `precondition` |
| `criteria` | Criteria the step checks as a whole: a no fails them, a yes counts towards passing them |
| `partial` | Criteria the step checks only part of: a no fails them, a yes does not pass them |
| `list` | Items of the scanned page to judge one by one: `images`, `headings`, `fields` or `media` |
| `show` | What of the scanned page the step shows: one of the lists, `linkedImages`, `landmarks`, `skipLinks`, `title` or `language` |

A precondition checks no criterion itself. Every question is worded so that yes is what the step expects.

## Doing a test

Choose a page of the audit's sample, or the whole site, then a test. Steps are answered **yes**, **no** or **not applicable**, with an optional note; a precondition takes yes or no. Each answer is saved as soon as it is given, so a test can be left at any step: opened again, it goes to the first step not answered yet. Every step can be opened from the list of steps beside it, to read or change its answer.

A precondition answered no (the page has no form, no images, no video or audio) skips the steps after it: they are shown as skipped, and the criteria they check as a whole become not applicable on the page.

### The scanned page's contents

Each scan reads, for every page it checks, what the tests need: the page's title and language, its images with their text alternatives, its headings, its form fields with the name a screen reader announces and where that name comes from, its video and audio players and embedded players of known video services, its landmarks and the links to a place on the page among its first focusable elements. Only elements that are shown count. They are read in the first screen size of the scan, at most 300 of each kind, and kept with the page.

A test on a sample page lists them from the scan the sample was drawn from, or, when that scan does not have the page, from the project's latest finished scan that does; the test says which scan it shows. Without one, for example for a page added by hand that no scan reached or for scans made before this feature, the test says so and the steps are answered by looking at the page directly. For the whole site no contents are listed.

The steps that list items (image text alternatives, field labels, headings, captions) take an answer per item. A step's result is:

1. no, when any item is answered no;
2. otherwise the answer given for the whole step, if there is one;
3. otherwise, once every item is answered, yes when one is yes, and not applicable when all are;
4. until then, not answered.

The answer for the whole step is there for when the list is not complete, such as images drawn by CSS.

## Results

The last step of a test, **Results**, shows for each criterion the test checks what this test's answers add up to, what all guided tests on the page add up to, and the result now in the checklist for the page.

For one test, a criterion:

1. fails when a step that checks it, as a whole or in part, is answered no;
2. is not checked while such a step is not answered, or when the test checks it only in part;
3. passes when a step that checks it as a whole is answered yes;
4. is otherwise not applicable.

Several tests can check one criterion, such as 2.1.1 in the keyboard and the media test. Across the tests on a page, a failure in any test wins; otherwise a pass in any; otherwise not applicable in any; otherwise it is not checked.

**Record in the checklist** writes the result across all tests of each criterion of this test into the checklist: for the page, or, for the whole site, for the whole criterion. Criteria still not checked are left as they are, and so are notes. Each change is recorded in the criterion's history like a change made in the checklist. Recording replaces a result set by hand in the checklist for the same page; the results table shows both before anything is recorded. The checklist then adds the page results up as usual, so a guided test does not by itself decide a criterion for the whole audit while other sample pages are open.

These are results of the audit's sample, done by a person; they are not a statement of conformance of the site.

A locked audit's guided tests can be read but not changed.

## API

| Method | Path | What it does |
|---|---|---|
| `GET` | `/api/projects/{id}/audits/{auditId}/guided/` | The tests with their number of steps and their criteria, the sample pages, and the progress of each test on each page (and for the whole site, `pageUrl` empty) that has an answer |
| `GET` | `/api/projects/{id}/audits/{auditId}/guided/{test}` | One test on a page (`?page=`, empty for the whole site; `lang` names the criteria): each step's status, answer, note and item answers, the progress and the next step not answered, the result per criterion for this test, all tests and in the checklist, and the scanned page's contents (`inventory`) |
| `PUT` | `/api/projects/{id}/audits/{auditId}/guided/{test}/answers` | Answer a step. Body: `{ "pageUrl", "step", "item", "answer", "note" }`; `item` is an item's `selector` for an answer about one item; `answer` is `yes`, `no` or `notApplicable`, and left out removes the answer. Answers with the test as above |
| `POST` | `/api/projects/{id}/audits/{auditId}/guided/{test}/apply` | Record the results in the checklist. Body: `{ "pageUrl" }`. Answers with `applied` (each criterion changed and its new result) and the test |

`{test}` is `keyboard`, `forms`, `images`, `headings` or `media`; another answers `404`. A page that is not in the sample answers `400`. A step's `status` is `open`, `yes`, `no`, `notApplicable` or `skipped`. Changes to a locked audit answer `409` with the code `locked`.

The contents of a scanned page, as `inventory.data`:

| Field | Holds |
|---|---|
| `language`, `title` | The document's `lang` attribute and title |
| `images` | `selector`, `kind` (`img`, `svg`, `input`, `area`, `role`), `source`, `alt` (null without the attribute), `name` (what is announced), `hidden` (from assistive technology), `inLink`, `linkText` |
| `headings` | `selector`, `level`, `text` |
| `fields` | `selector`, `type` (`input:email`, `select`, `textarea`, `role:combobox` …), `label`, `labelSource` (`label`, `aria-labelledby`, `aria-label`, `title`, `placeholder`, `none`), `required`, `autocomplete` |
| `media` | `selector`, `kind` (`video`, `audio`, `embed`), `source`, `captions` (a captions or subtitles track), `autoplay`, `muted`, `controls` |
| `landmarks` | `role`, `name` |
| `skipLinks` | `text`, `target`, `targetExists` |

Each list also has a `…Truncated` flag set when the page had more than 300.
