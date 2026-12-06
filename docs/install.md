# Installing Eqlio

Eqlio runs on your own server with Docker Compose: a PostgreSQL database, the API (which also serves the web interface) and a scan worker with a headless browser. One installation serves one organisation. The API and worker images of every release are published to the GitHub Container Registry (`ghcr.io/tahsingokalp/eqlio-api`, `ghcr.io/tahsingokalp/eqlio-worker`), so an installation does not need to build anything.

- [Requirements](#requirements)
- [Install](#install)
- [Building the images from source](#building-the-images-from-source)
- [Settings](#settings)
- [Behind a reverse proxy](#behind-a-reverse-proxy)
- [Outgoing proxy](#outgoing-proxy)
- [Network access and privacy](#network-access-and-privacy)
- [Limits and hardening](#limits-and-hardening)
- [Health checks](#health-checks)
- [Backups](#backups)
- [Upgrading](#upgrading)
- [Checking an installation](#checking-an-installation)
- [Removing Eqlio](#removing-eqlio)

## Requirements

- Linux on x86-64 with Docker Engine 24 or newer and the Compose plugin 2.24 or newer (`docker compose version`).
- 2 CPU cores and 4 GB of memory at least; scans of large sites are faster with more.
- About 3 GB of disk for the images, plus room for the database and screenshots.
- Internet access while the images are pulled. Running Eqlio afterwards needs none; see [Network access and privacy](#network-access-and-privacy).
- `git` and `openssl` for the steps below.

## Install

Pick the latest version on the [releases page](https://github.com/TahsinGokalp/eqlio/releases) and use it in place of `0.1.0` below:

```sh
git clone --depth 1 --branch v0.1.0 https://github.com/TahsinGokalp/eqlio.git
cd eqlio
cp .env.example .env
sed -i "s/^POSTGRES_PASSWORD=.*/POSTGRES_PASSWORD=$(openssl rand -hex 24)/" .env
sed -i "s/^EQLIO_VERSION=.*/EQLIO_VERSION=0.1.0/" .env
docker compose up -d --wait
```

The repository gives `compose.yml`, the backup scripts and `.env.example` of that version; `EQLIO_VERSION` makes Compose pull the images of the same version. Pulling them takes a few minutes at most. When the command returns, every container is running and healthy. Open <http://localhost:8080> on the server (or through an SSH tunnel, `ssh -L 8080:localhost:8080 <server>`): the first visit asks you to create the administrator account.

The web interface is bound to `127.0.0.1` only. To reach it from other machines, put a [reverse proxy](#behind-a-reverse-proxy) with HTTPS in front of it.

There is no default database password. Without `POSTGRES_PASSWORD` the stack does not start, and Compose says why:

```text
required variable POSTGRES_PASSWORD is missing a value: Set POSTGRES_PASSWORD in the .env file next to compose.yml (see docs/install.md). Eqlio has no default database password.
```

Use letters and digits only (as `openssl rand -hex 24` gives), because the password is also part of a connection string. The password is set when the database is created; changing it in `.env` later does not change it in the database.

`compose.dev.yml` is for development only: it has a fixed password and none of the limits below.

## Building the images from source

To build the API and worker images from your copy of the repository instead of pulling them, for example to run changes of your own, add `compose.build.yml` to `.env`:

```sh
COMPOSE_FILE=compose.yml:compose.build.yml
```

Then build and start with `docker compose up -d --build --wait`. With the line in `.env`, every `docker compose` command and the backup scripts use the built images, which are named `eqlio-api` and `eqlio-worker`. `EQLIO_VERSION` is not used then. Building needs internet access (packages and the browser are downloaded), about 6 GB of disk while it runs, and takes several minutes.

To build behind an [outgoing proxy](#outgoing-proxy), pass it to the build: `docker compose build --build-arg HTTP_PROXY=http://proxy.example.org:3128 --build-arg HTTPS_PROXY=http://proxy.example.org:3128`, then `docker compose up -d --wait`.

## Settings

All settings are in `.env`, next to `compose.yml`. Apply a change with `docker compose up -d`.

| Setting | Meaning | Default |
|---|---|---|
| `POSTGRES_PASSWORD` | The database password | required |
| `EQLIO_VERSION` | The version of the images to pull, for example `0.1.0`. `0.1` follows that version's fixes, `latest` follows every release | `latest` |
| `EQLIO_BIND` | The host address the web interface listens on | `127.0.0.1` |
| `EQLIO_PORT` | The host port of the web interface | `8080` |
| `EQLIO_PUBLIC_URL` | The address people and other sites use to reach Eqlio, for example `https://eqlio.example.org`. Used in the visitor toolbar's embed code, in the reports' links to the rules' help pages ([reports.md](reports.md#help-links)), and in the links of alert e-mails and webhook events; without it the first two use the address the interface was opened at, and alerts carry no links | none |
| `EQLIO_REPORT_SHARING` | `false` turns off sharing reports by link: no link can be created and existing links answer 404 until it is turned back on ([reports.md](reports.md#sharing-by-link)) | `true` |
| `EQLIO_TRUSTED_PROXIES` | Addresses or networks of the reverse proxy, comma-separated, or `*`; see below | none |
| `EQLIO_ALLOWED_PRIVATE_TARGETS` | Internal sites the scanner may open and [webhooks](webhooks.md) may be sent to, comma-separated: host names, `*.domains`, addresses or networks ([details](development.md#scan-targets-and-internal-networks)) | none |
| `HTTP_PROXY`, `HTTPS_PROXY`, `NO_PROXY` | The organisation's proxy for outgoing requests; see [Outgoing proxy](#outgoing-proxy) | none |
| `EQLIO_SCAN_CONCURRENCY` | Scans started by someone that the worker runs at the same time; scheduled scans have their own limit, `Scanner__ScheduledConcurrency` (default 1), which can be set as below ([Scheduled scans](scheduled-scans.md)) | `2` |
| `EQLIO_API_CPUS`, `EQLIO_API_MEMORY` | Limits of the API container | `2`, `1g` |
| `EQLIO_WORKER_CPUS`, `EQLIO_WORKER_MEMORY` | Limits of the worker container | `2`, `3g` |
| `EQLIO_DB_CPUS`, `EQLIO_DB_MEMORY` | Limits of the database container | `2`, `1g` |

Other settings of the API and the worker (account limits, screenshot limits, [single sign-on](single-sign-on.md#settings-of-the-api) and so on, described in [development.md](development.md)) can be added in a `compose.override.yml` next to `compose.yml`, which Compose reads automatically:

```yaml
services:
  api:
    environment:
      Accounts__SessionLifetime: "04:00:00"
```

## Behind a reverse proxy

Serve Eqlio over HTTPS before anyone uses it over a network. Keep `EQLIO_BIND=127.0.0.1` and let a reverse proxy on the same server terminate HTTPS and pass requests to `127.0.0.1:8080`. Eqlio must be at the root of its host name (`https://eqlio.example.org/`); a sub-path such as `https://example.org/eqlio/` is not supported.

In `.env`:

```sh
EQLIO_PUBLIC_URL=https://eqlio.example.org
EQLIO_TRUSTED_PROXIES=*
```

`EQLIO_TRUSTED_PROXIES` makes Eqlio read the `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host` headers, so it knows the visitor's address (for the sign-in limits) and that the request came over HTTPS (session cookies are then marked `Secure`). Trust only senders that are your proxy: `*` is safe while the port is bound to `127.0.0.1`, because then only the server itself can reach it. If the proxy runs on another machine, bind to an address it can reach and list the proxy's address instead, for example `EQLIO_TRUSTED_PROXIES=10.0.0.5`. Without the setting the headers are ignored. With `*`, only the last address in `X-Forwarded-For` (the one your proxy added) is used, because any address could be a proxy.

Caddy, which gets a certificate by itself:

```text
eqlio.example.org {
    reverse_proxy 127.0.0.1:8080
}
```

nginx:

```nginx
server {
    listen 443 ssl;
    http2 on;
    server_name eqlio.example.org;
    ssl_certificate     /etc/ssl/eqlio/fullchain.pem;
    ssl_certificate_key /etc/ssl/eqlio/privkey.pem;

    location / {
        proxy_pass http://127.0.0.1:8080;
        proxy_set_header Host $host;
        # The visitor's address only: a header the visitor sent is not passed on.
        proxy_set_header X-Forwarded-For $remote_addr;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_set_header X-Forwarded-Host $host;
        # AI explanations are streamed; pass them on as they arrive.
        proxy_buffering off;
        proxy_read_timeout 300s;
    }
}
```

## Outgoing proxy

If the server reaches the internet only through a proxy, set it in `.env`:

```sh
HTTP_PROXY=http://proxy.example.org:3128
HTTPS_PROXY=http://proxy.example.org:3128
NO_PROXY=intranet.example.org,.corp.example.org,10.0.0.0/8
```

- **AI providers** are called from the API through the proxy, unless their host is in `NO_PROXY`.
- **Scanned sites**: the browser's traffic goes through the worker's own filtering proxy, which checks every host against the [internal network rules](development.md#scan-targets-and-internal-networks) and then passes the connection on through your proxy, unless the host is in `NO_PROXY`. The worker still resolves each name itself for the check, so it needs a DNS server that answers for public names too. Through a proxy, the proxy resolves the name again and connects itself.
- **The check cannot cover what your proxy does.** The worker hands the proxy the host name, not the address it checked, so the proxy's own rules by name keep working. A name that answers the worker with a public address and the proxy with an internal one (DNS rebinding) is then reached by the proxy inside your network. If your proxy can reach internal networks, let it refuse internal and link-local destinations itself (at least `127.0.0.0/8`, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `169.254.0.0/16` and their IPv6 counterparts), or put the internal hosts in `NO_PROXY` so the worker connects to them directly and checks them.
- Only `http://` proxy addresses are supported, optionally with a user name and password (`http://user:password@proxy:3128`, special characters percent-encoded). `ALL_PROXY` is used when the others are not set. `NO_PROXY` takes host names (which also match their subdomains), addresses, networks in CIDR notation, each optionally with `:port`, or `*`.
- A proxy that refuses a connection makes that page fail with a message naming the host.

The images are pulled by Docker itself, which does not read `.env`: behind a proxy, set it in [Docker's own proxy settings](https://docs.docker.com/engine/daemon/proxy/). To build the images instead, see [Building the images from source](#building-the-images-from-source).

## Network access and privacy

Eqlio sends no telemetry, checks for no updates and loads nothing from the internet for itself: the web interface, its fonts, the rule engine and the rule help pages are all part of the images. Outgoing requests happen only when someone asks for them:

| Request | When |
|---|---|
| The sites and pages you scan, with everything they load | When a scan runs |
| The AI providers you set up | Only after a provider is set up and a task is given a model; then for explanations, suggested fixes and connection tests |
| The mail server you set up | Only after one is set up in **Settings → E-mail**; then for test messages and the alerts of projects with recipients ([alerts.md](alerts.md)) |
| The webhooks you add | For each event a project's webhook is subscribed to, and for test events ([webhooks.md](webhooks.md)) |

So Eqlio works without internet access, for example to scan sites on an internal network. The repository includes a check that starts the stack on a Docker network without any route outside and scans a test site on that network ([Checking an installation](#checking-an-installation)).

The images need internet access while they are pulled. For a server without any, pull them on another machine and copy them over:

```sh
# on a machine with internet access, in a copy of the repository with .env set to the version
docker compose pull
docker save $(docker compose config --images) | gzip > eqlio-images.tar.gz

# on the server, in a copy of the repository with the same version and EQLIO_VERSION
gunzip -c eqlio-images.tar.gz | docker load
docker compose up -d --wait
```

## Limits and hardening

`compose.yml` sets up the containers for production:

- Each container restarts unless stopped, has CPU and memory limits (see [Settings](#settings)) and keeps at most 50 MB of logs.
- The API and the worker run as a non-root user without any Linux capabilities, with a read-only file system; only their volumes and a temporary directory in memory are writable. The database runs with a read-only file system apart from its data volume.
- No container can gain new privileges (`no-new-privileges`).
- Only the web interface's port is published, on `127.0.0.1`.
- The web interface is sent with a content security policy that allows scripts only from the installation, and may not be shown in a frame on another site (`frame-ancestors 'none'`, `X-Frame-Options: DENY`).

Data is kept in three volumes:

| Volume | Holds |
|---|---|
| `db-data` | The database |
| `storage` | Screenshots and reports |
| `keys` | The key ring that encrypts stored secrets: AI provider keys, the mail password, webhook secrets. It is kept apart from the database on purpose, so a copy of the database alone does not reveal them. Only the API has it. Without it, the stored secrets must be entered again |
| `site-keys` | The key ring that encrypts the sign-in details of scanned sites ([site-authentication.md](site-authentication.md)). The API and the worker share it; the worker, which opens pages from the internet, never gets the `keys` volume. Without it, the sign-in details must be entered again |

Session keys are stored in the database, so sessions survive a restart.

The key rings, the session keys in the database and the `keys` and `site-keys` volumes, are stored unencrypted unless a certificate is set up ([below](#encrypting-the-key-rings)). Whoever can read the database or the volume can then read them; the API says so in its log when it starts (`No XML encryptor configured`).

### Encrypting the key rings

A certificate encrypts the key rings, so that a copy of the database or of the `keys` and `site-keys` volumes, or a backup, is of no use without it. It is optional: without one, Eqlio works as described above.

1. Make a certificate with its private key as a PKCS #12 file next to `compose.yml` (here valid for ten years; Eqlio does not check its dates):

   ```sh
   openssl req -x509 -newkey rsa:3072 -nodes -days 3650 -subj "/CN=Eqlio key ring" -keyout key.pem -out certificate.pem
   openssl pkcs12 -export -inkey key.pem -in certificate.pem -out key-ring.pfx -passout pass:<password>
   rm key.pem certificate.pem
   sudo chown 1654 key-ring.pfx && chmod 400 key-ring.pfx   # 1654 is the API's and the worker's user in the containers
   ```

2. In `.env`, add `compose.key-certificate.yml` and the password:

   ```sh
   COMPOSE_FILE=compose.yml:compose.key-certificate.yml
   EQLIO_KEY_CERTIFICATE_PASSWORD=<password>
   # EQLIO_KEY_CERTIFICATE=/path/to/key-ring.pfx   if it is not ./key-ring.pfx
   ```

   With `compose.build.yml`, list all three: `COMPOSE_FILE=compose.yml:compose.build.yml:compose.key-certificate.yml`.

3. `docker compose up -d --wait`.

The API and the worker refuse to start when the file cannot be read, the password is wrong or the file has no RSA private key, and names the setting in its log.

Keys made from then on are encrypted; keys made before stay readable and unencrypted until they expire (after 90 days new ones replace them). For everything to be encrypted at once, remove the old keys and start again; everyone then signs in again and the stored secrets, such as AI provider keys, must be entered again:

```sh
docker compose stop api worker
docker compose exec db psql -U eqlio -d eqlio -c 'DELETE FROM "DataProtectionKeys"'
docker compose run --rm --no-deps --entrypoint bash api -c 'rm -f /app/keys/*.xml /app/site-keys/*.xml'
docker compose up -d --wait
```

**Keep the certificate and its password apart from the backups, and do not lose them.** Without them, the encrypted keys cannot be read: everyone has to sign in again and the stored secrets have to be entered again. The scans, issues and reports are not affected.

To replace the certificate, keep the previous one so that the keys it encrypted can still be read, and give it to the API in a `compose.override.yml`:

```yaml
services:
  api:
    environment:
      DataProtection__PreviousCertificates__0__Path: /run/secrets/previous-key-ring-certificate
      DataProtection__PreviousCertificates__0__Password: ${EQLIO_PREVIOUS_KEY_CERTIFICATE_PASSWORD}
    secrets:
      - previous-key-ring-certificate
secrets:
  previous-key-ring-certificate:
    file: ./previous-key-ring.pfx
```

New keys are encrypted with the new certificate. Remove the previous one once all keys it encrypted have expired, after 90 days.

## Health checks

| Container | Check |
|---|---|
| `db` | `pg_isready` |
| `api` | `GET /healthz` answers `200` with `{"status":"ok"}` when the API can reach the database, `503` otherwise |
| `worker` | The worker touches a file every 30 seconds while it can reach the database; the check fails when the file is older than two minutes |

`docker compose ps` shows the state of each. A monitoring system can ask `/healthz` through the reverse proxy.

## Backups

`scripts/backup.sh` copies the database, the stored files and the key rings into a new directory, and `scripts/restore.sh` puts such a copy back. Run both from the directory with `compose.yml` and `.env`.

```sh
scripts/backup.sh                     # into ./backups/eqlio-<UTC time>
scripts/backup.sh /mnt/backup/eqlio   # or another directory
```

A backup is a directory with `database.dump` (PostgreSQL custom format), `files.tar` (the `storage`, `keys` and `site-keys` volumes), `manifest.txt` (time, latest database migration, sizes, whether the key rings are encrypted with a certificate) and `SHA256SUMS`. Eqlio can keep running while it is made; a scan that finishes during the backup may be in the database but miss some screenshots in the copy. For a copy without that gap, stop the worker first (`docker compose stop worker`, then `docker compose start worker`; interrupted scans resume).

**A backup contains the key rings together with the encrypted secrets.** Keep backups as private as the server, store them on another machine, and test restoring now and then. Without a certificate, whoever has a backup can read the stored secrets and forge sessions.

With the key rings [encrypted with a certificate](#encrypting-the-key-rings), the certificate is not in the backup. Restoring then needs the same certificate (and its password) set up in the installation the backup goes into; `scripts/restore.sh` warns when the backup's key rings are encrypted and the installation has no certificate. Without it the restore still works, but everyone signs in again and the stored secrets must be entered again.

To restore, into the same or a new installation:

```sh
scripts/restore.sh backups/eqlio-20261203T102301Z
```

The script checks the backup's checksums, asks for confirmation (or takes `--yes`), stops the API and the worker, replaces the database, the stored files and the key rings, and starts everything again. The installation may be new and empty, and its database password does not have to match the old one. A backup of an older version can be restored into a newer one: the missing migrations are applied when the API starts. A backup of a newer version cannot be restored into an older one.

To restore by hand: `pg_restore --no-owner` the dump into an empty `eqlio` database, and extract `files.tar` into `/app` of a container that has the `storage` and `keys` volumes, before the API starts.

## Database maintenance

The database container runs PostgreSQL's autovacuum, which marks the room of deleted rows for reuse. After a [retention clean-up](retention.md) or a deletion of scan data the database therefore stops growing, but its files on disk do not get smaller.

To see how much each table takes:

```sh
docker compose exec db psql -U eqlio -d eqlio -c "SELECT relname, pg_size_pretty(pg_total_relation_size(relid)) FROM pg_statio_user_tables ORDER BY pg_total_relation_size(relid) DESC LIMIT 10"
```

After removing a large share of the data, the room can be given back to the disk:

- `VACUUM (ANALYZE)` is safe while Eqlio runs; it makes room reusable and updates the planner's statistics, but seldom shrinks the files.
- `VACUUM FULL` rewrites each table into a new file and gives the rest back. It locks each table while it runs and needs free disk space as large as the table, so stop the API and the worker first and make a backup:

```sh
scripts/backup.sh
docker compose stop api worker
docker compose exec db psql -U eqlio -d eqlio -c "VACUUM (FULL, ANALYZE)"
docker compose start api worker
```

Scans that were running resume when the worker starts again. The storage page under **Settings → Storage** shows the database size before and after.

## Upgrading

1. Make a backup: `scripts/backup.sh`.
2. Read the [changelog](../CHANGELOG.md) and the [migration notes](#migration-notes) of every version you skip over.
3. Get the files of the new version, set it in `.env` and pull its images (here `0.2.0`):

   ```sh
   git fetch --depth 1 origin tag v0.2.0
   git checkout v0.2.0
   sed -i "s/^EQLIO_VERSION=.*/EQLIO_VERSION=0.2.0/" .env
   docker compose pull
   docker compose up -d --wait
   ```

   When [building from source](#building-the-images-from-source), use `docker compose up -d --build --wait` instead of the last two commands.

4. Compare `.env` with `.env.example` for new settings.

Database migrations are applied when the API starts; the worker waits for the API to be healthy. Migrations are only applied forwards. To go back to an older version, check it out, set it in `EQLIO_VERSION` and restore the backup made before the upgrade.

After an upgrade that changes the visitor toolbar, only the new version is served: sites that load the toolbar from this installation need the new embed code from the project page ([toolbar.md](toolbar.md#adding-it-to-a-site)).

Images of earlier versions can be removed with `docker image prune -a` (it removes every image no container uses).

### Migration notes

Migrations that rewrite or move existing data, and so cannot be undone without a backup:

| Migration | What it does |
|---|---|
| `Projects` | Creates a project for each site that was scanned before projects existed and moves its scans under it |
| `SitePages` | Adds the crawl settings to every project and copies them into its scans |
| `Viewports` | Marks the pages of earlier scans as checked at the desktop size |
| `Screenshots` | Adds the whole-page screenshot setting, switched off, to every project and scan |
| `ImportantPagePatterns` | Adds an empty list of important pages to the settings of every project and scan |
| `ProjectNameUnique` | Makes project names unique regardless of case in the database; where names already clash, the newer projects get ` (2)`, ` (3)` and so on |
| `UserRoles` | Makes every existing account an owner, so nobody loses a right they had; new accounts get the role they are invited with ([roles.md](roles.md)) |
| `IssueFingerprintWithoutKind` | Computes issue fingerprints again without the finding type; an element stored as two issues (a failure and an undecided result) becomes one issue, keeping the status of the one found last and the occurrences and history of both |

From the first release on, every release's notes name its migrations of this kind.

## Checking an installation

Two scripts in the repository start their own, separate stacks from `compose.yml` on a Docker network without any route outside, and remove them afterwards. They build the images from the repository with `compose.build.yml`, so they check that copy of the source; they need Docker, `openssl` and internet access for the build, and take a few minutes:

```sh
tests/install/offline-check.sh   # starts with no route outside and scans a test site on the internal network
tests/install/backup-check.sh    # backs up one installation and restores it into a new, empty one
```

## Removing Eqlio

```sh
docker compose down          # stops and removes the containers; the data stays in the volumes
docker compose down -v       # also deletes the database, screenshots, reports and the key rings
```
