#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
export TEST_DB_PASSWORD="$(openssl rand -hex 32)"
if docker container inspect elearn-check >/dev/null 2>&1; then
    echo "An elearn-check container already exists. Use an isolated Docker host." >&2
    exit 1
fi
trap 'docker compose -f tests/compose.yaml down' EXIT
docker compose -f tests/compose.yaml up --build -d
curl --retry-all-errors --retry 45 --retry-delay 2 -fsS http://127.0.0.1:5281/health -o /dev/null
node tests/platform.cjs
