#!/usr/bin/env bash

set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [[ $# -ne 5 ]]; then
    echo "Usage:"
    echo "  $0 <worktree-path> <project-name> <db-port> <http-port> <https-port>"
    exit 1
fi

destination="$1"
project="$2"
postgres_port="$3"
http_port="$4"
https_port="$5"

if [[ ! -d "$destination" ]]; then
    echo "Destination worktree does not exist."
    exit 1
fi

if [[ ! -f "$destination/compose.yaml" ]]; then
    echo "Destination does not appear to be a Steward worktree."
    exit 1
fi

if [[ ! -f "$root/.env" || ! -f "$root/.certs/steward.pfx" ]]; then
    echo "Source worktree is missing local configuration."
    exit 1
fi

if [[ -e "$destination/.env" || -e "$destination/.certs/steward.pfx" ]]; then
    echo "Destination already contains local configuration."
    exit 1
fi

if [[ ! "$project" =~ ^[a-z0-9][a-z0-9_-]*$ ]]; then
    echo "Invalid Compose project name."
    exit 1
fi

if docker compose ls -a --format json |
    grep -q "\"Name\":\"$project\""; then
    echo "Compose project already exists."
    exit 1
fi

for port in "$postgres_port" "$http_port" "$https_port"; do
    if [[ ! "$port" =~ ^[0-9]{1,5}$ ]] ||
        (( 10#$port < 1024 || 10#$port > 65535 )); then
        echo "Invalid host port: $port"
        exit 1
    fi
done

if [[ "$postgres_port" == "$http_port" ||
      "$postgres_port" == "$https_port" ||
      "$http_port" == "$https_port" ]]; then
    echo "Host ports must be distinct."
    exit 1
fi

umask 077

mkdir -p "$destination/.certs"

cp "$root/.certs/steward.pfx" \
    "$destination/.certs/steward.pfx"

grep -Ev \
    '^(COMPOSE_PROJECT_NAME|STEWARD_POSTGRES_PORT|STEWARD_HTTP_PORT|STEWARD_HTTPS_PORT)=' \
    "$root/.env" > "$destination/.env"

cat >> "$destination/.env" <<EOF

# Worktree isolation
COMPOSE_PROJECT_NAME=$project
STEWARD_POSTGRES_PORT=$postgres_port
STEWARD_HTTP_PORT=$http_port
STEWARD_HTTPS_PORT=$https_port
EOF

echo "Worktree configuration initialized."
echo "Compose project: $project"
echo "PostgreSQL port: $postgres_port"
echo "HTTP port: $http_port"
echo "HTTPS port: $https_port"
