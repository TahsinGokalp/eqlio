#!/usr/bin/env bash
# Lints the Helm chart and renders it with every values file in deploy/helm/eqlio/ci, and checks that settings that
# cannot work stop the render with a message. With kubeconform on the PATH, the rendered manifests are also checked
# against the Kubernetes schemas. Needs helm; no cluster.
set -euo pipefail
cd "$(dirname "$0")/../../deploy/helm/eqlio"

out=$(mktemp)
trap 'rm -f "$out"' EXIT

for values in ci/*-values.yaml; do
  echo "== $values"
  helm lint . --strict -f "$values"
  helm template eqlio . -f "$values" >"$out"
  if command -v kubeconform >/dev/null; then
    kubeconform -strict -summary <"$out"
  fi
done

# Each of these must fail with the given message.
expect_failure() {
  local message=$1
  shift
  if helm template eqlio . "$@" >"$out" 2>&1; then
    echo "expected a failure with: $*" >&2
    exit 1
  fi
  grep -q "$message" "$out" || { echo "expected '$message', got:" >&2; cat "$out" >&2; exit 1; }
  echo "refused as expected: $message"
}

expect_failure "Set database.host" --set database.existingSecret=x
expect_failure "no default database password" --set database.host=db.example.org
expect_failure "the volumes are not shared" \
  --set database.host=db.example.org --set database.existingSecret=x --set api.replicaCount=2
expect_failure "set migrations.job=true" \
  --set database.host=db.example.org --set database.existingSecret=x --set api.replicaCount=2 \
  --set persistence.accessMode=ReadWriteMany --set migrations.job=false

echo "The chart renders."
