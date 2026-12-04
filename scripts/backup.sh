#!/usr/bin/env bash
# Backs up an Eqlio installation: the database, the stored files (screenshots, reports) and the key rings
# that encrypt stored secrets and the sign-in details of scanned sites. Run it from the directory with compose.yml and .env.
#
#   scripts/backup.sh [target directory]      (default: ./backups)
#
# The backup is a directory named eqlio-<UTC time> with database.dump, files.tar, manifest.txt and
# SHA256SUMS. It contains the key rings and the encrypted secrets together: keep it as private as the
# server itself, and copy it somewhere else. When the key rings are encrypted with a certificate
# (compose.key-certificate.yml), the certificate is not part of the backup: restoring needs it too.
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

echo "- files and key rings"
docker compose run --rm --no-deps -T --entrypoint tar api -C /app -cf - storage keys site-keys > "$dir/files.tar"

migration=$(docker compose exec -T db psql -U eqlio -d eqlio -tAc \
  'SELECT max("MigrationId") FROM "__EFMigrationsHistory"' 2>/dev/null || true)

# Whether the key rings are encrypted with a certificate: then the backup is of no use without that certificate.
encrypted=$(docker compose exec -T db psql -U eqlio -d eqlio -tAc \
  'SELECT count(*) FILTER (WHERE "Xml" LIKE '\''%EncryptedXmlDecryptor%'\''), count(*) FROM "DataProtectionKeys"' 2>/dev/null || true)
secret_keys=$(tar -xOf "$dir/files.tar" --wildcards 'keys/*.xml' 'site-keys/*.xml' 2>/dev/null | grep -c '<key ' || true)
secret_encrypted=$(tar -xOf "$dir/files.tar" --wildcards 'keys/*.xml' 'site-keys/*.xml' 2>/dev/null | grep -c 'EncryptedXmlDecryptor' || true)
IFS='|' read -r session_encrypted session_keys <<< "${encrypted:-0|0}"
if [ "$((session_keys + secret_keys))" -eq 0 ]; then
  key_rings="no keys yet"
elif [ "$session_encrypted" -eq "$session_keys" ] && [ "$secret_encrypted" -eq "$secret_keys" ]; then
  key_rings="encrypted with a certificate"
elif [ "$((session_encrypted + secret_encrypted))" -eq 0 ]; then
  key_rings="not encrypted"
else
  key_rings="partly encrypted with a certificate"
fi

{
  echo "created: $stamp"
  echo "latest migration: ${migration:-unknown}"
  echo "database bytes: $(wc -c < "$dir/database.dump")"
  echo "files: $(tar -tf "$dir/files.tar" | grep -vc '/$')"
  echo "key rings: $key_rings"
} > "$dir/manifest.txt"

(cd "$dir" && sha256sum database.dump files.tar manifest.txt > SHA256SUMS)

cat "$dir/manifest.txt"
if [ "$key_rings" != "not encrypted" ] && [ "$key_rings" != "no keys yet" ]; then
  echo "The certificate that encrypts the key rings is not in the backup; keep it and its password apart from it."
fi
echo "Done: $dir"
