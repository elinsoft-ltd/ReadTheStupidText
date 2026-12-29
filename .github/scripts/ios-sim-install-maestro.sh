#!/usr/bin/env bash
# Slice 244: install the Maestro CLI on a macOS runner (also used by Slice 291's screenshot run).
# Needs Java 17+ on the PATH (the workflow sets up Microsoft's Java 21 first). Maestro has needed no idb since its own
# XCUITest driver (1.31); the driver is installed on the simulator by the first `maestro test`.
#
#   MAESTRO_VERSION  default below: the version `tools/` runs on Windows (README: .maestro/README.md)
# Appends the install's bin folder to $GITHUB_PATH when that is set.
set -euo pipefail

MAESTRO_VERSION="${MAESTRO_VERSION:-2.12.0}"
export MAESTRO_VERSION

java -version
# Slice 733 B3: the installer script is tried 3 times (limit 150 s each; slowest seen 74 s), then Maestro's GitHub release zip is the second source (checked against its checksums_sha256.txt).
install_from_zip() {
  local base="https://github.com/mobile-dev-inc/Maestro/releases/download/cli-${MAESTRO_VERSION}" work
  work="$(mktemp -d)"
  curl -fsSL -o "$work/maestro.zip" "$base/maestro.zip"
  curl -fsSL -o "$work/checksums_sha256.txt" "$base/checksums_sha256.txt"
  (cd "$work" && grep -E ' [*]?maestro\.zip$' checksums_sha256.txt | shasum -a 256 -c -)
  unzip -q "$work/maestro.zip" -d "$work/x"
  rm -rf "$HOME/.maestro" && mkdir -p "$HOME/.maestro" && cp -R "$work/x/maestro/." "$HOME/.maestro/"
}
if [ "${1:-}" = "--from-zip" ]; then
  # The second source of the retry below: it only installs. The parent (this script, one level up) appends GITHUB_PATH and checks `maestro --version` once.
  install_from_zip
  exit 0
else
  node "$(dirname "$0")/retry.mjs" --label "install Maestro" --limit 150 --cause download --fallback "bash '$0' --from-zip" -- bash -c 'set -o pipefail; curl -fsSL "https://get.maestro.mobile.dev" | bash'
fi

MAESTRO_BIN="$HOME/.maestro/bin"
if [ -n "${GITHUB_PATH:-}" ]; then
  echo "$MAESTRO_BIN" >> "$GITHUB_PATH"
fi
export PATH="$MAESTRO_BIN:$PATH"
maestro --version
