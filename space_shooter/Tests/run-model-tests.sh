#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
command -v mcs >/dev/null || { echo "Install Mono's C# compiler (mono-mcs) to run these model tests." >&2; exit 1; }
command -v mono >/dev/null || { echo "Install the Mono runtime to run these model tests." >&2; exit 1; }
output=$(mktemp -d)
trap 'rm -rf "$output"' EXIT
mcs -warnaserror -out:"$output/ModelTests.exe" Assets/Scripts/ShooterModel.cs Tests/ModelTests.cs
mono "$output/ModelTests.exe"
