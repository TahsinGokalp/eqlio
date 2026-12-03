#!/usr/bin/env bash
# Starts Eqlio from compose.yml, with images built from this copy of the source (compose.build.yml), with no
# route outside (see compose.offline.yml) and scans the test site on the internal network. Images are built and
# pulled first, while there is network access.
#
#   tests/install/offline-check.sh            (from the repository root)
set -euo pipefail
cd "$(dirname "$0")/../.."

export COMPOSE_PROJECT_NAME=${COMPOSE_PROJECT_NAME:-eqlio-offline-check}
export POSTGRES_PASSWORD=${POSTGRES_PASSWORD:-$(openssl rand -hex 24)}
export PROBE_STATE=$(mktemp -d)
chmod 777 "$PROBE_STATE"
files=(-f compose.yml -f compose.build.yml -f tests/install/compose.offline.yml)

cleanup() { docker compose "${files[@]}" --profile probe down -v --remove-orphans >/dev/null 2>&1 || true; rm -rf "$PROBE_STATE"; }
trap cleanup EXIT

# EQLIO_PREBUILT=1: the api and worker images are already there under the project's names (CI builds them
# with its layer cache).
if [ -z "${EQLIO_PREBUILT:-}" ]; then
  docker compose "${files[@]}" --profile probe build
fi
docker compose "${files[@]}" --profile probe pull --ignore-buildable --quiet

docker compose "${files[@]}" up -d --wait
echo "Containers without a route outside:"
docker compose "${files[@]}" ps --format '{{.Service}}: {{.Status}}'

# Nothing can leave this network: name lookups of outside names fail inside it.
if docker compose "${files[@]}" exec -T api bash -c 'exec 3<>/dev/tcp/example.com/80' 2>/dev/null; then
  echo "The api container reached example.com; the network is not offline." >&2
  exit 1
fi

docker compose "${files[@]}" run --rm -T probe scan
echo "Offline check passed."
