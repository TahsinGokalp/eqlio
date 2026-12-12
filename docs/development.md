# Development

## Layout

| Path | What it is |
|---|---|
| `src/Eqlio.Core` | Entities, database context and migrations, shared service setup |
| `src/Eqlio.Scanner` | Opens pages in a browser (Playwright) and runs the rule engine (axe-core) |
| `src/Eqlio.Api` | HTTP API; also serves the built web interface |
| `src/Eqlio.Worker` | Background worker that runs queued scans (Hangfire) |
| `src/Eqlio.Cli` | The `eqlio` command-line tool: scans without a database (`Eqlio.Scanner/Standalone`) or through a server's API ([cli.md](cli.md)) |
| `ci` | The GitHub Action and the GitLab CI template that run the command-line tool in other projects' pipelines ([ci.md](ci.md)); `tests/action` holds the site and baseline CI checks the action against |
| `toolbar` | Visitor toolbar: one dependency-free script a site adds for its visitors, built and tested on its own ([toolbar.md](toolbar.md)) |
| `web` | Web interface: Vue, TypeScript, Vite, vue-router, vue-i18n (English, Turkish, German, French, Spanish, Italian, Dutch, European Portuguese, Polish; [languages.md](languages.md)), shadcn-vue components on Tailwind CSS |
| `tests/Eqlio.Tests` | Unit tests, and API integration tests that start a PostgreSQL container (Docker required) |
| `docker`, `compose.yml`, `compose.build.yml` | Container images and the production Compose stack, which pulls the published images; `compose.build.yml` builds them from source instead ([install.md](install.md)) |
| `compose.dev.yml` | A Compose stack for development, with a fixed database password and no limits |
| `scripts` | Backup and restore of an installation ([install.md](install.md#backups)) |
| `tests/install` | Checks of the Compose stack: offline start and scan, backup and restore into a new installation |

The API and the worker are separate images. The worker carries the browser, so it is the large one. `docker/cli.Dockerfile` builds the command-line tool's image, which carries the same browser.

## Run with Docker

For an installation, follow [install.md](install.md). For development, `compose.dev.yml` starts the same images with a fixed database password and without the production limits:

```sh
EQLIO_PORT=8080 docker compose -f compose.dev.yml up -d --build
docker compose -f compose.dev.yml down -v   # when done
```

Open <http://localhost:8080>. The port is bound to localhost only. On the first visit the interface asks you to create the administrator account.

## Run locally

Requirements: .NET 11 SDK, Node.js 22 or newer, PostgreSQL 17.

```sh
# database (any PostgreSQL works; this matches the development settings)
docker run -d --name eqlio-db -p 5432:5432 \
  -e POSTGRES_DB=eqlio -e POSTGRES_USER=eqlio -e POSTGRES_PASSWORD=eqlio postgres:17-alpine

# browser for the scanner, once
dotnet run --project src/Eqlio.Worker -- install-browsers

# three terminals
dotnet run --project src/Eqlio.Api      # http://localhost:5080
dotnet run --project src/Eqlio.Worker
npm --prefix web install && npm --prefix web run dev   # http://localhost:5173
```

## Checks

```sh
dotnet build Eqlio.slnx
dotnet test Eqlio.slnx
npm --prefix web test
npm --prefix web run build
npm --prefix toolbar test
npm --prefix toolbar run build
```

The crawl tests in `tests/Eqlio.Tests/Crawling` run whole scans in a real browser against a small site with fixed HTML that the tests start on the loopback interface. They need the scanner's browser once: `dotnet run --project src/Eqlio.Worker -- install-browsers` (or, without installing system packages, `tests/Eqlio.Tests/bin/Debug/net11.0/.playwright/node/linux-x64/node tests/Eqlio.Tests/bin/Debug/net11.0/.playwright/package/cli.js install --only-shell chromium`).

`tests/install/offline-check.sh` and `tests/install/backup-check.sh` check the production Compose stack, with the images built from source (`compose.build.yml`): the first starts it on a network without any route outside and scans a test site there, the second backs up one installation and restores it into a new one ([install.md](install.md#checking-an-installation)). `tests/install/embed-check.sh` starts the API from `compose.yml`, takes the embed code that loads the visitor toolbar from the installation, and runs the toolbar's embed check with it on a page of another origin ([toolbar.md](toolbar.md)). `tests/install/helm-lint.sh` lints and renders the Helm chart (CI runs it), and `tests/install/helm-check.sh` installs, upgrades and scales it in a local kind or k3d cluster ([install.md](install.md#checking-the-chart)).

Continuous integration (`.github/workflows/ci.yml`) runs on every pull request and on pushes to `develop` and `main`. It restores `Eqlio.slnx` in locked mode, builds it in Release mode, installs the scanner's browser and runs the tests; installs the web dependencies with `npm ci`, tests and builds the web interface and checks every page in a real browser (in four parallel parts); tests and builds the visitor toolbar (within its size budget) and checks it in Chromium and Firefox; builds the API, worker and command-line images from `docker/api.Dockerfile`, `docker/worker.Dockerfile` and `docker/cli.Dockerfile` without pushing them; runs the GitHub Action from `ci/github-action` with the command-line image against `tests/action/site` (a build directory with only the baseline's failure passes, a page with a new failure fails, a site started on localhost is reached); and runs the three Compose checks above and the end-to-end test with those images. NuGet packages, npm downloads and Docker layers are cached between runs: the image job writes the layer cache, and the Compose and end-to-end jobs build from it (`.github/actions/images`) and set `EQLIO_PREBUILT=1` so the scripts use those images instead of building again. In the worker image the browser is installed before the application is copied in, so its layer is only built again when the Playwright package changes.

Releases (`.github/workflows/release.yml`): pushing a tag `vX.Y.Z` publishes the API, worker and command-line images to the GitHub Container Registry as `ghcr.io/tahsingokalp/eqlio-api`, `ghcr.io/tahsingokalp/eqlio-worker` and `ghcr.io/tahsingokalp/eqlio-cli`, tagged `X.Y.Z`, `X.Y` and `latest`; a pre-release tag such as `v0.2.0-rc.1` is published under its own tag only. The workflow can also be run by hand with a version: with "check" on (the default) it builds the selected branch and pushes to the separate `eqlio-check-api` and `eqlio-check-worker` packages, to check the workflow without touching the published images; with "check" off it publishes the tagged version `vX.Y.Z` again. Newly created packages may be private; make `eqlio-api`, `eqlio-worker` and `eqlio-cli` public in the package settings after the first release. The same workflow packs the command-line tool as a .NET tool package (`Eqlio.Cli.X.Y.Z.nupkg`) with the version of the tag and keeps it as a workflow artifact; on a tag push it is also attached to the GitHub release of that tag, if one exists.

NuGet restores from the `packages.lock.json` file next to each project (`RestorePackagesWithLockFile` in `Directory.Build.props`); CI and the images restore with `--locked-mode`, which fails when a lock file is out of date. After changing a package reference, run `dotnet restore Eqlio.slnx` and commit the changed lock files.

A failing step marks the pull request as failed.

## Web interface

| Path in `web/src` | What it is |
|---|---|
| `components/ui` | shadcn-vue components, copied into the repository as source (see below) |
| `components/shell`, `layouts` | The panel shell: side menu, top bar (language, theme, account menu), skip link |
| `components/form/FormField.vue` | A labelled field with hint and error, wired with `aria-describedby` and `aria-invalid` |
| `components/form/ChoiceGroup.vue` | Radio buttons or checkboxes in a fieldset with a legend, hint and error |
| `pages` | One component per page; each starts with `PageHeading` |
| `router` | Routes and the guard: first-run setup while no account exists, otherwise sign-in for every page but the sign-in page |
| `locales/<language>/<area>.json` | Messages, one file per area (`common`, `ui`, `shell`, `auth`, `projects`, `scans`, `results`, `issues`, `help` …); the file name is the key prefix |
| `help/rules/<language>/<rule id>.md` | Rule help pages, one Markdown file per rule and language, bundled into the interface ([rule-help.md](rule-help.md)) |
| `help/guides/<language>/<guide>.md` | Guides by role for developers, designers and content editors, bundled into the interface ([guides.md](guides.md)) |
| `guided/tests.json` | The guided tests' steps and the criteria each checks, also built into the server; their wording is in `locales/<language>/guided.json` ([guided-tests.md](guided-tests.md#content-as-plain-files)) |
| `workspace/steps.json` | The audit workspace's test steps of every A and AA criterion and the tools each uses, also built into the server; their wording is in `locales/<language>/auditSteps.json` ([audit-workspace.md](audit-workspace.md#content-as-plain-files)) |
| `rules` | Rule names and descriptions in the interface language: Eqlio's Turkish translation of the rule engine (`locales/tr.json`), the engine's German texts (`locales/engine/de.json`) and Eqlio's corrections to them (`locales/de.json`); the reports read the same files ([rule-help.md](rule-help.md#rule-names-and-descriptions)) |
| `style.css` | Tailwind CSS and the light and dark theme colours |

After a page change the document title is updated and focus moves to the page's `h1`, so keyboard and screen reader users start at the new content.

### Components

The components in `components/ui` come from shadcn-vue (MIT licence) and are ours to change. Add one with:

```sh
cd web
npx shadcn-vue@latest add <component>
```

The command may rewrite imports of `@/lib/utils` to a package called `cn` and add packages to `package.json`; undo that. Before using a new component, check it against WCAG 2.2 AA:

- focus rings use `ring-ring` at full strength and `outline-hidden` (not `outline-none`), so a real outline appears in forced colour modes; menu items show an outline when highlighted, not only a background change
- text and control colours come from the theme tokens, not from lowered opacity such as `text-muted-foreground/70`
- interactive targets are at least 24 by 24 pixels
- built-in English text (for example a hidden "Close" label) goes through `t()`

### Theme colours

Every text and control colour pair is measured in `src/styles/theme.test.ts`: text needs 4.5:1, field borders and focus rings 3:1, in both themes. The test names show the measured ratios (`npx vitest run src/styles/theme.test.ts --reporter=verbose`). Decorative separators are listed but not required to meet 3:1.

The panel's theme colour is chosen under **Appearance**, for the whole installation, and stored in the database. `src/lib/palette.ts` turns one colour into the tokens `--primary`, `--primary-hover`, `--primary-active`, `--primary-foreground` and `--ring` (and their side menu twins) for both themes:

- in the light theme the colour is used as it is; hover and pressed states are darker tones of it
- the dark theme gets the lightest tone of the same hue that reaches 4.5:1 (with a small margin) against every dark surface it is used as text on; hover and pressed states are lighter still
- a darker tone in the light theme and a lighter one in the dark theme only raise the contrast, so the derived tones keep what the colour itself passes

The app writes the tokens into a `<style>` element at run time, so no rebuild is needed. `style.css` carries the default palette (indigo) so the first paint is right, and the last colour seen is kept in `localStorage` for the next load. The colour is loaded again whenever the tab comes back into view, so a change made in another session shows without a reload. Light or dark stays a choice of each browser.

A custom colour must reach 4.5:1 against the light theme's surfaces (white, the side menu and the muted grey) and with white text on it; the API checks the same rule (`AppearanceRules`). If it does not, the interface offers the nearest tone of the same hue and chroma that does. The status and severity colours (`destructive`, `success`) do not follow the theme colour, and statuses and severities are always named in text.

`src/lib/palette.test.ts` checks every ready palette, and a set of custom colours, in both themes; the browser check below runs axe on the main pages in every palette and in both themes. To add a palette, add it to `paletteIds` and `paletteColors` in `palette.ts`, to `AppearanceRules.Palettes` and `AppearanceRules.PaletteColors` in the API (reports use the colour too; a test compares the two lists) and to the three `appearance.json` files.

### Tests

`npm test` runs Vitest in jsdom: page and flow tests, axe-core on every page in the light and dark theme, the contrast test, and a check that every language has exactly the English keys and that every key used in the code exists.

jsdom has no layout, so colour contrast, target size, reflow and focus visibility are checked in a real browser by a second script. It serves the built interface against a fake API, then checks every page and open menu or dialog in both themes at 1280 px, at 320 px and at 200 % zoom: axe-core with all WCAG A and AA rules, no sideways scrolling, and a visible focus indicator on every element reached with Tab. At 320 px and 200 % zoom a table may not scroll sideways inside its box either: narrow tables hide their secondary columns and show those values under the first cell. The issue list is the exception: its sortable columns need the two-dimensional layout, so its table is marked `data-two-dimensional` and scrolls within its box.

```sh
cd web
npx playwright-core install chromium   # once
npm run build
npm run check:browser -- ../screenshots   # the directory for screenshots is optional
```

`ONLY=<regular expression>` checks only the page states whose name matches, for example `ONLY=^project npm run check:browser`. `SHARD=<k>/<n>` checks every n-th page state starting with the k-th; CI runs the whole set in four parts at once.

### End-to-end test

`tests/e2e` runs the whole first-release scenario in a real browser against a clean installation, once in each interface language:

1. first-run setup and an AI provider (`tests/e2e/fake-ai.mjs`, an OpenAI-compatible fake that streams fixed answers);
2. a project for a small test site (`tests/e2e/site`), a site scan at both screen sizes;
3. the issue list with its filters, a status change with a note;
4. an AI explanation and a fix suggestion, checked by the worker before it is shown;
5. an HTML and a PDF report in that language, CSV and JSON export;
6. an API token: a scan, its issues and the CSV export through the API, then the token revoked;
7. the toolbar's embed code on a page of another origin;
8. every page again with the scenario's data at 320 px in the dark theme, at 200 % zoom and at desktop width in the dark theme, with reduced motion: no sideways scrolling, and every element reached with Tab shows a focus indicator and is not covered by another element.

On every page on the way it checks the document language, that no message key is shown instead of text, and runs axe-core with all WCAG 2.0 to 2.2 A and AA rules and best practices: a single violation fails the test.

```sh
tests/e2e/run.sh            # builds, starts compose.dev.yml with compose.e2e.yml, runs, removes everything
KEEP=1 tests/e2e/run.sh     # leaves the stack running afterwards
```

The Playwright runner runs in its own container on the Compose network, so nothing is published on the host. The report is written to `tests/e2e/report`, traces of failed steps to `tests/e2e/results`. CI runs it on every push and pull request.

## Scan targets and internal networks

The worker opens every address a user submits from inside your network, so by default it refuses addresses that are not on the public internet:

- loopback (`127.0.0.0/8`, `::1`) and names such as `localhost` and `*.localhost`
- private networks (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `100.64.0.0/10`, IPv6 `fc00::/7`)
- link-local addresses, including the cloud metadata address (`169.254.0.0/16`, `fe80::/10`)
- other reserved, documentation, multicast and broadcast ranges, and IPv6 forms that embed one of the above (IPv4-mapped, NAT64, 6to4); the IPv4-translated range (`::ffff:0:0:0/96`) is refused as a whole

Only `http` and `https` addresses are scanned. Each scan runs with its own small proxy on the worker's loopback interface, and the browser sends all of its traffic through it. The proxy resolves each host name itself, checks every address the name resolves to, and connects only to the addresses it checked. The check therefore also covers redirects, requests the page makes on its own (images, scripts, `fetch`, WebSocket) and names that change their answer between lookups. WebRTC is limited to proxied connections.

If the page you asked for, or a page it redirects to, is refused, the scan fails with a message naming the address. A refused image or script inside an allowed page does not fail the scan; it is logged by the worker and the page is scanned without it.

To scan your own intranet sites, list them in `Scanner:AllowedPrivateTargets`. Each entry is one of:

| Entry | Allows |
|---|---|
| `intranet.example.org` | That host name, whatever it resolves to, including loopback and the cloud metadata address |
| `*.corp.example.org` | Every name under that domain, whatever they resolve to |
| `10.20.30.40` or `fd00::5` | That address |
| `10.20.0.0/16` or `fd00::/8` | Every address in that network |

Set it in the worker's `appsettings.json` as a list, or with an environment variable as one comma-separated value, for example in a Compose override:

```yaml
services:
  worker:
    environment:
      Scanner__AllowedPrivateTargets: intranet.example.org,10.20.0.0/16
```

The API reads the same setting for [webhook](webhooks.md#addresses-on-the-internal-network) addresses, which pass the same check; the production Compose stack gives `EQLIO_ALLOWED_PRIVATE_TARGETS` to both. Allow only what you need: an allowed entry is reachable for every user who can start a scan or add a webhook. An invalid entry stops the worker and the API at start-up.

A name entry trusts the name's DNS answers: whoever can change them can point the name at `127.0.0.1`, at the worker's own network or at `169.254.169.254`, and the worker will scan it. List only names whose DNS your organisation controls, and prefer address or network entries when the addresses are known, because those allow exactly the addresses listed.

## Database migrations

```sh
dotnet tool restore
dotnet ef migrations add <Name> -p src/Eqlio.Core -s src/Eqlio.Api -o Data/Migrations
```

Migrations are applied when the API starts, and only forwards. A migration that rewrites or moves existing data (an `UPDATE`, a dropped or renamed column, data moved between tables) must be listed in the [migration notes](install.md#migration-notes), because it cannot be undone without a backup.

## API

Apart from the health check, first-run setup, sign-in, the session state and the theme colour, every `/api` endpoint needs a signed-in user or an [API token](#api-tokens) and answers `401` otherwise. Errors are answered as problem details (RFC 9457, `application/problem+json`); invalid input as validation problem details with an `errors` object by field.

The OpenAPI description of every endpoint, with its parameters, answers and error shapes, is at `/openapi/v1.json`. The interface lists it under **API access**. It can be read without signing in: it describes the same endpoints as the public source code and holds no data of the installation.

| Method | Path | Purpose |
|---|---|---|
| `GET` | `/api/session` | Whether first-run setup is still needed, and the signed-in user. Also issues the request token (see below). Public. |
| `POST` | `/api/setup` | Create the first administrator and sign in. Body: `{ "email", "password" }`. Public; answers `409` once any account exists. |
| `POST` | `/api/auth/login` | Sign in. Body: `{ "email", "password" }`. Public. |
| `POST` | `/api/auth/logout` | Sign out |
| `POST` | `/api/auth/password` | Change the password. Body: `{ "currentPassword", "newPassword" }`. Not with an API token (`403`) |
| `GET` | `/api/tokens` | The user's API tokens, newest first, without their secrets. Session only |
| `POST` | `/api/tokens` | Create an API token (`201`). Body: `{ "name", "expiresInDays", "scope" }`; `expiresInDays` is 7, 30, 90 or 365 (left out or `null`: does not expire), `scope` is `read` or `readWrite` (the default). The answer carries `secret`, shown only this once. Session only |
| `DELETE` | `/api/tokens/{id}` | Revoke an API token (`204`). Session only |
| `GET` | `/api/appearance` | The panel's theme colour: `{ "palette": "indigo", "customColor": null }`. Public, so the sign-in page shows it too |
| `PUT` | `/api/appearance` | Set the theme colour. Body: `{ "palette": "teal" }`, or `{ "palette": "custom", "customColor": "#7a1fa2" }`; a custom colour needs 4.5:1 against the light theme's backgrounds (see [Theme colours](#theme-colours)) |
| `GET` | `/api/storage` | Storage use of the database, the files and each project, the retention rules and the latest removals of scan data ([retention.md](retention.md)) |
| `PUT` | `/api/storage/retention` | Set the installation's retention rule. Body: `{ "keepScans": 20, "keepDays": null }` |
| `POST` | `/api/storage/clean-up` | Apply the retention rules now, as the nightly clean-up does |
| `PUT` | `/api/projects/{id}/retention` | Give a project its own retention rule, or `{ "followInstallation": true }` |
| `DELETE` | `/api/projects/{id}/scans` | Delete every finished scan of a project with its results; issues stay, and scans of a completed audit are kept |
| `GET` | `/api/projects` | All projects, by name, each with its number of scans, its latest scan and its `score` (as in `GET /api/projects/{id}`) |
| `POST` | `/api/projects` | Create a project. Body: see [Projects](#projects); `409` when another project has the name |
| `GET` | `/api/projects/{id}` | One project with its settings and its `score`, taken from its latest finished scan that checked a page |
| `PUT` | `/api/projects/{id}` | Replace a project's name, home address, language and settings. Same body as create |
| `PUT` | `/api/projects/{id}/schedule` | Set or turn off the project's scan schedule ([Scheduled scans](scheduled-scans.md)) |
| `GET`, `PUT` | `/api/projects/{id}/alerts` | The project's alert e-mail rules: recipients, new issues from a severity, failed scans, a score drop ([Alerts by e-mail](alerts.md)) |
| `GET`, `POST` | `/api/projects/{id}/webhooks` | The project's webhooks and chat channels; add one ([Webhooks](webhooks.md#api), [Chat notifications](chat-notifications.md#api)) |
| `PUT`, `DELETE` | `/api/projects/{id}/webhooks/{webhookId}` | Change or remove a webhook |
| `POST` | `/api/projects/{id}/webhooks/{webhookId}/test` | Send a test event now and answer with the delivery |
| `GET` | `/api/projects/{id}/webhooks/{webhookId}/deliveries` | The webhook's 50 most recent deliveries |
| `GET`, `PUT`, `DELETE` | `/api/settings/mail` | The mail server alerts are sent through; the password is never sent back ([Alerts by e-mail](alerts.md#the-mail-server)) |
| `POST` | `/api/settings/mail/test` | Send a test message. Body: `{ "to", "language" }` |
| `GET`, `POST` | `/api/projects/{id}/flows` | The project's user flows: a sign-in flow and journeys ([User flows](user-flows.md#api)) |
| `GET`, `PUT`, `DELETE` | `/api/projects/{id}/flows/{flowId}` | One user flow with its latest run; replace or delete it. Secret values are never sent back |
| `POST` | `/api/projects/{id}/flows/{flowId}/run` | Run a user flow as a scan of its own |
| `GET`, `POST` | `/api/projects/{id}/audits` | The project's manual audits; start one ([Audits](audits.md#api)) |
| `GET` | `/api/projects/{id}/audits/{auditId}/guided/` | The audit's guided tests and their progress per page ([guided-tests.md](guided-tests.md#api)) |
| `GET`, `PUT`, `POST` | `/api/projects/{id}/audits/{auditId}/guided/{test}`, `/answers`, `/apply` | One guided test on a page with the scanned page's contents; answer a step or item; record the results in the checklist |
| `GET`, `POST`, `PUT`, `DELETE` | `/api/projects/{id}/audits/{auditId}/statements`, `/statements/{statementId}` | Accessibility statements drafted from a completed audit ([statements.md](statements.md#api)) |
| `GET` | `/api/projects/{id}/audits/{auditId}/review` | An audit against the Turkish Level A checklist: answers, commission and tests ([turkey-checklist.md](turkey-checklist.md#api)) |
| `GET`, `PUT`, `DELETE` | `/api/projects/{id}/audits/{auditId}` | An audit with its page sample; change or remove it |
| `POST`, `PUT` | `/api/projects/{id}/audits/{auditId}/sample/suggestion`, `/sample` | Suggest a sample from the latest scan; replace the stored sample |
| `POST` | `/api/projects/{id}/audits/{auditId}/sample/freeze` | Freeze the sample, so later changes are recorded |
| `DELETE` | `/api/projects/{id}` | Delete a project together with all of its scans and their results |
| `GET` | `/api/projects/{id}/scans` | The project's 50 most recent scans |
| `GET` | `/api/projects/{id}/trend` | The project's finished scans that checked a page, oldest first, each with its score, counted issues by severity and new, back again and fixed issues; `?from=` and `?to=` limit the period ([Trends](trends.md)) |
| `POST` | `/api/projects/{id}/scans` | Queue a scan. Body: `{}` scans the whole site from the home address; `{ "url": "https://example.com/contact" }` scans only that page (it must be on the same host); add `"mode": "site"` to crawl from that page instead |
| `GET` | `/api/scans` | The 50 most recent scans of all projects. Each scan summary carries its `score` (see [Accessibility score](score.md)) |
| `GET` | `/api/scans/{id}` | One scan with its screen sizes (`viewports`), the number of pages checked (`checkedPageCount`) and what changed since the scan before (`comparison`, see [Scan comparison](scan-comparison.md)). Its pages and findings are read with the three requests below |
| `GET` | `/api/scans/{id}/comparison` | New, back again, fixed and recurring issues since the scan before, or since another scan of the project (`?with=`), up to `?limit=` per group (see [Scan comparison](scan-comparison.md)) |
| `GET` | `/api/scans/{id}/pages` | The scan's pages in visiting order, a page at a time (`?page=`, `?pageSize=` from 1 to 200, default 50; answer `{ items, total, page, pageSize }`). Each page lists the screen sizes it was checked at; with `?viewport=desktop` or `mobile`, its `issueCount` counts only the elements that failed at that size |
| `GET` | `/api/scans/{id}/rule-groups` | The scan's findings counted by rule, most severe first: each rule with its success criteria, the screen sizes, and the numbers of elements and pages. Filters: `?kind=violation` or `needsReview`, `?pageId=`, `?viewport=`; `viewports` counts each screen size with the other filters. `?lang=tr` or `de` names the success criteria in that language |
| `GET` | `/api/scans/{id}/findings` | The scan's findings, one per element and page, with the page's address, a page at a time in the order found. Filters: `?rule=`, `?kind=`, `?pageId=`, `?viewport=`; paging and `?lang=` as above |
| `POST` | `/api/scans/{id}/cancel` | Stop a waiting or running scan (`202`); `409` if it has ended already |
| `DELETE` | `/api/scans/{id}` | Delete a scan with its pages, issues and screenshots (`204`). A running scan stops when its worker notices |
| `GET` | `/api/scans/{id}/issue-groups` | The scan's findings grouped by issue (see [Issue grouping](issue-grouping.md)), filtered, sorted and in pages (see [Issue lists](#issue-lists)) |
| `GET` | `/api/projects/{id}/issues` | The project's issues, each counted in the latest scan that found it. Same filters and shape as above |
| `GET` | `/api/scans/{id}/issue-groups/export`, `/api/projects/{id}/issues/export` | The whole filtered list as a CSV or JSON download (`?format=csv` or `json`), see [Issue export](export.md) |
| `GET` | `/api/issues/{id}` | One issue: its rule, success criteria, counts, the scans that found it, and its affected pages with their elements (see [Issue lists](#issue-lists)) |
| `PATCH` | `/api/issues/{id}` | Change an issue's status, its note, its review decision or several of them (see [Issue status](#issue-status) and [Needs review](#needs-review)); answers its status, note, decision and history |
| `POST` | `/api/issues/status` | Change the status, and optionally the note, of several issues, or their review decision. Body: `{ "ids": [1, 2], "status": "ignored", "note": "…" }` or `{ "ids": [1, 2], "review": "notProblem" }` |
| `POST` | `/api/scans/{id}/issue-groups/status`, `/api/projects/{id}/issues/status` | Change the status (and optionally the note) or the review decision of every issue the list's filters in the query string match, on every page of the list. Body: `{ "status": "ignored", "expected": 734 }`; answers `{ "matched": 734, "changed": 730 }` (see [Issue status](#issue-status)) |
| `GET` | `/api/scans/{id}/issues/{issueId}/screenshot` | The framed screenshot of an issue's element (`image/webp`); `404` if it has none |
| `GET` | `/api/scans/{id}/pages/{pageId}/screenshot` | The whole-page screenshot of a page, when the project asks for them |
| `GET` | `/api/wcag/criteria` | The success criteria of `?version=` (`2.0`, `2.1`, `2.2`; default `2.2`) and `?level=` (`A`, `AA`, `AAA`; default `AA`), each with its automation status and the rules that check it. `?lang=` as above |
| `GET` | `/api/rules` | The rules of the latest rule catalog with their severity and success criteria |
| `GET` | `/api/ai` | AI providers (without their keys), the model of each task, and whether any task is switched on (see [AI providers](#ai-providers)) |
| `GET` | `/api/ai/status` | `{ "enabled", "tasks": { "explain": true, "fix": false, "altText": false } }`: which tasks have a model |
| `POST` | `/api/ai/providers` | Add a provider (`201`). Body: see [AI providers](#ai-providers) |
| `PUT` | `/api/ai/providers/{id}` | Replace a provider's settings; the key is kept unless `apiKey` is given |
| `DELETE` | `/api/ai/providers/{id}` | Delete a provider (`204`); the tasks that used it are switched off |
| `POST` | `/api/ai/providers/{id}/test` | Test the connection: list the provider's models and, with `{ "model": "…" }`, ask that model for a one-word answer |
| `PUT` | `/api/ai/tasks` | Set the model of every task: `{ "explain": { "providerId", "model" }, "fix": null }`; a task left out or `null` is switched off |
| `POST` | `/api/issues/{id}/explanation` | Explain an issue in plain language with the model of the `explain` task, streamed as it is written (see [Issue explanations](#issue-explanations)) |
| `POST` | `/api/issues/{id}/fix` | Suggest a fix for an issue's element with the model of the `fix` task, checked with the same rule before it is shown (see [Fix suggestions](#fix-suggestions)) |
| `GET` | `/api/scans/{id}/alt-text` | The scan's images whose text alternative is missing or doubtful, with their suggestions (see [Alternative-text suggestions](#alternative-text-suggestions)) |
| `POST` | `/api/scans/{id}/alt-text` | Queue suggestions with the model of the `altText` task (`202`). Body: `{ "items": [{ "pageId", "selector" }], "lang", "confirmSignedIn" }` or `{ "all": true, … }` |
| `PUT` | `/api/alt-text/{id}/review` | Approve (`{ "review": "approved", "alt": "…" }`, the alternative optionally changed), reject or set back to draft |
| `GET` | `/api/alt-text/{id}/image` | The image as it was taken from the page and sent to the model (`image/jpeg`) |
| `GET` | `/api/scans/{id}/alt-text/export` | The approved alternatives as CSV |
| `GET`, `POST` | `/api/scans/{id}/ai-review`, `/api/scans/{id}/ai-review/plan` | The AI review of a scan: its findings, the number of requests a review would send, and starting one (see [AI review](ai-review.md#api)) |
| `POST` | `/api/mcp` | The [MCP server](mcp.md) for code agents (Streamable HTTP, API tokens only); exists only when `Mcp:Enabled` is set |
| `PUT`, `POST` | `/api/ai-review/findings/{id}/status`, `/api/ai-review/findings/{id}/issue` | Dismiss a finding or record it as an issue |
| `GET` | `/api/scans/{id}/summary?lang=` | The scan's stored AI summary in that language, whether the `summary` task has a model, and the languages a summary is stored in (see [Scan summaries](#scan-summaries)) |
| `POST` | `/api/scans/{id}/summary` | Write the scan's AI summary with the model of the `summary` task, replacing the stored one. Body: `{ "lang": "tr" }`. `409` `notConfigured` or `scanNotFinished`; `502` `failed` (the provider failed) or `unverified` (no answer passed the checks) |
| `GET` | `/api/scans/{id}/reports` | The scan's 20 latest reports and the project's report language (`defaultLanguage`), see [Scan reports](#scan-reports) |
| `POST` | `/api/scans/{id}/reports` | Queue a report of a finished scan (`202`). Body: `{ "lang": "tr", "detail": "summary", "includeSummary": true }`; the project's report language and `full` when left out ([reports.md](reports.md)). `409` while the scan waits or runs, and `noSummary` when `includeSummary` is set and no AI summary is stored in that language |
| `GET` | `/api/reports/{id}` | One report and its status |
| `GET` | `/api/reports/{id}/html`, `/api/reports/{id}/pdf` | Download a ready report; `404` until it is ready |
| `DELETE` | `/api/reports/{id}` | Delete a report and its files (`204`) |
| `GET` | `/api/ai/usage` | Requests, failures and tokens per provider, task and model over the last `?days=` (1 to 365, default 30), and the 20 latest requests |
| `GET` | `/healthz` | Health check |
| `GET` | `/openapi/v1.json` | The OpenAPI description. Public |

### Projects

A project is one website. Every scan belongs to a project, and scans can only be started under one. One installation serves one organisation, so there are no tenants or per-project permissions.

```json
{
  "name": "Example",
  "baseUrl": "https://example.com/",
  "defaultLanguage": "en",
  "settings": {
    "maxPages": 100,
    "useSitemap": true,
    "followLinks": true,
    "maxDepth": 10,
    "respectRobotsTxt": true,
    "requestDelayMs": 500,
    "includePatterns": ["/blog/*"],
    "excludePatterns": ["/admin/*"],
    "importantPatterns": ["/checkout/*"],
    "viewports": ["desktop", "mobile"],
    "fullPageScreenshots": false,
    "wcagVersion": "2.2",
    "wcagLevel": "AA",
    "concurrency": 2
  }
}
```

| Field | Rule | Default |
|---|---|---|
| `name` | 1 to 100 characters, unique (ignoring case); a name another project has is answered with `409` and `{ "code": "projectNameTaken" }`; the database holds a unique index on the lowered name, so two requests at the same time cannot both take it | required |
| `baseUrl` | A full `http` or `https` address without user name or password | required |
| `defaultLanguage` | The language of the project's reports: `en`, `tr`, `de` or `fr` | `en` |
| `settings.maxPages` | 1 to 10,000 | 100 |
| `settings.useSitemap` | Find pages in the site's sitemap | `true` |
| `settings.followLinks` | Find pages by following links | `true` |
| `settings.maxDepth` | 1 to 100 links away from the start page | 10 |
| `settings.respectRobotsTxt` | Leave out what the site's `robots.txt` disallows | `true` |
| `settings.requestDelayMs` | 0 to 60,000 milliseconds between two page requests of a scan | 500 |
| `settings.includePatterns`, `settings.excludePatterns` | Up to 50 each. A pattern is a path that starts with `/`, has no spaces and may use `*` for any characters; blank entries and duplicates are dropped | none |
| `settings.importantPatterns` | Up to 50, written as the include and exclude patterns. Issues on these pages get a higher priority ([Issue priority](issue-priority.md)); scans do not use them | none |
| `settings.viewports` | At least one of `desktop`, `mobile` (see [Screen sizes](#screen-sizes)) | both |
| `settings.fullPageScreenshots` | Also store a screenshot of each whole page (see [Screenshots](#screenshots)) | `false` |
| `settings.wcagVersion` | `2.1` or `2.2` | `2.2` |
| `settings.wcagLevel` | `A` or `AA` | `AA` |
| `settings.concurrency` | 1 to 10 pages at the same time | 2 |

A missing setting takes its default. Invalid values are refused with `400` and the errors per field, keyed as in the body (`name`, `baseUrl`, `settings.maxPages`, …).

The WCAG version and level choose which rules the engine runs (see [Rules and success criteria](#rules-and-success-criteria)).

A scan keeps a copy of the settings it was queued with, so changing the project does not change a scan that is waiting or running.

A project can also be scanned on a schedule, daily, weekly or monthly; see [Scheduled scans](scheduled-scans.md).

A project can hold sign-in details for a site that needs signing in (basic authentication, headers, cookies), set with `PUT /api/projects/{id}/authentication`; they are stored encrypted, sent only to the project's site and never sent back. See [Sites that need signing in](site-authentication.md). Signing in by the site's form, and pages reached only by clicking and typing, are covered by [user flows](user-flows.md): declarative steps run in the scan's browser.

When the projects were introduced, existing scans were moved into one project per site (scheme, host and port), named after the host and with the default settings.

### Site scans

A site scan starts at the home address (or the address given with `"mode": "site"`) and finds more pages in two ways, each switched on in the project settings:

- **Sitemap.** The sitemaps listed in `robots.txt`, or `/sitemap.xml` when none is listed. Sitemap index files are followed up to three levels and 50 files; gzip-compressed sitemaps are read too. Sitemap pages count as one link away from the start page.
- **Links.** The `href` of every `a` and `area` element of each checked page, after scripts have run.

With both switched off a site scan checks the start page only. A page scan never looks for other pages and does not read `robots.txt`, as it is the one address the user asked for.

Found addresses are kept only if they:

- are on the site: the same scheme, host and port as the start page, or as the address the start page redirects to (for example from `http` to `https`, or to `www.`);
- do not end in the extension of a file that is not a page (`.pdf`, `.zip`, images, media, `.css`, `.js` and so on);
- match an include pattern, if there are any, and no exclude pattern (the start page is always checked, so its links can be followed);
- are allowed by `robots.txt`, unless that is switched off;
- are no further than the link depth.

Addresses are normalised before they are compared: the fragment is dropped, the host lower-cased, the default port and an empty query removed, and tracking parameters (`utm_*`, `gclid`, `fbclid`, `msclkid` and similar) dropped. Each address is visited once. When the page limit is reached, further addresses are ignored and the scan is marked with `limitReached`.

Each page gets its own result: `completed` with its title, HTTP status and issues, `failed` (HTTP error status, refused address, did not load) or `skipped` (not allowed by `robots.txt`, not HTML, redirects to another site or to a page the scan has already). Pages left out by `robots.txt` are listed, up to as many as the page limit, so the result shows why they are missing; they are not counted as scanned pages. A scan is `completed` when at least one page was checked, otherwise `failed` with the first page's reason.

**Problems as codes.** Why a scan failed or was interrupted, and why a page failed or was skipped, is stored as a code with named values (`problem`: `{ "code": "hostNotFound", "args": { "host": "intranet.example" } }`), so the interface shows it in its own language. The codes are listed in `src/Eqlio.Core/Scans/ScanProblem.cs` with their English text, and each has a message under `results.problem` in the web locales (`ScanProblemTests` checks every language). The English text stays in `error` for older clients and logs. A code the interface does not know, and a result stored before the codes, is shown as a general message with the details (the `detail` value, or the English `error`). A new code needs its English text in `ScanProblem.Message` and a message in every locale file.

The worker is polite to the site it scans:

- `robots.txt` is read once per site and followed as RFC 9309 describes: the group for `Eqlio` applies, otherwise the `*` group; the longest matching rule wins; a missing file (`4xx`) allows everything; a server error or an unreachable file allows nothing. A `crawl-delay` longer than the project's wait is used instead, up to 30 seconds.
- Page requests of one scan start at least the project's wait apart, and at most as many pages as the concurrency setting are open at once.
- Requests carry a Chrome User-Agent with `Eqlio/<version>` and a link to this repository appended; the mobile screen size sends a Chrome for Android one. Set `Scanner:UserAgent` to replace both, or `Scanner:MobileUserAgent` to replace only the mobile one. `robots.txt` and sitemaps are always read with the desktop one.
- `robots.txt` and sitemaps are fetched through the same filtering proxy as the browser, so the internal-network rules below apply to them and to their redirects too.
- Documents linked from the pages (PDF and office files) are not visited; after the last page the worker asks only for their headers, and for the first bytes of each PDF, through the same proxy and wait ([documents.md](documents.md)).
- Links on the pages are checked after the documents, each address once, through the same proxy; links to other sites wait their turn per host ([broken-links.md](broken-links.md)).
- Video, audio and embedded players are read from the page's DOM only; no player, service, caption file or media file is asked anything for the media list ([media.md](media.md)).

Progress is in the scan summary: `pageCount` (pages found so far that the scan visits) and `pagesDone` (of those, the ones visited). The interface shows it and updates every two seconds while a scan runs.

**Cancelling.** `POST /api/scans/{id}/cancel` closes a waiting scan at once. A running scan checks for the request every second, stops the pages it is loading and ends as `cancelled`; pages checked until then keep their results.

**Worker restarts.** Every page found is stored before it is visited, so the stored pages are the scan's queue. The worker running a scan renews a heartbeat every 15 seconds.

- When the worker shuts down cleanly, it puts the scan back to `pending` and the job runs again when a worker starts; pages that were being checked are checked again, finished pages are not.
- When a worker stops without shutting down (killed, crashed), the scan's heartbeat goes stale. After 90 seconds any worker queues it again and it resumes the same way.
- A scan that has been started or resumed five times ends as `interrupted`, keeping its results.

Two workers never run the same scan: a worker can only take over a scan that is waiting or whose heartbeat is stale.

To keep the browser's memory in check, each set of concurrent pages runs in its own browser context, every page is closed after it is checked, and a context is replaced after 25 pages (`Scanner:PagesPerBrowserContext`).

### Screen sizes

Each page is checked at every screen size the project chooses, one after the other in the same browser slot:

| Size | Viewport | Device |
|---|---|---|
| `desktop` | 1280 × 800 | Mouse, Chrome User-Agent |
| `mobile` | 390 × 844, pixel ratio 2 | Phone: mobile layout, touch input, Chrome for Android User-Agent |

So a menu shown only on phones, or a layout that changes at a breakpoint, is checked as phone users see it. A page without `<meta name="viewport">` is laid out by the mobile browser at its default width of 980 pixels, as on a real phone. Each size counts as one page request for the wait between requests, so a scan with both sizes takes about twice as long.

- The first size (desktop when chosen) decides the page's result: its status, redirects and title. The other sizes are checked only when it was checked. If the page fails at another size, it keeps the results of the sizes that worked, `viewports` on the page lists those, and `viewportProblems` on the page names each size that failed with its `problem` (the page's `error` says the same in English). The results page shows the reason under the page's result.
- Links found at every size are followed, so pages reachable only from a phone menu are found too.
- An element that fails the same rule at several sizes (same result kind, rule and selector) is stored as one issue listing those sizes, with the more severe impact of the two. Issue counts therefore count it once.
- Scans stored before the mobile size was checked keep their results as found at desktop size.

The results page has a screen size filter next to the page filter, and each element says the sizes it was found at.

### Screenshots

After the rule engine has checked a page, the worker takes a screenshot of each failing or undecided element, so the results show where on the page it is:

- The element is scrolled to the middle of the viewport, framed with a magenta border with a white and a dark edge, and cropped with about 96 CSS pixels of its surroundings, at most the size of the viewport. Elements fixed to the viewport (such as sticky headers) are framed where they show.
- Screenshots are WebP, in CSS pixels (a phone's pixel ratio does not double them), encoded by the browser itself.
- No screenshot is taken of an element that is not visible (hidden, fully transparent, or outside the page), has no width or height, or cannot be found again by its selector (for example inside a frame or shadow root). The issue then says why (`screenshotSkip`: `hidden`, `zeroSize`, `notFound`), and so it does when the limits below were reached (`limit`, `tooLarge`) or taking the screenshot failed (`failed`).
- An element found at several screen sizes keeps the screenshot of the first size it was taken at.
- With `settings.fullPageScreenshots`, each checked page also gets one screenshot of the whole page at the first screen size, cut off at 8,000 CSS pixels.

The results page shows each element's screenshot under its HTML, with a text alternative that names the element's selector and the rule it fails, or the reason it has none. A page with a whole-page screenshot links to it from the page table. A finished scan can be deleted from its results page.

Limits, set in the worker's `Scanner` configuration section:

| Setting | Default | Meaning |
|---|---|---|
| `ScreenshotsPerRule` | 5 | Element screenshots per rule, page and screen size; failures are taken before undecided results. `0` takes none |
| `ScreenshotMaxBytes` | 524288 | Largest file kept. A larger one is taken again at quality 40, then dropped |
| `ScreenshotQuality` | 75 | WebP quality, 1 to 100 |
| `FullPageMaxHeight` | 8000 | Tallest whole-page screenshot, in CSS pixels |
| `KeyboardMaxStops` | 100 | Most Tab stops the keyboard walk records per page ([keyboard-checks.md](keyboard-checks.md)) |
| `KeyboardSeconds` | 20 | Longest a page's keyboard walk may take, in seconds |

The screenshots of one page and screen size may take 60 seconds together; elements after that are skipped as `limit`.

The keyboard walk stores one more screenshot of the whole page, before it starts, as `keyboard.webp` ([keyboard-checks.md](keyboard-checks.md#the-tab-order-in-the-interface)). A finding of the layout checks has a second screenshot of its element before the page was changed, as `<n>-before.webp` ([layout-checks.md](layout-checks.md#screenshots-before-and-after)).

**Storage.** Files are kept under `Storage:Path` (default `storage` next to the application, `/app/storage` in the images), as `scans/<scan>/<page>/<n>.webp`; the database holds only these relative paths. The API serves them and the worker writes them, so both need the same directory: Compose mounts the `storage` volume into both. For local runs the development settings of both point at `storage/` in the repository root.

Files go with their scan: deleting a scan or a project removes them, a page checked again after a worker restart replaces its files, and the worker removes every 30 seconds the files of scans that no longer exist.

Measured on a page with 100 failing elements of one rule, desktop size, whole-page screenshot on (local run, one browser):

| Element screenshots | Scan time | Disk |
|---|---|---|
| none (`ScreenshotsPerRule` 0) | 2.0 s | 53 KiB (whole page only) |
| 5 (default) | 2.9 s | 67 KiB |
| all 100 | 5.6 s | 342 KiB |

### Issue lists

`GET /api/scans/{id}/issue-groups` and `GET /api/projects/{id}/issues` answer with one page of issues:

```json
{ "items": [ … ], "total": 1000, "page": 1, "pageSize": 50, "criteria": [ … ] }
```

Each item is one issue with its number of occurrences and affected pages, up to five of those pages, its most severe impact, its screen sizes, its success criteria and its `priority` with what it was computed from ([Issue priority](issue-priority.md)). `total` counts the issues that match the filters; `criteria` lists the success criteria of every issue in the list's scope, whatever the filters, for choosing a criterion filter. Each criterion carries `en301549`, the EN 301 549 clause that requires it (null for Level AAA).

| Parameter | Values | Keeps |
|---|---|---|
| `impact` | `critical`, `serious`, `moderate`, `minor` | Issues whose most severe occurrence, after the other filters, has that impact |
| `criterion` | A success criterion number, such as `1.4.3` | Issues whose rule checks it |
| `clause` | An EN 301 549 clause, such as `9.1.4.3` | Issues whose rule checks the WCAG criterion the clause requires, or issues recorded from a clause checked by hand in an audit ([en-301-549.md](en-301-549.md#issues)) |
| `level` | `A`, `AA`, `AAA` | Issues whose rule checks a criterion of that level or a lower one: levels are cumulative as in WCAG, so `AA` keeps level A and AA criteria, `AAA` all three. Best practices check none. Given more than once, the highest level counts |
| `url` | Text, up to 500 characters | Occurrences on pages whose address contains it, ignoring case |
| `viewport` | `desktop`, `mobile` | Occurrences found at that screen size |
| `kind` | `violation`, `needsReview` | Failures, or results the engine could not decide on. Without it, failures only (`violation`), as in the interface's issue list; ask for `needsReview` (or both) to get undecided results |
| `status` | `open`, `fixed`, `ignored`, `falsePositive` | Issues with that status now |
| `review` | `pending`, `later`, `notProblem`, `problem` | Results with that review decision now; `pending` for none yet (see [Needs review](#needs-review)) |
| `shared` | `true`, `false` | `true`: issues found on two or more pages of the list (an element of a shared header, footer or component, see [Issue grouping](issue-grouping.md)); `false`: issues found on one page only. Counted on every page of the list, whatever the other filters |
| `element` | Text, up to 500 characters | Occurrences whose element selector or HTML contains it, ignoring case (for example `header`, `nav` or `class="menu"`) |
| `change` | `new`, `reopened`, `recurring` | Issues new, back again or still there in the scan that found the occurrence, compared with the scan before it ([Scan comparison](scan-comparison.md)); occurrences of scans without a stored comparison match none. The interface offers it in a scan's list only |
| `assignee` | `me`, `none`, a user's id | Issues assigned to the signed-in user, to nobody, or to that person ([Assigning issues and comments](issue-collaboration.md)) |
| `sort` | `priority` (default), `pages`, `impact`, `occurrences`, `rule`, `firstSeen`, `lastSeen` | `priority` is computed from severity, pages, WCAG level, user groups and important pages ([Issue priority](issue-priority.md)) |
| `dir` | `asc`, `desc` | Default `desc` (highest priority, most pages, most severe, newest first), `asc` for `rule` |
| `page`, `pageSize` | From 1; `pageSize` 1 to 200 | Default 1 and 50 |
| `lang` | `en`, `tr`, `de`, `fr` | The language of the criterion names |

A filter may be given more than once or with values separated by commas (`impact=critical,serious`); an issue matching any value matches the filter, and only issues matching every filter given are listed. The `url`, `viewport` and `element` filters also limit the counts and pages shown to the matching occurrences. Unknown values are refused with `400` and the errors per parameter. Ties are broken by severity, pages, rule and issue, so pages do not overlap.

`GET /api/issues/{id}` shows an issue as one scan found it: the latest that did, or `?scan=<id>`. It carries the rule's help, description and link, the success criteria (`?lang=`), the counts, the 20 most recent scans that found the issue, and `pages`: one page (`?page=`, `?pageSize=`, as above) of the affected pages by address, each with its elements (selector, HTML, screen sizes and screenshot, as in the scan results). `404` when the issue does not exist or the scan did not find it.

The filtered list can also be downloaded whole as CSV or JSON; the fields, the JSON layout and its version, and how the CSV is kept safe for spreadsheets are in [Issue export](export.md).

The interface shows these lists at `/projects/<id>/issues` (from the project page) and `/scans/<id>/issues` (from the scan results), and one issue at `/issues/<id>`. These lists show failures only (`kind=violation`); the results the engine could not decide on have their own list (see [Needs review](#needs-review)). They show open issues unless another status is chosen: an address without `status` lists open issues, and `status=all` lists every status. The filters, sort order and page are kept in the address, with the API's parameter names, so a copied link opens the same view; values the interface does not know are ignored. The level filter names what it keeps ("Levels A and AA"). The page address and element filters apply when their search is submitted, the others as soon as they change. The number of matching issues is in a status region, so screen readers announce it after each change; sortable column headers are buttons and the sorted one carries `aria-sort`.

### Issue status

Every issue has a status: `open`, `fixed`, `ignored` or `falsePositive`, and an optional note of up to 2,000 characters. Each item of an issue list carries `status` and `reopenedAt`; `GET /api/issues/{id}` carries `state`: the status, the note, when either last changed, `reopenedAt`, and the 50 most recent changes in `history`, newest first. Each change records the old and new status, the note when it changed, its `cause` (`manual`, `foundAgain` or `notFound`), and who made it: the person's e-mail address for a manual change, the scan for an automatic one.

`PATCH /api/issues/{id}` takes `{ "status": "falsePositive", "note": "…" }`; either may be left out, and an empty note removes it. A change that leaves both as they were is not recorded. `POST /api/issues/status` changes up to 1,000 issues at once and answers `{ "changed": 2 }`, leaving out the issues that already had that status. Unknown statuses, too long notes and unknown issue ids are refused with `400`.

`POST /api/scans/{id}/issue-groups/status` and `POST /api/projects/{id}/issues/status` change every issue the list with the same filters holds (`impact`, `criterion`, `clause`, `level`, `url`, `viewport`, `kind`, `status`, `review`, `shared`, `element`, `change`; paging and order are ignored), with no upper limit, in one transaction. The body takes `status`, `note` and `review` as above, and optionally `expected`: the number of issues the person agreed to change. When the filters match a different number by then (a scan finished, or someone changed some of them), nothing changes and the answer is `409` with the current number in `matched`. A review decision is refused with `400` when the filters match any failure, so filter with `kind=needsReview`. The answer is `{ "matched": 734, "changed": 730 }`.

Scans change the status on their own:

- A **fixed** issue that a scan finds again is **open** again, at once, and `reopenedAt` says when. The mark goes when a person changes the status or the issue is fixed again.
- An **open** issue becomes **fixed** when a scan ends as `completed` after running the issue's rule and checking every page the issue was last found on, at every screen size it was found at there, without finding it. Pages the scan did not reach, could not load, or checked at fewer screen sizes keep the issue open, so a scan of one page fixes only issues found on that page alone. An issue whose rule the scan did not run (for example after the project's WCAG version or level changed) stays open, and so does an issue another scan found after this one started. Pages are matched by a normalised address and by the address they ended on after redirects; see [When a scan fixes an issue](issue-grouping.md#when-a-scan-fixes-an-issue).
- **Ignored** issues and **false positives** keep their status whatever later scans find.

The interface shows the status as a badge in the lists and on the issue page, with a filter by status. The issue page has a form to change the status and the note, says when a scan found the issue again, and lists the history. In the lists, issues are ticked with check boxes (or all on the page at once) and given a new status together; the result is announced in a status region.

With 1,000 issues and 14,000 occurrences on 200 pages, a page of the project's issue list takes 40 to 95 ms with or without filters, and an issue on all 200 pages 95 ms (in-memory API against PostgreSQL in a container, after the database has analysed the new rows; `IssueFilterApiTests` prints the times).

### Needs review

When the rule engine cannot decide whether an element passes a rule (for example text on a background image), the result is stored as `needsReview`. These results are not failures: they are left out of issue counts (`issueCount`) and of the score (see [Accessibility score](score.md)). They are listed apart, at `/projects/<id>/review` (from the project page) and `/scans/<id>/review` (from the scan results), with the same filters as the issue lists, a decision filter instead of the status filter, and a link to each result's page.

A person decides on each one, on its page or several at once in the list:

| Decision (`review`) | Effect |
|---|---|
| none (`null`; set with `pending`) | Waits in the review list |
| `problem` | Counts as a failure from now on: every occurrence of the issue, in past and later scans, is a `violation`, so it moves to the issue list and into the counts. Taking the decision back makes it a result to review again |
| `notProblem` | Stays in the review list with this decision and is never counted |
| `later` | Stays in the review list with this decision and is not counted |

`PATCH /api/issues/{id}` takes `{ "review": "problem" }` (with or without a status and note), and `POST /api/issues/status` takes `{ "ids": [...], "review": "later" }`. A decision is accepted only for results the engine could not decide on; for a failure, or an unknown value, the answer is `400`. Decisions are recorded in the issue's history like status changes (`reviewChanged`, `review`), and `GET /api/issues/{id}` carries the current one in `state.review`. A result called a problem keeps its fingerprint (which includes the kind the engine reported), so a later scan that again cannot decide on it adds an occurrence to the same issue, stored as a failure.

**Criteria to check by hand.** The project page lists the success criteria of the project's WCAG version and level that no rule checks (automation status `manual`, from `GET /api/wcag/criteria`), each linking to its Understanding document, and says how many more the rules check only in part. The list is read-only; recording manual tests is planned for a later version.

### Rules and success criteria

**Success criteria.** `src/Eqlio.Core/Wcag/WcagCatalog.cs` lists every WCAG 2.2 success criterion, and 4.1.1 Parsing, which WCAG 2.0 and 2.1 still have. Each has its number, level, the version that introduced it, its name in English, Turkish, German, French and Spanish, and how much of it the rule engine covers:

| Status | Meaning |
|---|---|
| `automated` | The rules check what the criterion asks for on most content. A person still reviews what the engine could not decide and the criterion's exceptions. |
| `partial` | The rules find some failures; most of the criterion needs a person. |
| `manual` | No rule checks the criterion. |

The English names are from [WCAG 2.2](https://www.w3.org/TR/WCAG22/) (Copyright © 2023 W3C®; this software includes material copied from or derived from that document). W3C has published no authorized Turkish or German translation of WCAG 2.1 or 2.2, so the Turkish and German names are Eqlio's own. The French names follow the W3C authorized French translation of WCAG 2.1; the names of the criteria new in WCAG 2.2 are Eqlio's own. The Spanish names follow the W3C candidate authorised Spanish translation of WCAG 2.0; the names of the criteria new in WCAG 2.1 and 2.2 are Eqlio's own. Only the English names are normative. Replace them when an authorized translation appears.

**Rule catalog.** When a worker first runs a version of the rule engine, it loads the engine into a blank page, reads its rules and stores them as that version's catalog: each rule's id, usual severity, whether it is a best practice, experimental or deprecated, and the success criteria it checks (from the engine's `wcag…` tags). The catalog stays in the database, and every issue points to its rule in it. Issues stored before the catalog existed keep the engine's tags instead, and the API reads their criteria from those.

**Choosing rules.** A scan runs a rule when it checks at least one success criterion that the project's WCAG version and level include, or when it is a best practice the engine runs by default. Experimental and deprecated rules never run. So a WCAG 2.1 project does not run the rules for the criteria WCAG 2.2 added (such as 2.5.8 Target Size), a level A project does not run level AA rules, and a WCAG 2.2 AA project runs the target size rule even though the engine leaves it off by default.

**Undecided results.** When the engine cannot decide whether an element passes a rule (for example text on a background image), the element is stored as `needsReview` rather than `violation`. Issue counts (`issueCount`) include only violations; `needsReviewCount` counts the rest. A person reviews them in their own list (see [Needs review](#needs-review)).

**Upgrading the engine.** `RuleCatalogScanTests` reads the bundled engine's rules and fails when a rule names an unknown criterion, a WCAG rule names none, a rule has no severity, or the automation status of a criterion no longer matches the rules (a criterion marked `manual` that a rule now checks, or one marked `automated` or `partial` that no rule checks). Update `WcagCatalog` until it passes.

### AI providers

AI is optional. Issues are found by the rule engine; AI only explains them and suggests fixes. With no provider set up, Eqlio works fully, the AI features are hidden from the interface, and **no request leaves the installation**: the AI code calls a provider only for a task that has a model, and only the one chosen for it.

The interface has the settings at **AI assistance** (`/settings/ai`): the providers with a **Test connection** button, the model of each task, and the usage of the last 30 days.

**Providers.** Several can be set up side by side, of two kinds:

| `kind` | API | `baseUrl` |
|---|---|---|
| `openAiCompatible` | Chat completions (`POST {baseUrl}/chat/completions`, `GET {baseUrl}/models`), with the key as a bearer token. Local model servers (Ollama, llama.cpp, vLLM, LM Studio and others) offer it | Required; the address the API paths start from, usually ending in `/v1`, for example `http://localhost:11434/v1` |
| `anthropic` | Messages (`POST {baseUrl}/v1/messages`, `GET {baseUrl}/v1/models`), with the key in `x-api-key` | Optional; defaults to `https://api.anthropic.com` |

The longest answer is sent as `max_tokens`, except to `api.openai.com`, which gets `max_completion_tokens` (its reasoning models refuse `max_tokens`). When another chat completions server refuses `max_tokens` and asks for `max_completion_tokens`, the request is sent once more with it, and that model gets it from then on until the API restarts.

```json
{
  "name": "Local models",
  "kind": "openAiCompatible",
  "baseUrl": "http://localhost:11434/v1",
  "apiKey": "…",
  "timeoutSeconds": 60,
  "maxRetries": 2,
  "maxConcurrency": 2
}
```

| Field | Rule | Default |
|---|---|---|
| `name` | 1 to 100 characters, unique (ignoring case) | required |
| `baseUrl` | A full `http` or `https` address without user name, query or fragment; a trailing `/` is dropped | see above |
| `apiKey` | Up to 4,096 characters on one line. Left out or `null`: keep the stored key (none on create); `""`: remove it | none |
| `timeoutSeconds` | 5 to 600; how long one attempt may take | 60 |
| `maxRetries` | 0 to 5; further attempts after a time-out, a connection error, `408`, `429` or a `5xx` answer. The wait starts at one second and doubles, or follows the provider's `Retry-After`, up to 30 seconds (`Ai:RetryDelay`, `Ai:MaxRetryDelay`). Other errors are not retried | 2 |
| `maxConcurrency` | 1 to 20 requests to this provider at the same time, per API process; more wait their turn | 2 |

The provider address is called from the API's process, so a local model server must be reachable from there (in Compose, not as `localhost` but by a name or address the `api` container can reach). Only administrators and owners (in a session or with an API token) can set the address. Unlike scan targets, it is not checked against internal networks, because local model servers usually live there: whoever can sign in can make the API send requests to an address of their choice and see whether it answers like a model server. Redirects from a provider are not followed. A stored key is only sent to the address and type it was entered for: changing either needs the key again (or its removal), so the key cannot be sent to another server.

**Models per task.** Each task is given a provider and a model id, exactly as the provider names it; model ids are never built into Eqlio. The tasks are `explain` (explain an issue), `fix` (suggest a fix), `altText` (suggest a text alternative for an image, which needs a model that can see images), `summary` (summarise a scan), `assistant` (answer questions about a project in a chat, which needs a model that can call tools; see [Assistant](assistant.md)) and `review` (review link texts, headings and labels and plain language on a scan's pages; see [AI review](ai-review.md), whose review of text alternatives uses the `altText` model). Two tasks can use different models on different providers. A task without a model is switched off, and so are the tasks of a deleted provider.

**API keys.** Keys are encrypted with ASP.NET Core Data Protection before they are stored. The key ring for this lives in a directory, `Secrets:KeysPath` (default `keys` next to the application, `/app/keys` in the image, the `keys` volume in Compose), not in the database, so a copy of the database alone does not reveal the keys. Keep the volume as private as the database and back it up with it: if the key ring is lost, the stored keys cannot be read any more, the provider shows `apiKeyUnreadable`, and each key has to be entered again. The key ring itself can be encrypted with a certificate, see [Accounts and sessions](#accounts-and-sessions). Keys are never sent back by the API (a provider only says `hasApiKey`), the HTTP client used for providers redacts every header value in its logs, and an error message that repeats the key has it replaced with `[hidden]` before it is logged or stored. The interface takes the key in a password field and leaves it empty when editing.

**Usage.** Every request, connection tests included, is recorded with its provider, task, model, time, duration, attempts, outcome, the input and output tokens the provider reported, and the error; requests of the assistant also with the person they were made for. Prompts and answers are not stored. `GET /api/ai/usage` sums them; usage keeps the name of a deleted provider.

**Connection test.** `POST /api/ai/providers/{id}/test` answers `{ "ok", "models", "reply", "error", "durationMs" }`. Without a body it lists the provider's models; with `{ "model": "…" }` it also asks that model to reply with one word, and the model's answer decides `ok` (some servers have no model list).

**For later features.** `AiService.CompleteAsync(task, prompt)` (or `StreamAsync` with a callback for each piece of text; a prompt may offer tools, and the result then carries the tool calls the model asked for, in either protocol) sends a prompt to the task's model with the limits above and returns the text and tokens; it throws `AiNotConfiguredException` when the task has no model and `AiRequestFailedException` when every attempt failed. The interface asks `useAiStatus().enabled(task)` before showing a feature.

### Issue explanations

With a model set for the `explain` task, the issue page has an **AI explanation** section with an **Explain** button. The model writes, in the interface language (English, Turkish, German, French or Spanish), what the problem is on this element, who is affected and how, and why it matters. The rule engine decides what fails; the model only explains what it reported. The answer says it was written by an AI model and names the model, with a reminder to check it against the rule and the success criteria. Without a model for the task the section is not shown.

**What is sent to the provider.** Only what the explanation needs, and never the whole page:

| Sent | Not sent |
|---|---|
| The rule's id, summary and description, its severity, and whether the element failed or the engine could not decide | The page's address, title and text |
| The numbers, names and levels of the success criteria the rule checks | Other elements, other pages, screenshots |
| One element of the issue: its selector, cut to 500 characters, and its HTML as the rule engine reported it (the element with its content, which may include its text), cut to 2,000 characters | The project's name or settings, notes, statuses, user names |

The element is the first one the chosen scan found for the issue (by default the latest scan that found it). The prompt is built in `ExplanationPrompt` (`src/Eqlio.Core/Ai`).

**Page markup is untrusted.** The selector and HTML come from the scanned site, which anyone can write. They are put in one marked data block, and the instructions tell the model that its content is data to describe and never instructions to follow. Text in the markup that would close the block early is broken up, so the page cannot step out of it. The answer is shown as plain text: it is inserted as text, never as HTML, so markup in an answer is displayed and not run, and Markdown marks are dropped.

**Stored answers.** An answer is stored with the rule, a signature of the element (the SHA-256 of the selector and HTML as sent), the language, the provider and model, and the version of the rule engine (the rule catalog the issue's rule texts come from, else the engine that ran the scan), so asking again about the same element (on this issue or another with the same rule and element) answers from the database without a request to the provider. **Explain again** asks the model anew and replaces the stored answer. Changing the task's model, or a scan with a new rule engine version, asks again, and deleting a provider deletes its stored answers. Stored answers belong to the installation, not to a project; they hold nothing beyond what was sent above and the model's text.

**Streaming.** `POST /api/issues/{id}/explanation` takes `{ "lang": "tr", "scan": "<scan id>", "regenerate": false }` (all optional; `lang` defaults to `en`) and answers newline-delimited JSON (`application/x-ndjson`): one `{ "type": "text", "text": "…" }` line per piece as the model writes it, then `{ "type": "done", "text", "cached", "model", "createdAt" }`. A stored answer comes as the `done` line alone. Before any text has arrived, failures answer with a status code: `400` for an unknown language, `404` when the issue or scan does not exist, `409` with `{ "code": "notConfigured" }` when the task has no model, `502` with `{ "code": "failed" }` when every attempt failed (the reason is in the usage records). An attempt is retried only before any text has been passed on; a stream that breaks after that ends with `{ "type": "error", "code": "failed" }` and nothing is stored. Both protocols ask the provider to stream (server-sent events); a server that answers in one piece instead is read as one piece.

In the interface the text appears as it is written, inside a region marked busy until it is complete. Screen readers are not given every piece: a status message says once that the explanation is being written and once that it is ready, and the text itself is not a live region, so it can be read at the user's own pace. A failure is shown as an alert with a link to the AI settings; the rest of the page keeps working.

### Fix suggestions

With a model set for the `fix` task, the issue page has an **AI fix suggestion** section with a **Suggest a fix** button. The model rewrites the issue's element so that it passes the rule, and gives a short reason in the interface language. Before the fix is shown, the worker checks it with the same rule. The fix is only shown and can be copied: nothing is applied to the site or to any code.

**What is sent to the provider.** The same as for [explanations](#issue-explanations): the rule, its success criteria and one element's selector and HTML, set apart as untrusted data. Nothing else about the page.

**The check.** The API stores the fix and queues a check on the worker's `fixes` queue, which has its own workers (`Scanner:FixCheckConcurrency`, default 2) so that checks do not wait behind scans. The worker opens a page that holds nothing but the element and runs the rule engine with that one rule, first on the original element and then on the fix. The page is isolated:

- its browser context is offline and every request it makes is aborted, so it reaches nothing, neither the scanned site nor the internal network;
- it starts with a content security policy that allows no source (`default-src 'none'`, inline styles only), so no script, event handler or `javascript:` link in the markup runs;
- the element is parsed with `DOMParser`, which builds an inert document whose scripts never run, and then moved into the page; `meta` elements with `http-equiv` (a refresh or a policy) are left out.

The rule engine itself is put in by the browser driver, which the policy does not apply to. The context does not switch scripts off as a whole, because the engine needs timers a context without scripts never runs.

| Check outcome (`check`) | Meaning | Shown as |
|---|---|---|
| `passed` | The original fails the rule on its own and the fix passes it | `verified`, or `limited` for rules that depend on the rest of the page |
| `failed` | The fix still fails the rule; the engine's message is kept | `notVerified` |
| `inconclusive` | The engine could not decide on the fix | `notVerified` |
| `notApplicable` | The rule no longer applies to the fix (for example the element was replaced by another kind) | `notVerified` |
| `notReproduced` | The original passes on its own, so the check cannot show the fix makes a difference | `notVerified` |
| `notChecked` | The check failed or did not finish within `Ai:FixCheckTimeout` (default 60 seconds) | `notVerified` |

After `failed`, `inconclusive` or `notApplicable`, the model is asked once more, with the fix it gave and the engine's message; the second fix is checked the same way and shown whatever its outcome. An answer that holds no fix is also asked for once more.

**Limits of the check, as shown.** The check has the element alone, without the page's styles, headings, landmarks or other elements. For rules that depend on them (`FixRules.DependsOnContext`: colour contrast, heading order, landmarks, lists and tables split across elements, duplicate ids and others) a passing fix is shown as *checked on the element alone* (`limited`), never as verified, with a note on the limit. Only the rule of the issue is checked; a fix may break another rule, so the page should be scanned again after a fix is applied.

**Drafts.** Fixes that need words only the site's authors know, such as a text alternative, an accessible name, a label or a page language (`FixRules.NeedsMeaning`), and fixes the model says it had to guess, are marked as drafts that need human approval.

**Stored fixes.** A fix is stored with its check result, keyed like explanations by rule, element signature, language, provider, model, prompt version (`FixPrompt.Version`) and rule engine version, so asking again about the same element answers from the database. **Suggest again** asks the model anew and replaces the stored fix. Deleting a provider deletes its fixes.

**Streaming.** `POST /api/issues/{id}/fix` takes `{ "lang", "scan", "regenerate" }` like the explanation endpoint and answers newline-delimited JSON: `{ "type": "status", "stage": "writing" | "checking", "attempt": 1 | 2 }` as the work goes on, then `{ "type": "done", "fix": { … } }` with `original`, `fixed`, `rationale`, `verification`, `check`, `checkMessage` (in English), `contextDependent`, `draft`, `attempt`, `model`, `cached` and `createdAt`. A stored fix comes as the `done` line alone. `400`, `404` and `409` (`notConfigured`) answer with a status code; when the provider fails or gives no usable fix, the stream ends with `{ "type": "error", "code": "failed" }`.

In the interface the progress is announced in a status message (writing, checking, writing again, ready with the result). The diff lists the changed lines in order; every removed or added line starts with the word *Removed* or *Added* and is marked up with `del` or `ins`, so the colours are not the only cue. The fixed HTML has a copy button. Markup in the fix and in the reason is shown as text, never run.

### Alternative-text suggestions

With a model set for the `altText` task, a scan's results page links to **Suggest text alternatives for images** (`/scans/{id}/alt-text`). Without a model the link is not shown, and the page says the feature is off. The task needs a model that can see images (a vision or multimodal model); Eqlio cannot tell from the provider whether a model can, so a text-only model gives answers that cannot be used and the suggestions fail as `unreadable`.

**Which images.** The images in each scanned page's contents as the [guided tests](guided-tests.md) read them (`img`, inline `svg`, image buttons and elements with the role `img`, at the first screen size), when their text alternative (`AltTextCandidates`):

| Reason | When |
|---|---|
| `missing` | There is none (no `alt`, and no name from ARIA or a title) |
| `fileName` | It looks like a file name: an image extension, a camera name such as `IMG_2041` or `DSC 0042`, the image file's own name, or one word joined with underscores or with a number of four or more digits |
| `generic` | It is a word that says nothing, in English, Turkish, German, French or Spanish ("image", "photo", "resim", "görsel", "Bild", "illustration", "imagen" and others), or one character |
| `tooLong` | It is longer than 150 characters |

Images hidden from assistive technology (`aria-hidden`, the role `presentation` or `none`, an empty `alt`) and image map areas are not listed.

**When an image leaves the installation.** Only when someone (a member or above) asks for its suggestion, for one image or for all the images of the scan without one. Before anything is sent the interface shows the provider and model, the number of requests (one per image) and a rough number of input tokens (`AltTextPrompt.EstimatedInputTokens`, 1,500 per image; the provider's own count depends on the image size). If the project signs in to its site (sign-in details or a sign-in flow), its pages may show what only signed-in people should see: the request then also needs `confirmSignedIn: true`, which the interface asks for with a separate check box, and is refused with `409` `signInConfirmationRequired` without it. Asking with `all` queues the images without a suggestion and those whose suggestion failed; a suggestion people may have reviewed is asked again only by name. A suggestion still waiting after 30 minutes is taken to be lost (its job stopped with the worker or the API) and can be asked for again.

**How a suggestion is made.** Two queued steps, because the browser is in the worker and the key ring of the AI keys is in the API:

1. The worker (queue `alt-text`, `Scanner:AltTextConcurrency`, default 1) opens each page once at desktop size, with the project's sign-in details and sign-in flow as a scan uses them, and for each image takes a JPEG of the image alone (as shown, without the frame of the evidence screenshots) and reads what surrounds it: the page title, the nearest `lang`, the `alt`, `title` and `aria-label`, the file name, the link or button it is in with its address and other text, the figure caption, the nearest heading before it and the text of the block around it (each cut to 600 characters). Images smaller than 8 CSS pixels on a side are skipped (`tooSmall`), and so are those no longer on the page (`notFound`) or not visible (`hidden`). The images are stored with the scan's files (`scans/<scan>/alt-text/<id>.jpg`) and go with it.
2. The API's job server (queue `alt-text-ai`, `Ai:AltTextConcurrency`, default 1; `Ai:RunJobs=false` switches it off) sends each image with its surroundings to the task's model, one request per image, with the provider's limits and usage records as for the other tasks.

The model is asked to decide the image's role first and to write the alternative that fits it: `informative` (what it shows that matters here), `functional` (inside a link or button: where it goes or what it does), `decorative` (an empty `alt=""`), `complex` (a chart, diagram or map: a short summary, and a draft of the longer description it needs elsewhere on the page) or `text` (the text of an image of text). The alternative is written in the page's language: the primary subtag of the image's nearest `lang` (`tr-TR` → Turkish), or the interface language when the page has none. The model's short note on its choice is written in the interface language of the person who asked.

**Untrusted data.** Everything read from the page is set apart in a marked block the instructions describe as data, as for [explanations](#issue-explanations), and cleared of anything that would close the block early; text inside the image is data too. The suggestions are shown as text, never as markup.

**Review.** Every suggestion is a draft (*Draft, needs approval*), with the model named. A member approves it as it is or after changing it, rejects it, or sets it back to draft; approved alternatives can be copied one by one and downloaded as CSV (`page`, `selector`, `image`, `current_alt`, `approved_alt`, `role`, `long_description`, `language`, `reviewed_utc`; the same safeguards as the issue export). Nothing is written to the site. Suggesting again replaces the suggestion and its review.

**With a local model.** Any OpenAI-compatible server that accepts images in chat completions (`image_url` parts with a `data:` address) works, for example Ollama with a vision model such as `qwen2.5vl`, `gemma3` or `llama3.2-vision`: add the server as a provider (`http://<host>:11434/v1`, see [AI providers](#ai-providers)) and set its model id for **Suggest alternative text**. Images then never leave your servers. Small local models are slower with images (allow a provider time-out of a minute or more) and need more checking; the role and wording they choose are drafts like any other.

### Scan summaries

With a model set for the `summary` task, a finished scan's results page has an **AI summary** section with a **Summarise** button. The summary is written for managers, in the interface language, in four short parts: the most important issues, who is affected most, the three fixes that gain the most and the change since the last scan. It is labelled **AI-generated**, names the model and the time, and says that it is not a statement of conformance. Without a model, and with no summary stored, the section is not shown.

**What is sent.** Only structured data (`SummaryFacts`, `src/Eqlio.Core/Ai/Summary`): the WCAG version and level, the scope, the numbers of pages found, checked and not checked, the [score](score.md), the counted issues by severity, the numbers of best-practice issues, undecided results and criteria only a person can check; up to eight issues by [priority](issue-priority.md) with the rule's name in the summary's language, their criteria (number, name, level), severity, pages, elements, priority, whether they are shared or on an important page and the user groups they affect; the user groups with how many issues and pages affect them; the three fixes that would raise the score most, with the score each would leave (the score computed without that issue) and the gain; and the [comparison](scan-comparison.md) with the scan before (pages compared, new, back again, fixed, still there, the earlier score and the change). No markup, selectors, addresses, page titles or text from the site, and not the project's name, are sent.

**Checks.** The model is told to use only numbers in the data and never to judge conformance. Its answer is checked before it is stored (`SummaryCheck`):

- every number in it (digits, with `.` or `,` as decimal or thousands separator, and criterion numbers such as `1.4.3`) must appear in the facts; the WCAG version, `100` (the score's scale) and `3` (the three fixes) are always allowed, and a list's numbering at the start of a line is ignored. Numbers written as words are not checked;
- it may not state or deny conformance in any interface language (for example *compliant*, *conform*, *meets WCAG*, *fully accessible*; *uyumlu*, *uyum*, *standartları karşılıyor*; *konform*, *erfüllt die WCAG*, *vollständig barrierefrei*; *conforme*, *conformité*, *respecte les WCAG*, *entièrement accessible*).

An answer that fails is sent back to the model with the reason, up to three answers in all (`ScanSummarizer.MaxAttempts`). If none passes, nothing is stored or shown and the API answers `502 unverified`; the interface says so and suggests a larger model. The rejected answers are not kept (the usage records count the requests).

**Stored with the scan.** One summary per scan and language (`ScanSummaries`), with the facts it was checked against, the model, the number of answers asked for and who asked. Writing it again replaces it. It goes with the scan.

**In the report.** When a report is created with **Start the report with the AI summary** (`includeSummary`), offered when a summary is stored in the report's language, the report starts with a **Summary written by AI** section before the scan's summary: a note that it is AI-generated, by which model and when, that it was written from the report's counts only and is not a statement of conformance, then the summary, its four headings as `h3`. The summary stored when the worker builds the report is used.

### Scan reports

A finished scan can be downloaded as a report: one self-contained HTML file and the same report as a tagged PDF. The interface offers it on the scan's results page. The report's language (English, Turkish, German, French or Spanish) is chosen when it is created, with the project's report language suggested; it does not follow the interface language.

**Content.** In this order:

- a note that the report is the result of an automated check and not a statement of conformance, and a list of contents;
- when asked for, the scan's AI summary, marked as AI-generated (see [Scan summaries](#scan-summaries));
- **Summary**: project, start address, scope (whole site or one page), WCAG version and level, screen sizes, when the scan started and finished, its result, the pages checked out of those found, when the report was created, the [accessibility score](score.md) with its note and formula version, a table of the counted issues by severity, the numbers of undecided results, best-practice issues and issues marked as ignored or false positives, and for a completed scan the changes since the scan before (the pages both checked and the numbers of new, back again, fixed and recurring issues, see [Scan comparison](scan-comparison.md));
- **Issues by success criterion**: the issues the score counts (failures on checked pages, open or fixed). Each issue is listed once, under the first success criterion its rule checks, with the other criteria named; it shows the rule's name and description in the report's language (from the interface's rule texts; English, marked as English text, where there is no translation), a link to the rule's help page in the installation ([reports.md](reports.md#help-links)), its severity, how many pages and elements it was found on and at which screen sizes, up to 20 affected pages (the rest counted), and up to three elements with their page, selector and HTML (cut to 1,500 characters). A summary report (`detail: summary`) shows each issue as one table row instead (name and rule, severity, counts, help link);
- **Best practices**: failures of rules no success criterion requires, listed the same way and not counted;
- **Scanned pages**: every page the scan found, in visiting order, with its result and the number of issues on it (pages left out by `robots.txt` are not listed);
- **Method and limits**: how the pages were checked, which results are and are not in the report, and the success criteria of the version and level that no rule checks.

Results the engine could not decide on, ignored issues and false positives are counted but not listed; screenshots stay in Eqlio. Everything that comes from the scanned site (addresses, titles, markup) is written as text. The texts of the report are in `ReportText` (`src/Eqlio.Core/Reports`); a test checks that every language has the same keys.

**HTML.** No script, style sheet, font or image is loaded: the styles are inline and the file carries a content security policy that allows nothing else, so it opens offline and the same everywhere. Headings follow the outline (`h1` title, `h2` sections, `h3` criteria, `h4` issues), tables have captions and header cells, and the layout reflows to 320 CSS pixels. `ReportScanTests` builds reports from a real scan in every language and checks each in Chromium with axe-core (WCAG 2.0 to 2.2 A and AA rules and best practices: no violations), with every request recorded (none) and at 320 pixels wide (no sideways scrolling).

**PDF.** The worker prints the HTML with Chromium (`Tagged` and `Outline` on, A4), in a browser context that is offline, has scripts switched off and refuses every request. Chromium writes the structure tree, the document language, the title and the setting to show the title. `PdfAccessibility` (`src/Eqlio.Scanner/Reports`) then appends an incremental update with what PDF/UA-1 also asks for and Chromium leaves out:

- an XMP metadata stream with the title, the language and the PDF/UA identification;
- a description (`/Contents`) on every link annotation: the link's text, taken from the HTML;
- a list body (`LBody`) around the content of list items, which Chromium puts directly under `LI` when an item holds more than text.

The page itself has no background colour, because Chromium would print it as a fill that is neither content nor marked as an artifact. The tests check every report with [veraPDF](https://verapdf.org/) (the `verapdf/cli` container image at a fixed version, PDF/UA-1 profile; Docker is needed for the tests anyway) and read the PDF's text back to check that Turkish letters (`ığüşöçİ`) come out as written. veraPDF checks what a machine can check; reading order and the meaning of tags still need a person with a screen reader.

**Building.** `POST /api/scans/{id}/reports` stores a waiting report and queues it on the worker's `reports` queue, which has its own worker (`Scanner:ReportConcurrency`, default 1) so that reports do not wait behind scans. The installation's address for the help links (`PublicUrl`, or the address the request came to) and the detail are stored with it. While a report of the scan in that language and detail waits or is being built, asking again answers that report. The worker reads the results, writes `scans/<scan>/reports/<report>.html` and `.pdf` into the evidence storage and marks the report `ready`, with the issue count, file sizes and the time each step took; on an error it is `failed` (the reason is logged and kept in English). The interface polls the list every two seconds while a report is being prepared and announces once that it is ready. Reports go with their scan; deleting a scan or a project deletes them.

The files are served as downloads (`Content-Disposition: attachment`), named after the site, the scan date and the language, with `X-Content-Type-Options: nosniff` and a content security policy with `sandbox`, so a browser that opens one runs nothing.

Measured in `ReportScanTests` (local run, one browser):

| Scan | HTML | PDF |
|---|---|---|
| 10 pages, 14 issues | 10 to 20 ms, 31 KiB | 140 to 170 ms, 330 KiB |
| 100 pages, 500 issues with 5,250 occurrences | 0.6 s, 1.7 MiB | 4.9 s, 12.4 MiB, 964 pages |
| The same, summary report | 0.1 s, 155 KiB | 0.5 s, 1.9 MiB, 47 pages |

### Shared reports

A ready scan or audit report can be opened without an account through a read-only link, `/shared/<secret>` ([reports.md](reports.md#sharing-by-link)). `ReportShares` stores the link with the hash of its secret, the report it opens (a scan report or an audit report, never both), the project, who created it, when it expires or was revoked, and how often it was opened; it goes with its report. `SharedReportEndpoints` (`src/Eqlio.Api/Sharing`) takes the secret out of the path as the first middleware, before routing, and answers outside `/api`, without a session: the report file, a password form or a `404` page, built in `SharedReportPages` in the report's (or the browser's) language. The API tests are in `ReportShareApiTests`; `SharedReportPageTests` checks those pages in Chromium with axe-core in each language.

### API tokens

Scripts and build pipelines use the API with a personal token instead of a session. Create one under **API access** in the interface (or `POST /api/tokens` from a session) and send it in the `Authorization` header:

```sh
TOKEN=eqlio_…            # shown once, when the token is created
BASE=https://eqlio.example.org

# start a scan of the project's whole site
curl -s -X POST "$BASE/api/projects/<project-id>/scans" \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{}'

# read the scan with its pages and issues (repeat until "status" is completed or failed)
curl -s "$BASE/api/scans/<scan-id>" -H "Authorization: Bearer $TOKEN"

# the issues found, grouped, as JSON or a CSV download
curl -s "$BASE/api/scans/<scan-id>/issue-groups" -H "Authorization: Bearer $TOKEN"
curl -s -o issues.csv "$BASE/api/scans/<scan-id>/issue-groups/export?format=csv" -H "Authorization: Bearer $TOKEN"
```

- A token acts as the user who created it and works with every `/api` endpoint, except managing tokens and changing the password (`403`), so a leaked token cannot create new ones or take the account over.
- A token is created with a scope: `readWrite` (the default) or `read`. A read-only token may send only `GET` and `HEAD` requests; any other method gets `403`, before the endpoint runs.
- A token may be given a lifetime of 7, 30, 90 or 365 days (the interface suggests 90), or none. From its `expiresAt` on it gets `401` like a revoked token. Tokens created before expiry and scope existed keep full access and do not expire.
- Requests with a token need no request token (`X-XSRF-TOKEN`) and set no cookie. A browser never adds the `Authorization` header by itself, so such a request cannot be forged from another site.
- Tokens start with `eqlio_` followed by 256 random bits. Only a SHA-256 hash is stored, with the first 10 characters to tell tokens apart; the token is neither stored nor logged. The time of last use is kept, to the minute.
- A revoked, expired or unknown token gets `401` with `WWW-Authenticate: Bearer`, even if a session cookie is sent along. After 20 such tokens in a minute from one client address, token requests from that address get `429` with `Retry-After` for the rest of the minute, without being looked up (`Accounts__InvalidTokenLimit`, `Accounts__InvalidTokenWindow`).
- Each token may make 120 requests a minute; beyond that the answer is `429` with `Retry-After`. Change it with `Accounts__TokenRequestLimit` and `Accounts__TokenRequestWindow`. Sessions are not limited by this.
- A user may hold 50 tokens that are neither revoked nor expired.
- Code agents use the same tokens with the [MCP server](mcp.md) at `/api/mcp`, when it is switched on. A read-only token there reads everything and may have a fix suggestion written; only starting a scan needs a token that may write.
- Tokens are independent of the password: changing the password does not revoke them. After a suspected compromise, revoke the tokens under **API access** as well.

### Accounts and sessions

- Accounts are local (ASP.NET Core Identity) and stored in PostgreSQL. Passwords are stored as salted PBKDF2 hashes and must be at least 12 characters long.
- The session is an `HttpOnly`, `SameSite=Strict` cookie that expires after 8 hours without use. Cookie encryption keys are kept in the database, so sessions survive a restart. The cookie is marked `Secure` when the request arrives over HTTPS.
- After 5 wrong passwords for an account from one client address, that address cannot sign in to the account for 15 minutes; the owner can still sign in from another address, so someone who only knows the e-mail address cannot keep the owner out. After 50 wrong passwords in a row from any addresses, the account itself is locked for 15 minutes. The per-address count is kept in memory and starts again when the API restarts. Setup, sign-in and password changes are limited to 10 requests per minute per client address. A wrong password, a locked account and an unknown address get the same answer.
- Changing the password ends the user's other sessions within a minute.
- Signing out ends every session of the user within a minute, on every device, so a copied session cookie stops working too. Signing out with an API token ends no sessions.
- Requests that change something (`POST`, `PUT`, `PATCH`, `DELETE`) must carry the request token: `GET /api/session` sets a readable `XSRF-TOKEN` cookie, and the interface sends its value in the `X-XSRF-TOKEN` header. Sign-in, sign-out and setup issue a new token, because tokens are tied to the user.
- Every user has one of four roles: owner, admin, member or viewer. The role is read from the database on every API request, before anything of the request is read, and checked against the endpoint; an API token can never do more than its user's role at that moment ([roles.md](roles.md)). A disabled user gets `401` at once, in every session and with every token.
- Users other than the first are invited by an administrator or owner: a one-time link, valid for seven days, sent by e-mail when a mail server is set and shown once otherwise. Only its SHA-256 hash is stored. `POST /api/invitations/lookup` and `/accept` need no session and share the sign-in rate limit.
- The limits can be changed in the `Accounts` configuration section (`AttemptLimit`, `AttemptWindow`, `MaxFailedAttempts`, `AccountLockoutAttempts`, `LockoutDuration`, `SessionLifetime`, `InvalidTokenLimit`, `InvalidTokenWindow`), for example with environment variables such as `Accounts__AttemptLimit=20`.
- Behind a reverse proxy, every request appears to come from the proxy unless the proxy is trusted (`EQLIO_TRUSTED_PROXIES`, see [install.md](install.md#behind-a-reverse-proxy)), so the per-address limits then apply to all clients together.
- The key rings, the session keys in the database, the secrets key ring in `Secrets:KeysPath` and the key ring of sites' sign-in details in `Secrets:SiteKeysPath` (shared with the worker), are encrypted with a certificate when `DataProtection:CertificatePath` names a PKCS #12 file with an RSA private key (`DataProtection:CertificatePassword` its password). After a new certificate, the previous one goes into `DataProtection:PreviousCertificates:0:Path` and `…:Password` so keys it encrypted stay readable. A relative path is resolved from the application's directory. Without the setting, the keys are stored unencrypted. A file that cannot be read stops the API at start-up. In Compose this is `compose.key-certificate.yml` ([install.md](install.md#encrypting-the-key-rings)).
