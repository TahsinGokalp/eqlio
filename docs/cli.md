# Command-line tool

`eqlio scan` checks web pages for accessibility problems from a terminal or a CI job. It works in two ways:

- **On its own:** it opens the pages in a browser on the machine it runs on, with the same browser, rule engine and rule selection as an Eqlio server. Nothing is stored and nothing is sent anywhere. It checks one page, the pages of a sitemap, a crawl of a site, or the pages of a build directory it serves itself.
- **With a server:** it starts a scan of a project on an Eqlio installation with an API token, waits until the scan ends and downloads its issues. The scan is kept on the server like any other.

Both give the same summary, JSON and HTML report, and the same exit codes.

## Installing

### As a .NET tool

Needs the .NET 11 runtime.

```sh
dotnet pack src/Eqlio.Cli -c Release -o ./packages      # or download Eqlio.Cli.<version>.nupkg from a release
dotnet tool install --global --add-source ./packages Eqlio.Cli
eqlio install-browsers                                   # once: downloads the browser the scanner uses
```

`eqlio install-browsers` downloads Chromium's headless shell (about 110 MB) into the user's Playwright cache (`PLAYWRIGHT_BROWSERS_PATH` chooses another directory). On Linux the browser also needs some system libraries; `eqlio install-browsers --with-deps`, run as root, installs them too. If a scan starts before the browser is installed, the tool says so and names the command, and exits with 2.

### As a container

The `eqlio-cli` image has the tool and its browser. Mount the directory the reports should go to at `/work`:

```sh
docker run --rm -v "$PWD:/work" ghcr.io/tahsingokalp/eqlio-cli scan https://example.org/ --html report.html
```

To check a site running on the same machine, use the host's network: `docker run --rm --network host …  scan http://localhost:3000/`. The container runs as a user without root rights; if it cannot write to the mounted directory, add `--user "$(id -u):$(id -g)"`. To build the image from source: `docker build -f docker/cli.Dockerfile -t eqlio-cli .`

## Checking pages on your own machine

```sh
eqlio scan http://localhost:3000/                                    # one page
eqlio scan http://localhost:3000/ --crawl --max-pages 20             # follow links on the same site
eqlio scan --sitemap https://example.org/sitemap.xml                 # the pages of a sitemap
eqlio scan https://example.org/ --viewport both --wcag 2.1 --level AA --html report.html --json results.json
```

| Option | What it does |
|---|---|
| `<address>` | The page to check; with `--crawl`, where the crawl starts |
| `--crawl` | Follow links to other pages of the same site (same scheme, host and port) |
| `--sitemap <address>` | Check the pages a sitemap or sitemap index lists, on the sitemap's site |
| `--max-pages <n>` | Most pages to check, including pages that could not be checked (default 50) |
| `--max-depth <n>` | Most links away from the start page a crawl goes (default 3) |
| `--include <path>`, `--exclude <path>` | Only check, or leave out, pages whose path and query match; `*` stands for any characters, for example `/blog/*`. Repeatable. The start page is always checked |
| `--ignore-robots` | A crawl or sitemap scan follows the site's `robots.txt` unless this is given; a single page is checked regardless |
| `--viewport <name>` | `desktop` (1280 × 800, default), `mobile` (390 × 844, touch, mobile User-Agent) or `both` |
| `--wcag <version>`, `--level <level>` | The rules of WCAG 2.0, 2.1 or 2.2 (default) at level A, AA (default) or AAA, plus the engine's best practices, as a project with these settings would run |
| `--keyboard`, `--layout` | Also run the [keyboard checks](keyboard-checks.md) and the [layout checks](layout-checks.md); they take longer per page |
| `--block-private` | Refuse internal addresses, as a server does (see below) |

Pages are checked one after another. A page that ends on another site after redirects, a file, or a page that does not answer with HTML is listed as not checked, with the reason. Screenshots are not taken.

### A build directory

A site that is not published yet can be checked from its build output, without a public address. Give the directory instead of an address (`--serve <directory>` does the same):

```sh
eqlio scan ./dist                                       # every HTML file in the directory
eqlio scan ./dist --crawl                               # from index.html, following links
eqlio scan ./dist --sitemap /sitemap.xml                # the pages of the directory's sitemap
eqlio scan /docs/ --serve ./dist                        # one page
eqlio scan ./dist --spa                                 # a single-page app, crawled from its start page
eqlio scan ./dist --base-path /app/                     # a site built to live under /app/
```

