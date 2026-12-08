#!/usr/bin/env bash
# Clean-install check: what a stranger does on a bare machine. Nothing here comes from a checkout of this repo.
# It takes the latest published release, pulls that version of the container image, runs `doctor`, starts the service
# and asks it for /healthz. Exit 0 only when all of that worked; a missing release, image or Docker is a failure.
#
# Needs: curl, docker (a running daemon). Optional: GH_TOKEN, to stay under the GitHub API rate limit.
# No time limit lives here: the runner that calls this script bounds it, and the wait below ends as soon as the
# container exits.
set -euo pipefail

repo="Egoushka/recipes"
image_base="ghcr.io/egoushka/recipes"

fail() { echo "outsider: FAIL: $*" >&2; exit 1; }

command -v curl >/dev/null || fail "curl is not installed"
command -v docker >/dev/null || fail "docker is not installed (the service is published as a container image)"
docker info >/dev/null 2>&1 || fail "the docker daemon is not reachable"

auth=()
[ -z "${GH_TOKEN:-}" ] || auth=(-H "Authorization: Bearer ${GH_TOKEN}")

# Latest release, no login. A repo with no release answers 404: that is a failure, not a skip.
body="$(curl -fsSL ${auth[@]+"${auth[@]}"} -H "Accept: application/vnd.github+json" "https://api.github.com/repos/${repo}/releases/latest")" \
  || fail "no published release found for ${repo} (or the GitHub API refused the request: set GH_TOKEN if rate limited)"
tag="$(printf '%s' "$body" | sed -n 's/.*"tag_name": *"\([^"]*\)".*/\1/p' | head -n 1)"
[ -n "$tag" ] || fail "the latest release has no tag name"
version="${tag#v}"
image="${image_base}:${version}"
echo "outsider: latest release ${tag}, image ${image}"

docker pull "$image" >/dev/null || fail "image ${image} is not published or not public (GHCR package visibility)"

# /data is where the image keeps its database; the image runs as uid 1654, so the scratch mount is owned by it.
data_mount=(--tmpfs /data:uid=1654)

echo "outsider: recipes --version"
shown="$(docker run --rm "${data_mount[@]}" "$image" --version)"
echo "$shown"
case "$shown" in *"$version"*) ;; *) fail "--version printed '${shown}', expected it to contain ${version}" ;; esac

echo "outsider: recipes doctor"
docker run --rm "${data_mount[@]}" "$image" doctor || fail "doctor reported a failing check"

echo "outsider: first run"
name="outsider-recipes-$$"
cleanup() { docker rm -f "$name" >/dev/null 2>&1 || true; }
trap cleanup EXIT
docker run -d --name "$name" "${data_mount[@]}" -p 127.0.0.1::8080 "$image" >/dev/null
hostport="$(docker port "$name" 8080/tcp | head -n 1)"
[ -n "$hostport" ] || fail "no published port for the container"

until health="$(curl -fsS "http://${hostport}/healthz" 2>/dev/null)"; do
  [ "$(docker inspect -f '{{.State.Running}}' "$name")" = "true" ] || { docker logs "$name" >&2; fail "the container stopped before /healthz answered"; }
  sleep 1
done
echo "$health"
case "$health" in *'"status":"ok"'*) ;; *) fail "/healthz did not report ok" ;; esac

echo "outsider: OK ${tag}"
