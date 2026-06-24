#!/usr/bin/env bash
set -eo pipefail
dotnet run --project "$(dirname "$0")/build/_build.csproj" -- "$@"
