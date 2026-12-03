#!/usr/bin/env bash
# Starts the API from compose.yml, takes the embed code for "Load it from this Eqlio installation" from it, and
# runs the toolbar's embed check with it: a page on another origin loads the toolbar from the installation, and
# a changed integrity value must make the browser refuse the script.
#
#   tests/install/embed-check.sh            (from the repository root; needs Node, the
#                                            toolbar built and its browser: npm --prefix toolbar ci,
#                                            npm --prefix toolbar run build, npx playwright-core
#                                            install chromium in toolbar/)
set -euo pipefail
cd "$(dirname "$0")/../.."

export COMPOSE_PROJECT_NAME=${COMPOSE_PROJECT_NAME:-eqlio-embed-check}
# The API image built from this copy of the source.
export COMPOSE_FILE=compose.yml:compose.build.yml
export POSTGRES_PASSWORD=${POSTGRES_PASSWORD:-$(openssl rand -hex 24)}
export EQLIO_PORT=${EQLIO_PORT:-$(python3 -c 'import socket; s = socket.socket(); s.bind(("127.0.0.1", 0)); print(s.getsockname()[1])')}
work=$(mktemp -d)

cleanup() { docker compose down -v --remove-orphans >/dev/null 2>&1 || true; rm -rf "$work"; }
trap cleanup EXIT

if [ -z "${EQLIO_PREBUILT:-}" ]; then
  docker compose build api
fi
docker compose up -d --wait api

base=http://127.0.0.1:$EQLIO_PORT
jar=$work/cookies
call() {
  local method=$1 path=$2 body=${3:-}
  local token
  token=$(awk '$6 == "XSRF-TOKEN" { print $7 }' "$jar" 2>/dev/null || true)
  curl -fsS -b "$jar" -c "$jar" -X "$method" -H 'Content-Type: application/json' \
    ${token:+-H "X-XSRF-TOKEN: $token"} ${body:+--data "$body"} "$base$path"
}

call GET /api/session >/dev/null
call POST /api/setup '{"email":"admin@example.org","password":"correct horse battery"}' >/dev/null
call GET /api/session >/dev/null
info=$(call GET /api/toolbar)

# The same tag as hostedEmbed in web/src/lib/toolbar.ts writes on the project page.
python3 -I - "$info" "$base" > "$work/embed.html" <<'PY'
import json, sys
info, origin = json.loads(sys.argv[1]), sys.argv[2]
assert info["available"] and info["path"] and info["integrity"], info
print(f'<script src="{origin}{info["path"]}"\n'
      f'  integrity="{info["integrity"]}"\n'
      f'  crossorigin="anonymous" defer\n'
      f'  data-position="right" data-color="#1d4ed8" data-lang="en"></script>')
PY
cat "$work/embed.html"

node toolbar/scripts/embed-check.mjs --hosted "$work/embed.html"
echo "Embed check passed."
