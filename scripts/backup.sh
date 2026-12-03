#!/usr/bin/env bash
# Backs up an Eqlio installation: the database, the stored files (screenshots, reports) and the key ring
# that encrypts stored secrets. Run it from the directory with compose.yml and .env.
#
#   scripts/backup.sh [target directory]      (default: ./backups)
#
# The backup is a directory named eqlio-<UTC time> with database.dump, files.tar, manifest.txt and
# SHA256SUMS. It contains the key ring and the encrypted secrets together: keep it as private as the
# server itself, and copy it somewhere else.
set -euo pipefail

target=${1:-backups}
stamp=$(date -u +%Y%m%dT%H%M%SZ)
dir="$target/eqlio-$stamp"

umask 077
mkdir -p "$dir"

echo "Backing up to $dir"

# The database must be running for pg_dump; the rest of the stack may be running or stopped.
docker compose up -d --wait db >/dev/null

echo "- database"
docker compose exec -T db pg_dump -U eqlio -d eqlio --format=custom --compress=6 > "$dir/database.dump"

echo "- files and key ring"
docker compose run --rm --no-deps -T --entrypoint tar api -C /app -cf - storage keys > "$dir/files.tar"

migration=$(docker compose exec -T db psql -U eqlio -d eqlio -tAc \
  'SELECT max("MigrationId") FROM "__EFMigrationsHistory"' 2>/dev/null || true)

{
  echo "created: $stamp"
  echo "latest migration: ${migration:-unknown}"
  echo "database bytes: $(wc -c < "$dir/database.dump")"
  echo "files: $(tar -tf "$dir/files.tar" | grep -vc '/$')"
} > "$dir/manifest.txt"

(cd "$dir" && sha256sum database.dump files.tar manifest.txt > SHA256SUMS)

cat "$dir/manifest.txt"
echo "Done: $dir"
