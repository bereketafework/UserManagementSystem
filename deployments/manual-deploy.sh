#!/usr/bin/env bash
# =============================================================================
# FILE    : deployments/manual-deploy.sh
# PURPOSE : Build -> push -> (re)deploy the Docker Swarm stack. Used by the
#           CI pipelines AND by humans for a manual hotfix deployment.
# USAGE   : export HST_NUGET_PAT=... CENTRAL_DB_CONNECTION=... (see stack file)
#           STACK=template-service-dev STACK_FILE=deployments/dev-app-stack.yml \
#           IMAGE_TAG=dev ./deployments/manual-deploy.sh
# WHY     : One script = the exact same steps locally and in CI.
# =============================================================================
set -euo pipefail

: "${STACK:?STACK is required, e.g. template-service-dev}"
: "${STACK_FILE:?STACK_FILE is required, e.g. deployments/dev-app-stack.yml}"
: "${IMAGE_TAG:?IMAGE_TAG is required: dev | staging | production}"
: "${HST_NUGET_PAT:?HST_NUGET_PAT must be exported (HST private NuGet feed)}"

REGISTRY="${REGISTRY:-192.168.1.2:5000}"
export REGISTRY
IMAGE="${REGISTRY}/hst/template-service:${IMAGE_TAG}"

# CI sets CONFIRM_PRODUCTION=yes; humans are asked interactively.
if [ "$IMAGE_TAG" = "production" ] && [ "${CONFIRM_PRODUCTION:-}" != "yes" ]; then
  read -r -p "Deploying to PRODUCTION. Continue? (y/N): " confirm
  [ "$confirm" = "y" ] || [ "$confirm" = "Y" ] || exit 1
fi

DOCKER_BUILDKIT=1 docker build --pull --no-cache \
  --secret id=hst_nuget_pat,env=HST_NUGET_PAT \
  -f deployments/Dockerfile -t "$IMAGE" .
docker push "$IMAGE"

docker stack rm "$STACK" || true
sleep 5
docker stack deploy --with-registry-auth --resolve-image never -c "$STACK_FILE" "$STACK"

docker image prune -f
docker stack services "$STACK"
