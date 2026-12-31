#!/usr/bin/env bash

set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../api"

dotnet format --verify-no-changes
dotnet build
dotnet test
