# Development

## Layout

| Path | What it is |
|---|---|
| `src/Eqlio.Core` | Entities, database context and migrations, shared service setup |
| `src/Eqlio.Scanner` | Opens pages in a browser (Playwright) and runs the rule engine (axe-core) |
| `src/Eqlio.Api` | HTTP API; also serves the built web interface |
| `src/Eqlio.Worker` | Background worker that runs queued scans (Hangfire) |
| `web` | Web interface: Vue, TypeScript, Vite, vue-router, vue-i18n (English, Turkish, German), shadcn-vue components on Tailwind CSS |
| `tests/Eqlio.Tests` | Unit tests, and API integration tests that start a PostgreSQL container (Docker required) |
| `docker`, `compose.yml` | Container images and the Compose stack |

The API and the worker are separate images. The worker carries the browser, so it is the large one.

## Run with Docker

```sh
cp .env.example .env   # set POSTGRES_PASSWORD
docker compose up -d --build
```

Open <http://localhost:8080>. The port is bound to localhost only; change `EQLIO_PORT` in `.env` if 8080 is taken. On the first visit the interface asks you to create the administrator account.

> Serve Eqlio over HTTPS (for example behind a reverse proxy) before exposing it to a network you do not trust.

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
```

Continuous integration (`.github/workflows/ci.yml`) runs on every pull request and on pushes to `develop` and `main`. It restores, builds and tests `Eqlio.slnx` in Release mode, installs the web dependencies with `npm ci`, tests and builds the web interface, and builds the API and worker images from `docker/api.Dockerfile` and `docker/worker.Dockerfile` without pushing them. NuGet packages, npm downloads and Docker layers are cached between runs. A failing step marks the pull request as failed.

## Web interface

| Path in `web/src` | What it is |
|---|---|
| `components/ui` | shadcn-vue components, copied into the repository as source (see below) |
| `components/shell`, `layouts` | The panel shell: side menu, top bar (language, theme, account menu), skip link |
| `components/form/FormField.vue` | A labelled field with hint and error, wired with `aria-describedby` and `aria-invalid` |
| `components/form/ChoiceGroup.vue` | Radio buttons or checkboxes in a fieldset with a legend, hint and error |
| `pages` | One component per page; each starts with `PageHeading` |
| `router` | Routes and the guard: first-run setup while no account exists, otherwise sign-in for every page but the sign-in page |
| `locales/<language>/<area>.json` | Messages, one file per area (`common`, `ui`, `shell`, `auth`, `projects`, `scans`, `results`); the file name is the key prefix |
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

### Tests

`npm test` runs Vitest in jsdom: page and flow tests, axe-core on every page in the light and dark theme, the contrast test, and a check that every language has exactly the English keys and that every key used in the code exists.

jsdom has no layout, so colour contrast, target size, reflow and focus visibility are checked in a real browser by a second script. It serves the built interface against a fake API, then checks every page and open menu or dialog in both themes at 1280 px, at 320 px and at 200 % zoom: axe-core with all WCAG A and AA rules, no sideways scrolling, and a visible focus indicator on every element reached with Tab.

```sh
cd web
npx playwright-core install chromium   # once
npm run build
npm run check:browser -- ../screenshots   # the directory for screenshots is optional
```

## Scan targets and internal networks

The worker opens every address a user submits from inside your network, so by default it refuses addresses that are not on the public internet:

- loopback (`127.0.0.0/8`, `::1`) and names such as `localhost` and `*.localhost`
- private networks (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `100.64.0.0/10`, IPv6 `fc00::/7`)
- link-local addresses, including the cloud metadata address (`169.254.0.0/16`, `fe80::/10`)
- other reserved, documentation, multicast and broadcast ranges, and IPv6 forms that embed one of the above (IPv4-mapped, NAT64, 6to4)

Only `http` and `https` addresses are scanned. Each scan runs with its own small proxy on the worker's loopback interface, and the browser sends all of its traffic through it. The proxy resolves each host name itself, checks every address the name resolves to, and connects only to the addresses it checked. The check therefore also covers redirects, requests the page makes on its own (images, scripts, `fetch`, WebSocket) and names that change their answer between lookups. WebRTC is limited to proxied connections.

If the page you asked for, or a page it redirects to, is refused, the scan fails with a message naming the address. A refused image or script inside an allowed page does not fail the scan; it is logged by the worker and the page is scanned without it.

To scan your own intranet sites, list them in `Scanner:AllowedPrivateTargets`. Each entry is one of:

| Entry | Allows |
|---|---|
| `intranet.example.org` | That host name, whatever it resolves to |
| `*.corp.example.org` | Every name under that domain |
| `10.20.30.40` or `fd00::5` | That address |
| `10.20.0.0/16` or `fd00::/8` | Every address in that network |

Set it in the worker's `appsettings.json` as a list, or with an environment variable as one comma-separated value, for example in a Compose override:

```yaml
services:
  worker:
    environment:
      Scanner__AllowedPrivateTargets: intranet.example.org,10.20.0.0/16
