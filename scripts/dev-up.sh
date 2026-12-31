#!/usr/bin/env bash

set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

if [[ ! -f .env || ! -f .certs/steward.pfx ]]; then
    echo "Missing local configuration or HTTPS certificate."
    exit 1
fi

docker compose up -d --wait postgres
docker compose build api

docker compose run --rm \
    --entrypoint /app/steward-migrate api

docker compose up -d api

docker compose ps
