# Development

## Layout

| Path | What it is |
|---|---|
| `src/Eqlio.Core` | Entities, database context and migrations, shared service setup |
| `src/Eqlio.Scanner` | Opens pages in a browser (Playwright) and runs the rule engine (axe-core) |
| `src/Eqlio.Api` | HTTP API; also serves the built web interface |
| `src/Eqlio.Worker` | Background worker that runs queued scans (Hangfire) |
| `web` | Web interface: Vue, TypeScript, Vite, vue-i18n (English, Turkish, German) |
| `tests/Eqlio.Tests` | Unit tests, and API integration tests that start a PostgreSQL container (Docker required) |
| `docker`, `compose.yml` | Container images and the Compose stack |

The API and the worker are separate images. The worker carries the browser, so it is the large one.

## Run with Docker

```sh
cp .env.example .env   # set POSTGRES_PASSWORD
docker compose up -d --build
```

Open <http://localhost:8080>. The port is bound to localhost only; change `EQLIO_PORT` in `.env` if 8080 is taken.

> This is an early skeleton. The API requires an account, but the web interface has no sign-in pages yet. Serve it over HTTPS (for example behind a reverse proxy) before exposing it to a network you do not trust.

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
npm --prefix web run build
```

Continuous integration (`.github/workflows/ci.yml`) runs on every pull request and on pushes to `develop` and `main`. It restores, builds and tests `Eqlio.slnx` in Release mode, installs the web dependencies with `npm ci` and builds the web interface, and builds the API and worker images from `docker/api.Dockerfile` and `docker/worker.Dockerfile` without pushing them. NuGet packages, npm downloads and Docker layers are cached between runs. A failing step marks the pull request as failed.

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
| `POST` | `/api/scans` | Queue a scan. Body: `{ "url": "https://example.com" }` |
| `GET` | `/api/scans` | The 50 most recent scans |
| `GET` | `/api/scans/{id}` | One scan with its issues |
| `GET` | `/healthz` | Health check |

### Accounts and sessions

- Accounts are local (ASP.NET Core Identity) and stored in PostgreSQL. Passwords are stored as salted PBKDF2 hashes and must be at least 12 characters long.
- The session is an `HttpOnly`, `SameSite=Strict` cookie that expires after 8 hours without use. Cookie encryption keys are kept in the database, so sessions survive a restart. The cookie is marked `Secure` when the request arrives over HTTPS.
- After 5 wrong passwords in a row an account is locked for 15 minutes. Setup, sign-in and password changes are limited to 10 requests per minute per client address. A wrong password and an unknown address get the same answer.
- Changing the password ends the user's other sessions within a minute.
- Requests that change something (`POST`, `PUT`, `PATCH`, `DELETE`) must carry the request token: `GET /api/session` sets a readable `XSRF-TOKEN` cookie, and the interface sends its value in the `X-XSRF-TOKEN` header. Sign-in, sign-out and setup issue a new token, because tokens are tied to the user.
- There is one role for now; the account model has role tables so roles can be added later.
- The limits can be changed in the `Accounts` configuration section (`AttemptLimit`, `AttemptWindow`, `MaxFailedAttempts`, `LockoutDuration`, `SessionLifetime`), for example with environment variables such as `Accounts__AttemptLimit=20`.
- Behind a reverse proxy, every request appears to come from the proxy, so the per-address limit applies to all clients together.
