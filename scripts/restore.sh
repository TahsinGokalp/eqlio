#!/usr/bin/env bash
# Restores a backup made with scripts/backup.sh into this installation, replacing its database, stored
# files and key rings. Run it from the directory with compose.yml and .env.
#
#   scripts/restore.sh <backup directory> [--yes]
#
# Everything currently in this installation is deleted first. The installation may be new and empty;
# its database password does not need to match the one of the backed-up installation.
set -euo pipefail

usage() { echo "Usage: $0 <backup directory> [--yes]" >&2; exit 2; }

dir=${1:-}
[ -n "$dir" ] || usage
confirmed=${2:-}

for file in database.dump files.tar SHA256SUMS; do
  if [ ! -f "$dir/$file" ]; then
    echo "$dir/$file is missing; is this a backup made with scripts/backup.sh?" >&2
    exit 1
  fi
done

echo "Checking the backup"
(cd "$dir" && sha256sum --quiet -c SHA256SUMS)
cat "$dir/manifest.txt" 2>/dev/null || true

if grep -q '^key rings: .*encrypted with a certificate' "$dir/manifest.txt" 2>/dev/null \
  && ! docker compose config 2>/dev/null | grep -q 'DataProtection__CertificatePath'; then
  echo "Warning: the backup's key rings are encrypted with a certificate, but this installation has none set up" >&2
  echo "(compose.key-certificate.yml). Without the same certificate, everyone must sign in again and the" >&2
  echo "stored secrets, such as AI provider keys and sign-in details of scanned sites, must be entered again." >&2
fi

if [ "$confirmed" != "--yes" ]; then
  read -r -p "This deletes the current database, files and key rings of this installation. Type 'restore' to go on: " answer
  [ "$answer" = "restore" ] || { echo "Nothing was changed."; exit 1; }
fi

echo "- stopping the API and the worker"
docker compose stop api worker >/dev/null 2>&1 || true
docker compose up -d --wait db >/dev/null

echo "- database"
docker compose exec -T db psql -U eqlio -d postgres -v ON_ERROR_STOP=1 -q \
  -c 'DROP DATABASE IF EXISTS eqlio WITH (FORCE)' -c 'CREATE DATABASE eqlio OWNER eqlio'
docker compose exec -T db pg_restore -U eqlio -d eqlio --no-owner --no-privileges --exit-on-error < "$dir/database.dump"

echo "- files and key rings"
docker compose run --rm --no-deps -T --entrypoint bash api -c \
  'find /app/storage /app/keys /app/site-keys -mindepth 1 -delete && tar -C /app -xf -' < "$dir/files.tar"

echo "- starting Eqlio (migrations newer than the backup are applied now)"
docker compose up -d --wait

echo "Done."