The tool serves the directory on the loopback interface (`127.0.0.1`, a free port chosen at random) for as long as the scan runs, and stops the server when the scan ends, also when it fails or is stopped. Without a page, `--crawl` or `--sitemap`, it checks every `.html` and `.htm` file in the directory and its subdirectories, leaving out hidden ones (whose name starts with a dot), up to `--max-pages`; `--include` and `--exclude` apply. A directory's `index.html` is checked at the directory's path, such as `/docs/`.

A directory is answered with its `index.html` (and `/docs` is redirected to `/docs/`), `/page` with `page.html` when there is no file `page`, and anything else with the directory's `404.html`, or a short page, and status 404. Nothing outside the directory is served: paths with `..`, and symbolic links in the directory that lead outside it, are answered with 404. Only GET and HEAD are answered.

- **`--spa`**, for an app that routes in the browser: a path without a file extension that is not a file in the directory, such as `/settings/profile`, is answered with the directory's `index.html` and status 200, so the app can show the view for the address. Without a page or `--sitemap`, the app is crawled from its start page, because its views are only reachable through its links.
- **`--base-path <path>`**, for a site built to live under a path, such as `/app/`: the directory is served there, and paths outside it are answered with 404.

In the summary, the reports, the JSON results and the baseline, the pages are shown as paths in the site, such as `/docs/`, without the temporary server's address; `directory` in the JSON results names the directory as it was given. A directory cannot be combined with `--server` or `--block-private`: serving a directory is a feature of the command-line tool only, and an Eqlio server cannot scan files on the machine it runs on.

### Internal addresses

A server refuses to scan internal addresses (`localhost`, private networks, cloud metadata addresses) unless an administrator allows them, because the server would otherwise open pages on its own network for anyone who can start a scan. The command-line tool runs on the developer's own machine, with the developer's own access, and is mostly used to check a site under development; so **the check is off by default** and `localhost`, `127.0.0.1` and private addresses can be scanned. `--block-private` turns it on, for example in a shared CI runner that should only reach public sites.

## Starting a scan on a server

```sh
export EQLIO_TOKEN=eqlio_…            # an API token, created in Eqlio under API tokens
eqlio scan --server https://eqlio.example.org --project 0193b0e0-…                         # the project's whole site
eqlio scan https://example.org/pricing --server https://eqlio.example.org --project 0193b0e0-…   # one page
eqlio scan https://example.org/blog/ --crawl --server https://eqlio.example.org --project 0193b0e0-…  # a crawl from a page
```

The token is read from the `EQLIO_TOKEN` environment variable, or from the variable `--token-env <name>` names, and never from the command line, so it does not end up in the shell history or in a CI log. A `--token` option is refused with that explanation. The token needs write access (not "read only") and a role that can start scans.

The tool calls `POST /api/projects/{id}/scans`, asks `GET /api/scans/{id}` for the status every 3 seconds (`--poll-seconds`) until the scan ends, and downloads the failures and the results that need review from `GET /api/scans/{id}/issue-groups/export?format=json`. What the scan checks (rules, screen sizes, page limit, patterns, sign-in) comes from the project's settings; options that only a scan on this machine uses are named in a warning and not sent. If the scan takes longer than `--timeout` minutes (default 60), the tool exits with 2 and the scan goes on on the server. Ctrl+C cancels the scan on the server too.

## Output

