#!/usr/bin/env bash
# Backs up one installation with scripts/backup.sh and restores it into a new, empty one with
# scripts/restore.sh, then checks that the scan, a screenshot and an encrypted AI key are readable there.
# Both installations run without a route outside (see compose.offline.yml).
#
#   tests/install/backup-check.sh            (from the repository root)
set -euo pipefail
cd "$(dirname "$0")/../.."

export COMPOSE_FILE=compose.yml:compose.build.yml:tests/install/compose.offline.yml
export PROBE_STATE=$(mktemp -d)
backups=$(mktemp -d)
chmod 777 "$PROBE_STATE"

cleanup() {
  for project in eqlio-backup-source eqlio-backup-target; do
    COMPOSE_PROJECT_NAME=$project POSTGRES_PASSWORD=x docker compose --profile probe down -v --remove-orphans >/dev/null 2>&1 || true
  done
  rm -rf "$PROBE_STATE" "$backups"
}
trap cleanup EXIT

echo "== Source installation"
export COMPOSE_PROJECT_NAME=eqlio-backup-source POSTGRES_PASSWORD=$(openssl rand -hex 24)
# EQLIO_PREBUILT=1: the api and worker images are already there under the project's names (CI builds them
# with its layer cache).
if [ -z "${EQLIO_PREBUILT:-}" ]; then
  docker compose --profile probe build
fi
docker compose up -d --wait
docker compose run --rm -T probe seed
scripts/backup.sh "$backups"
docker compose --profile probe down -v

echo "== New, empty installation with another database password"
export COMPOSE_PROJECT_NAME=eqlio-backup-target POSTGRES_PASSWORD=$(openssl rand -hex 24)
docker compose up -d --wait
scripts/restore.sh "$backups"/eqlio-* --yes
docker compose run --rm -T probe verify
echo "Backup check passed."