```

Allow only what you need: an allowed entry is reachable for every user who can start a scan. An invalid entry stops the worker at start-up.

## Database migrations

```sh
dotnet tool restore
dotnet ef migrations add <Name> -p src/Eqlio.Core -s src/Eqlio.Api -o Data/Migrations
```

Migrations are applied when the API starts.

## API

Apart from the health check, first-run setup, sign-in and the session state, every `/api` endpoint needs a signed-in user and answers `401` otherwise.

| Method | Path | Purpose |
|---|---|---|
| `GET` | `/api/session` | Whether first-run setup is still needed, and the signed-in user. Also issues the request token (see below). Public. |
| `POST` | `/api/setup` | Create the first administrator and sign in. Body: `{ "email", "password" }`. Public; answers `409` once any account exists. |
| `POST` | `/api/auth/login` | Sign in. Body: `{ "email", "password" }`. Public. |
| `POST` | `/api/auth/logout` | Sign out |
| `POST` | `/api/auth/password` | Change the password. Body: `{ "currentPassword", "newPassword" }` |
| `GET` | `/api/projects` | All projects, by name, each with its number of scans and its latest scan |
| `POST` | `/api/projects` | Create a project. Body: see [Projects](#projects) |
| `GET` | `/api/projects/{id}` | One project with its settings |
| `PUT` | `/api/projects/{id}` | Replace a project's name, home address, language and settings. Same body as create |
| `DELETE` | `/api/projects/{id}` | Delete a project together with all of its scans and their results |
| `GET` | `/api/projects/{id}/scans` | The project's 50 most recent scans |
| `POST` | `/api/projects/{id}/scans` | Queue a scan. Body: `{}` scans the home address; `{ "url": "https://example.com/contact" }` scans another page on the same host |
| `GET` | `/api/scans` | The 50 most recent scans of all projects |
| `GET` | `/api/scans/{id}` | One scan with its issues |
| `GET` | `/healthz` | Health check |

### Projects

A project is one website. Every scan belongs to a project, and scans can only be started under one. One installation serves one organisation, so there are no tenants or per-project permissions.

```json
{
  "name": "Example",
  "baseUrl": "https://example.com/",
  "defaultLanguage": "en",
  "settings": {
    "maxPages": 100,
    "includePatterns": ["/blog/*"],
    "excludePatterns": ["/admin/*"],
    "viewports": ["desktop", "mobile"],
    "wcagVersion": "2.2",
    "wcagLevel": "AA",
    "concurrency": 2
  }
}
```

| Field | Rule | Default |
|---|---|---|
| `name` | 1 to 100 characters | required |
| `baseUrl` | A full `http` or `https` address without user name or password | required |
| `defaultLanguage` | The language of the project's reports: `en`, `tr` or `de` | `en` |
| `settings.maxPages` | 1 to 10,000 | 100 |
| `settings.includePatterns`, `settings.excludePatterns` | Up to 50 each. A pattern is a path that starts with `/`, has no spaces and may use `*` for any characters; blank entries and duplicates are dropped | none |
| `settings.viewports` | At least one of `desktop`, `mobile` | `desktop` |
| `settings.wcagVersion` | `2.1` or `2.2` | `2.2` |
| `settings.wcagLevel` | `A` or `AA` | `AA` |
| `settings.concurrency` | 1 to 10 pages at the same time | 2 |

A missing setting takes its default. Invalid values are refused with `400` and the errors per field, keyed as in the body (`name`, `baseUrl`, `settings.maxPages`, …).

The WCAG version and level choose which rules the engine runs (best practices are always included). A scan still checks a single page at desktop size; the page limit, the patterns, the viewports and the concurrency are stored for whole-site scanning.

When the projects were introduced, existing scans were moved into one project per site (scheme, host and port), named after the host and with the default settings.

### Accounts and sessions

- Accounts are local (ASP.NET Core Identity) and stored in PostgreSQL. Passwords are stored as salted PBKDF2 hashes and must be at least 12 characters long.
- The session is an `HttpOnly`, `SameSite=Strict` cookie that expires after 8 hours without use. Cookie encryption keys are kept in the database, so sessions survive a restart. The cookie is marked `Secure` when the request arrives over HTTPS.
- After 5 wrong passwords in a row an account is locked for 15 minutes. Setup, sign-in and password changes are limited to 10 requests per minute per client address. A wrong password and an unknown address get the same answer.
- Changing the password ends the user's other sessions within a minute.
- Requests that change something (`POST`, `PUT`, `PATCH`, `DELETE`) must carry the request token: `GET /api/session` sets a readable `XSRF-TOKEN` cookie, and the interface sends its value in the `X-XSRF-TOKEN` header. Sign-in, sign-out and setup issue a new token, because tokens are tied to the user.
- There is one role for now; the account model has role tables so roles can be added later.
- The limits can be changed in the `Accounts` configuration section (`AttemptLimit`, `AttemptWindow`, `MaxFailedAttempts`, `LockoutDuration`, `SessionLifetime`), for example with environment variables such as `Accounts__AttemptLimit=20`.
- Behind a reverse proxy, every request appears to come from the proxy, so the per-address limit applies to all clients together.
