# Development

## Layout

| Path | What it is |
|---|---|
| `src/Eqlio.Core` | Entities, database context and migrations, shared service setup |
| `src/Eqlio.Scanner` | Opens pages in a browser (Playwright) and runs the rule engine (axe-core) |
| `src/Eqlio.Api` | HTTP API; also serves the built web interface |
| `src/Eqlio.Worker` | Background worker that runs queued scans (Hangfire) |
| `web` | Web interface: Vue, TypeScript, Vite, vue-i18n (English, Turkish, German) |
| `tests/Eqlio.Tests` | Unit tests |
| `docker`, `compose.yml` | Container images and the Compose stack |

The API and the worker are separate images. The worker carries the browser, so it is the large one.

## Run with Docker

```sh
cp .env.example .env   # set POSTGRES_PASSWORD
docker compose up -d --build
```

Open <http://localhost:8080>. The port is bound to localhost only; change `EQLIO_PORT` in `.env` if 8080 is taken.

> This is an early skeleton. There are no user accounts yet, so do not expose it to a network you do not trust.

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

## Database migrations

```sh
dotnet tool restore
dotnet ef migrations add <Name> -p src/Eqlio.Core -s src/Eqlio.Api -o Data/Migrations
```

Migrations are applied when the API starts.

## API

| Method | Path | Purpose |
|---|---|---|
| `POST` | `/api/scans` | Queue a scan. Body: `{ "url": "https://example.com" }` |
| `GET` | `/api/scans` | The 50 most recent scans |
| `GET` | `/api/scans/{id}` | One scan with its issues |
| `GET` | `/healthz` | Health check |
