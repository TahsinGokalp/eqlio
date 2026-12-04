#!/usr/bin/env bash
# Backs up one installation with scripts/backup.sh and restores it into a new, empty one with
# scripts/restore.sh, then checks that the scan, a screenshot, an encrypted AI key and a project's encrypted
# sign-in details are readable there.
# Both installations run without a route outside (see compose.offline.yml) and encrypt their key rings with
# the same certificate (compose.key-certificate.yml); the check also makes sure the keys stay encrypted.
#
#   tests/install/backup-check.sh            (from the repository root)
set -euo pipefail
cd "$(dirname "$0")/../.."

export COMPOSE_FILE=compose.yml:compose.build.yml:compose.key-certificate.yml:tests/install/compose.offline.yml
export PROBE_STATE=$(mktemp -d)
backups=$(mktemp -d)
certificate=$(mktemp -d)
chmod 777 "$PROBE_STATE"

# The certificate that encrypts the key rings, made as docs/install.md describes. The API's user must read it.
export EQLIO_KEY_CERTIFICATE_PASSWORD=$(openssl rand -hex 16)
export EQLIO_KEY_CERTIFICATE=$certificate/key-ring.pfx
openssl req -x509 -newkey rsa:3072 -nodes -days 30 -subj "/CN=Eqlio key ring" \
  -keyout "$certificate/key.pem" -out "$certificate/certificate.pem" 2>/dev/null
openssl pkcs12 -export -inkey "$certificate/key.pem" -in "$certificate/certificate.pem" \
  -out "$EQLIO_KEY_CERTIFICATE" -passout "pass:$EQLIO_KEY_CERTIFICATE_PASSWORD"
chmod 644 "$EQLIO_KEY_CERTIFICATE"

# Fails unless the installation has keys in every key ring and every one of them is encrypted.
check_encrypted() {
  local plain
  plain=$(docker compose exec -T db psql -U eqlio -d eqlio -tAc \
    'SELECT count(*) FILTER (WHERE "Xml" NOT LIKE '\''%EncryptedXmlDecryptor%'\''), count(*) FROM "DataProtectionKeys"')
  [ "${plain%%|*}" = 0 ] && [ "${plain##*|}" -gt 0 ] || { echo "session keys not all encrypted: $plain" >&2; exit 1; }
  docker compose run --rm --no-deps -T --entrypoint bash api -c \
    'ls /app/keys/*.xml /app/site-keys/*.xml >/dev/null && ! grep -L EncryptedXmlDecryptor /app/keys/*.xml /app/site-keys/*.xml | grep .' \
    || { echo "secrets key rings missing or not encrypted" >&2; exit 1; }
}

cleanup() {
  for project in eqlio-backup-source eqlio-backup-target; do
    COMPOSE_PROJECT_NAME=$project POSTGRES_PASSWORD=x docker compose --profile probe down -v --remove-orphans >/dev/null 2>&1 || true
  done
  rm -rf "$PROBE_STATE" "$backups" "$certificate"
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
check_encrypted
scripts/backup.sh "$backups"
grep -q '^key rings: encrypted with a certificate$' "$backups"/eqlio-*/manifest.txt
docker compose --profile probe down -v

echo "== New, empty installation with another database password"
export COMPOSE_PROJECT_NAME=eqlio-backup-target POSTGRES_PASSWORD=$(openssl rand -hex 24)
docker compose up -d --wait
scripts/restore.sh "$backups"/eqlio-* --yes
docker compose run --rm -T probe verify
check_encrypted
echo "Backup check passed."
