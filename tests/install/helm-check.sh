#!/usr/bin/env bash
# Installs the Helm chart (deploy/helm/eqlio) into the current kubectl context, which should be a throwaway local
# cluster (kind or k3d) whose network plugin enforces NetworkPolicy (k3d's does), and checks it:
#
#   1. install with the embedded database and the network policies; scan a test site that the worker may reach
#      through networkPolicy.worker.allowedCidrs, while the API pod stays out of its reach;
#   2. upgrade to EQLIO_TAG with two API copies; the migrate job runs, the data made before is still there, and a
#      session, the encrypted secrets and the screenshots work across both copies (probe.py copies).
#
# The images must already be in the cluster (for example `k3d image import` or `kind load docker-image`):
#   EQLIO_API_REPOSITORY, EQLIO_WORKER_REPOSITORY   image names without the tag
#   EQLIO_TAG                                       the version under test
#   EQLIO_PREVIOUS_TAG                              optional: install this version first and upgrade from it;
#                                                   versions without the migrate command need EQLIO_PREVIOUS_JOB=false
# Needs kubectl, helm and python3. Everything is made in the namespace EQLIO_NAMESPACE (eqlio-check), which is
# deleted at the end.
set -euo pipefail
cd "$(dirname "$0")/../.."

namespace=${EQLIO_NAMESPACE:-eqlio-check}
api_repository=${EQLIO_API_REPOSITORY:?Set EQLIO_API_REPOSITORY}
worker_repository=${EQLIO_WORKER_REPOSITORY:?Set EQLIO_WORKER_REPOSITORY}
tag=${EQLIO_TAG:?Set EQLIO_TAG}
previous_tag=${EQLIO_PREVIOUS_TAG:-$tag}
previous_job=${EQLIO_PREVIOUS_JOB:-true}
release=eqlio
state=$(mktemp -d)
forwards=()

