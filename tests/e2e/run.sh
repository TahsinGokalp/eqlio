#!/usr/bin/env bash
# Runs the end-to-end test: builds and starts a clean installation from compose.dev.yml with a test site and a fake
# AI provider (compose.e2e.yml), runs the Playwright scenario against it, and removes everything again.
#
#   tests/e2e/run.sh              (from the repository root)
#   KEEP=1 tests/e2e/run.sh       leaves the stack running afterwards
#
# The Playwright report is written to tests/e2e/report, failure traces to tests/e2e/results.
set -euo pipefail
cd "$(dirname "$0")/../.."

export E2E_UID=$(id -u) E2E_GID=$(id -g)
files=(-f compose.dev.yml -f tests/e2e/compose.e2e.yml)

cleanup() {
  if [ "${KEEP:-}" != 1 ]; then
    docker compose "${files[@]}" --profile e2e down -v --remove-orphans >/dev/null 2>&1 || true
  fi
}
trap cleanup EXIT

# EQLIO_PREBUILT=1: the api and worker images are already there under the project's names (CI builds them
# with its layer cache).
if [ -z "${EQLIO_PREBUILT:-}" ]; then
  docker compose "${files[@]}" build
fi
# A clean installation every time.
docker compose "${files[@]}" --profile e2e down -v --remove-orphans >/dev/null 2>&1 || true
docker compose "${files[@]}" up -d --wait
docker compose "${files[@]}" run --rm -T runner
