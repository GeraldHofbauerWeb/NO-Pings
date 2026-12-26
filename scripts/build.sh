#!/usr/bin/env bash
# Builds the plugin in a .NET SDK container (no local SDK needed) and packs
# dist/NO-Pings-<version>.zip: just the DLL at the archive root, the
# layout NOMM expects (it unpacks into BepInEx/plugins/<id>/ and adds meta.json).
# Also dist/NO-Pings-<version>-server.zip with NO-Pings/NOPings.dll, for NO-Commander's
# deploy (deploy/amp/install.sh takes only the folders from a mod zip).
# Needs lib/refs/ first: scripts/make-refs.sh
set -euo pipefail
cd "$(dirname "$0")/.."
[ -f lib/refs/Assembly-CSharp.dll ] || { echo "lib/refs is missing: run scripts/make-refs.sh first" >&2; exit 1; }

SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:8.0
run() {
  if command -v dotnet >/dev/null; then "$@"; else
    docker run --rm -u "$(id -u):$(id -g)" -e HOME=/tmp -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
      -v "$PWD":/src -w /src "$SDK_IMAGE" "$@"
  fi
}
run dotnet build src/NOPings.csproj -c Release -o build
run dotnet test tests/NOPings.Tests.csproj

# The DLL is public: no path of the builder's home folder in it (NOPings.csproj, PathMap). Without the NULs the
# UTF-16 strings are found too.
if found=$(tr -d '\0' < build/NOPings.dll | grep -aoE '(/home/|/Users/|[A-Za-z]:\\Users\\)[[:print:]]{0,120}'); then
  echo "error: a home folder path is in build/NOPings.dll, nothing packed:" >&2
  echo "$found" >&2
  exit 1
fi

version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/NOPings.csproj)
rm -rf dist && mkdir -p dist
(cd build && zip -q "../dist/NO-Pings-$version.zip" NOPings.dll)
echo "dist/NO-Pings-$version.zip"
srv=$(mktemp -d)
mkdir -p "$srv/NO-Pings" && cp build/NOPings.dll "$srv/NO-Pings/"
(cd "$srv" && zip -q -r "$OLDPWD/dist/NO-Pings-$version-server.zip" NO-Pings)
rm -rf "$srv"
echo "dist/NO-Pings-$version-server.zip"
