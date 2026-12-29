#!/usr/bin/env bash
set -euo pipefail

target_sha=${1:?Missing target commit SHA}
app_dir=${2:?Missing application directory}

if [[ ! "$target_sha" =~ ^[0-9a-f]{40}$ ]]; then
  echo "Invalid commit SHA" >&2
  exit 1
fi

cd "$app_dir"
if [[ ! -f docker-compose.yml || ! -f .env ]]; then
  echo "Deployment directory must contain docker-compose.yml and a server-local .env" >&2
  exit 1
fi
if [[ "$(git branch --show-current)" != master ]]; then
  echo "Deployment checkout must be on master" >&2
  exit 1
fi
if ! git diff --quiet || ! git diff --cached --quiet; then
  echo "Deployment checkout has uncommitted tracked changes" >&2
  exit 1
fi

git fetch origin master
git cat-file -e "${target_sha}^{commit}"
current_sha=$(git rev-parse HEAD)
if [[ "$current_sha" != "$target_sha" ]]; then
  if ! git merge-base --is-ancestor "$current_sha" "$target_sha"; then
    echo "Deployment checkout is not an ancestor of the tested commit" >&2
    exit 1
  fi
  git merge --ff-only "$target_sha"
fi

docker compose --env-file .env config --quiet
docker compose --env-file .env up -d --build

for service in api frontend gateway; do
  container_id=$(docker compose --env-file .env ps -q "$service")
  if [[ -z "$container_id" || "$(docker inspect --format '{{.State.Running}}' "$container_id")" != true ]]; then
    echo "Service $service is not running after deployment" >&2
    docker compose --env-file .env ps
    exit 1
  fi
done

docker compose --env-file .env ps
echo "Deployed commit $target_sha"