| Option | What it does |
|---|---|
| `--json <file>` | The results as JSON (below); `-` writes them to standard output, and the summary then goes to standard error |
| `--html <file>` | A report in one HTML file |
| `--markdown <file>` | A summary in Markdown, for a CI job summary or a merge request comment; `-` writes it to standard output |
| `--comment <file>` | A pull or merge request comment in Markdown: new, fixed and remaining failures against the baseline; `-` writes it to standard output ([below](#pull-request-comments)) |
| `--comment-lang <language>` | Language of the comment; by default that of `--lang` |
| `--comment-max <n>` | Most new and fixed failures the comment lists in detail: 1 to 50, 10 by default |
| `--report-url <address>` | Link the comment to the full report, such as the CI run's page |
| `--baseline <file>` | Failures listed in the file are known; only new failures count for `--fail-on` ([below](#baseline-fail-only-on-new-issues)) |
| `--update-baseline` | Write the scan's failures to the `--baseline` file |
| `--lang <language>` | Language of the summary, the report, rule names and success criteria: `en` (default), `tr`, `de`, `fr`, `es`, `it`, `nl`, `pt` (European Portuguese) or `pl` |
| `--fail-on <severity>` | The least severe failure that makes the exit code 1: `critical`, `serious`, `moderate`, `minor` (default) or `none` |
| `--quiet`, `-q` | No progress lines while pages are checked |
| `--no-color` | No colours |

### The summary

The summary is plain text: one fact per line, every severity and the result named in words (`1. Critical: Images must have alternative text`, `Result: failed: …`), with no tables, boxes or symbols, so a screen reader reads it as it is. Colour is only added to words that are there anyway (the critical and serious labels and the result line), and only when the output is a terminal. It is left out when `NO_COLOR` is set to any value ([no-color.org](https://no-color.org)), with `--no-color`, when `TERM` is `dumb`, and when the output goes to a file or a pipe. Progress lines go to standard error.

### Exit codes

| Code | Meaning |
|---|---|
| `0` | No failure at or above `--fail-on` (or `--fail-on none`); with `--baseline`, no new one; with `--update-baseline`, the baseline was written |
| `1` | At least one failure at or above `--fail-on`; with `--baseline`, at least one new one |
| `2` | The scan could not be run: a wrong option, no page could be checked, the browser is missing, the server refused the token or could not be reached, the server's scan failed, was cancelled or did not end in time |

Results that need review never change the exit code.

### JSON

```json
{
  "format": "eqlio-cli-scan",
  "version": 1,
  "source": "local",
  "url": "http://localhost:3000/",
  "engineVersion": "4.14.0",
  "wcagVersion": "2.2",
  "wcagLevel": "AA",
  "viewports": ["desktop"],
  "language": "en",
  "startedAt": "2026-12-05T04:17:16.59+00:00",
  "finishedAt": "2026-12-05T04:17:22.47+00:00",
  "failOn": "minor",
  "failed": true,
  "summary": {
    "failures": 1, "needsReview": 0,
    "failuresBySeverity": { "critical": 1, "serious": 0, "moderate": 0, "minor": 0 },
    "pagesChecked": 2, "pagesNotChecked": 0, "limitReached": false
  },
  "issues": [
    {
      "kind": "violation",
      "ruleId": "image-alt",
      "impact": "critical",
      "help": "Images must have alternative text",
      "helpUrl": "https://…",
      "bestPractice": false,
      "criteria": [{ "number": "1.1.1", "name": "Non-text Content", "level": "A" }],
      "viewports": ["desktop"],
      "occurrenceCount": 1,
      "pages": ["http://localhost:3000/"],
      "example": { "pageUrl": "http://localhost:3000/", "selector": "img", "html": "<img src=\"x.png\">" }
    }
  ],
  "pages": [
    { "url": "http://localhost:3000/", "status": "completed", "title": "Home", "viewports": ["desktop"], "failures": 1, "needsReview": 0 }
  ]
}
```

Each issue also has its `fingerprint`, and with `--baseline` a `new` field; the report then has a `baseline` object with `file`, `known` (failures the baseline lists), `newFailures`, `knownFailures`, `notFound`, `updated` and `fixed` (the baseline's entries not found again on a page the scan checked), and `failed` counts only new failures.

An issue is one element failing one rule, grouped across pages as on a server ([issue-grouping.md](issue-grouping.md)): `occurrenceCount` elements on the `pages` listed. `kind` is `violation` or `needsReview`; `impact` is the most severe occurrence. A page's `status` is `completed`, `skipped` or `failed`, with `reason` and `problem` saying why. For a server scan, `source` is `server`, `server`, `projectId`, `scanId` and `scanStatus` are set, and `pages` is empty: the server lists the pages. Fields without a value are left out.

### HTML report

One file without scripts or outside resources: the address, rules and screen sizes, a summary by severity and the result, each failure and each result that needs review with its rule, success criteria, pages and an example element, and a table of the pages with their status. Headings, lists and a captioned table give it its structure; severities and statuses are words. It follows the reader's light or dark setting. Like the server's reports, it says that automated rules find only part of the problems and is not a statement of conformance.

## In CI

```yaml
# GitHub Actions: check the site the job started on port 3000
- run: |
    docker run --rm --network host -v "$PWD:/work" --user "$(id -u):$(id -g)" \
      ghcr.io/tahsingokalp/eqlio-cli scan http://localhost:3000/ --crawl --max-pages 30 \
      --fail-on serious --html accessibility.html --json accessibility.json
- uses: actions/upload-artifact@v4
  if: always()
  with:
    name: accessibility
    path: accessibility.*
```

A ready GitHub Action and a GitLab CI template, with examples for a build directory, a site the job starts and a preview deployment, are described in [ci.md](ci.md).

## Baseline: fail only on new issues

```sh
eqlio scan ./dist --baseline accessibility-baseline.json --update-baseline   # accept today's failures
eqlio scan ./dist --baseline accessibility-baseline.json                     # fail only on new ones
```

With `--baseline`, a failure listed in the file is known and does not count for `--fail-on`; a failure that is not listed is new. The summary, the reports and the JSON say which is which: the summary names each failure `new` or `known` and lists new ones first, the HTML report and the Markdown summary list them under separate headings, and in the JSON each issue has `"new": true` or `false` and `baseline` gives the counts. Failures in the baseline that the scan did not find are counted as no longer found: fixed, or on pages this scan did not check.

Failures are matched by their fingerprint, the same one a server uses to tell whether a scan found an issue again: the rule and the element, described by its position in the page and its markup without the parts that change from load to load ([issue-grouping.md](issue-grouping.md)). The page's address is not part of it, so a preview deployment at a new address matches the same baseline; an element that moves elsewhere in the page, or whose markup changes, counts as new. For a server scan the fingerprints come from the server's export, so a baseline written from a local scan and one from a server scan of the same pages match.

`--update-baseline` writes the scan's failures to the file, creating it when it does not exist, and the exit code then reports only whether the scan could run (0 or 2): writing a baseline accepts the failures in it. When no page could be checked, the file is left as it was. The file is meant to be committed with the site:

```json
{
  "format": "eqlio-baseline",
  "version": 1,
  "issues": [
    { "fingerprint": "cc462bbc…", "ruleId": "image-alt", "impact": "critical", "page": "/about", "selector": "img" }
  ]
}
```

Only `fingerprint` is compared; the rule, severity, page path and selector are there for people reading the file or a diff. Entries are sorted by fingerprint, so the file only changes when the failures do. Instead of a baseline file, `--baseline` also takes the JSON results of an earlier scan (`--json`); its failures are the baseline. Results that need review are never part of a baseline, as they never change the exit code.

## Pull request comments

```sh
eqlio scan ./dist --baseline accessibility-baseline.json --comment comment.md --report-url "$RUN_URL"
eqlio comment comment.md --github --pr 42        # or --gitlab in a merge request pipeline
```

`--comment` writes a comment for a pull or merge request. Its heading counts the new, fixed and remaining failures; a table gives them by severity; the first new failures follow with their rule (linked to its description), success criteria, number of elements and pages, and the element with its HTML; then the fixed ones, and a link to `--report-url` (without one, the comment says the report is in the job's artifacts). A failure counts as fixed when the baseline lists it and the scan checked its page without finding it (`/about`, `/about.html` and `/about/index.html` count as one page); one on a page the scan did not check is only counted, as not checked. Without a baseline the comment lists every failure.

A page's HTML is shown only inside a fenced code block, longer than any run of backticks in it, without control characters and cut to 400 characters and 8 lines, so markup from a page is never rendered; rule names and other text have Markdown and HTML characters escaped. The comment stays under 60,000 characters (GitHub takes up to 65,536): when it would be longer, it lists fewer failures and says so.

The comment's first line is a hidden marker, `<!-- eqlio-pr-comment -->`. `eqlio comment <file>` looks for an earlier comment that starts with it and updates that one, or posts a new comment, so a request keeps one comment however often its pipeline runs:

| | `--github` | `--gitlab` |
|---|---|---|
| Token | `GITHUB_TOKEN` | `EQLIO_GITLAB_TOKEN` (a project access token with the `api` scope) |
| Repository or project | `GITHUB_REPOSITORY`, or `--repo owner/name` | `CI_PROJECT_ID`, or `--project` |
| Request | `--pr`, or the event file of GitHub Actions | `CI_MERGE_REQUEST_IID`, or `--merge-request` |
| API | `GITHUB_API_URL`, or `https://api.github.com` | `CI_API_V4_URL` |

`--api-url` and `--token-env` override the API address and the token's variable. Without a request number or a token, or when the API refuses the token (401 or 403, as for a pull request from a fork), nothing is posted and the exit code is 0; the exit code is 2 when the file cannot be read, is not a comment written by `--comment`, or the API fails otherwise. The token is read from the environment only, never from the command line. See [ci.md](ci.md#pull-request-comments) for the GitHub Action and the GitLab template, and for permissions.
