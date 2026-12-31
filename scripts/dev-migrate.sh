#!/usr/bin/env bash

set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

docker compose up -d --wait postgres
docker compose build api

docker compose run --rm \
    --entrypoint /app/steward-migrate api