cleanup() {
  for pid in "${forwards[@]}"; do kill "$pid" 2>/dev/null || true; done
  kubectl delete namespace "$namespace" --wait=false >/dev/null 2>&1 || true
  rm -f "$state"/*.json "$state"/*.log
  rmdir "$state" 2>/dev/null || true
}
trap cleanup EXIT

free_port() { python3 -c 'import socket; s=socket.socket(); s.bind(("127.0.0.1", 0)); print(s.getsockname()[1])'; }

# Forwards a free local port to a pod or service ($2) and sets the variable named $1 to the address.
forward() {
  local port
  port=$(free_port)
  kubectl -n "$namespace" port-forward "$2" "$port:8080" >"$state/forward-$port.log" 2>&1 &
  forwards+=("$!")
  for _ in $(seq 30); do
    if python3 -c "import socket; socket.create_connection(('127.0.0.1', $port), 1)" 2>/dev/null; then break; fi
    sleep 1
  done
  printf -v "$1" 'http://127.0.0.1:%s' "$port"
}

stop_forwards() {
  for pid in "${forwards[@]}"; do kill "$pid" 2>/dev/null || true; done
  forwards=()
}

probe() { EQLIO_SITE=http://site/ EQLIO_STATE="$state/seed.json" python3 -I tests/install/probe.py "$@"; }

kubectl create namespace "$namespace"
kubectl -n "$namespace" create configmap site --from-file=tests/install/site
kubectl -n "$namespace" apply -f - <<'EOF'
apiVersion: apps/v1
kind: Deployment
metadata:
  name: site
spec:
  selector:
    matchLabels: {app: site}
  template:
    metadata:
      labels: {app: site}
    spec:
      containers:
        - name: nginx
          image: nginx:1.29-alpine
          ports: [{containerPort: 80}]
          volumeMounts: [{name: site, mountPath: /usr/share/nginx/html}]
      volumes: [{name: site, configMap: {name: site}}]
---
apiVersion: v1
kind: Service
metadata:
  name: site
spec:
  selector: {app: site}
  ports: [{port: 80}]
EOF
kubectl -n "$namespace" rollout status deployment/site --timeout=5m
site_ip=$(kubectl -n "$namespace" get pod -l app=site -o jsonpath='{.items[0].status.podIP}')

common=(
  --namespace "$namespace" --wait --timeout 15m
  --set postgresql.enabled=true
  --set "database.password=check-$(python3 -c 'import secrets; print(secrets.token_hex(12))')"
  --set image.api.repository="$api_repository"
  --set image.worker.repository="$worker_repository"
  --set image.pullPolicy=IfNotPresent
  --set allowedPrivateTargets=site
  --set networkPolicy.enabled=true
  --set "networkPolicy.worker.allowedCidrs[0]=$site_ip/32"
  # Small requests, so that two API copies fit on a laptop's cluster.
  --set api.resources.requests.cpu=50m --set worker.resources.requests.cpu=50m
)

echo "== Install $previous_tag"
helm install "$release" deploy/helm/eqlio "${common[@]}" \
  --set image.api.tag="$previous_tag" --set image.worker.tag="$previous_tag" --set migrations.job="$previous_job"

echo "== Security context"
api_pod=$(kubectl -n "$namespace" get pod -l app.kubernetes.io/component=api -o jsonpath='{.items[0].metadata.name}')
worker_pod=$(kubectl -n "$namespace" get pod -l app.kubernetes.io/component=worker -o jsonpath='{.items[0].metadata.name}')
for pod in "$api_pod" "$worker_pod"; do
  [ "$(kubectl -n "$namespace" exec "$pod" -- id -u)" = 1654 ] || { echo "$pod does not run as user 1654" >&2; exit 1; }
  if kubectl -n "$namespace" exec "$pod" -- touch /app/written 2>/dev/null; then
    echo "$pod can write to its root file system" >&2; exit 1
  fi
done
kubectl -n "$namespace" exec "$worker_pod" -- df -h /dev/shm | tail -1

echo "== Seed: setup, an AI key, a project with sign-in details and a scan"
forward url "service/$release"
EQLIO_URL=$url probe seed
stop_forwards

echo "== The worker's network policy"
api_ip=$(kubectl -n "$namespace" get pod "$api_pod" -o jsonpath='{.status.podIP}')
if kubectl -n "$namespace" exec "$worker_pod" -- timeout 5 bash -c "exec 3<>/dev/tcp/$api_ip/8080" 2>/dev/null; then
  echo "The worker reached the API pod on the internal network" >&2; exit 1
fi
kubectl -n "$namespace" exec "$worker_pod" -- timeout 5 bash -c "exec 3<>/dev/tcp/$site_ip/80"
echo "the worker reaches the allowed test site and not the API pod"

echo "== Upgrade to $tag with two API copies"
# On one node, ReadWriteOnce volumes are shared by every pod on it, hence persistence.shared.
helm upgrade "$release" deploy/helm/eqlio "${common[@]}" \
  --set image.api.tag="$tag" --set image.worker.tag="$tag" --set migrations.job=true \
  --set api.replicaCount=2 --set persistence.shared=true
revision=$(helm -n "$namespace" history "$release" -o json | python3 -c 'import json,sys; print(json.load(sys.stdin)[-1]["revision"])')
kubectl -n "$namespace" wait --for=condition=complete "job/$release-migrate-$revision" --timeout=10m
kubectl -n "$namespace" logs "job/$release-migrate-$revision"
kubectl -n "$namespace" rollout status deployment/"$release"-api --timeout=10m
kubectl -n "$namespace" rollout status deployment/"$release"-worker --timeout=10m

mapfile -t api_pods < <(kubectl -n "$namespace" get pod -l app.kubernetes.io/component=api \
  --field-selector=status.phase=Running -o jsonpath='{range .items[*]}{.metadata.name}{"\n"}{end}')
[ "${#api_pods[@]}" = 2 ] || { echo "expected two API pods, found ${#api_pods[@]}" >&2; exit 1; }
for pod in "${api_pods[@]}"; do
  if kubectl -n "$namespace" logs "$pod" | grep -E "holds no key yet|not marked as shared|each migrates the database"; then
    echo "$pod warned about its configuration" >&2; exit 1
  fi
done

echo "== Verify across the copies"
forward url "pod/${api_pods[0]}"
forward url_2 "pod/${api_pods[1]}"
EQLIO_URL=$url EQLIO_URL_2=$url_2 probe copies
stop_forwards
echo "The Helm check passed."
