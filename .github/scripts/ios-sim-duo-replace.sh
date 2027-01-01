#!/usr/bin/env bash
# Slice 750 A7: the outer iPhone Duo flow loop of dinoreader-ios-sim.yml replaces a simulator that dropped out ("device is not booted"), so a flow's second try does not run on a dead device.
# It reuses ios-sim-replace.sh (Slice 748: is-booted, save the old app log, make a new simulator with ios-sim-boot.sh, install the app) and adds what only the Duo needs:
#   - the same boot settings as the step "Boot an iPhone simulator": the URL-scheme approval and Reduce Motion are written before the first boot (ios-sim-store-prefs.sh through SIM_BEFORE_BOOT_SCRIPT, with STORE_BUNDLE_ID),
#     and a 20 s settle; the device type comes from SIM_DEVICE_PATTERNS of the job (the same Duo type). The display (outer) is not a property of the simulator: the loop's Duo xcrun names it on every call.
#   - the book packages: a replacement starts with a clean app state, so ios-sim-shelf-packages.sh puts them in <app data>/Library/full-shelf again (the Duo flows need the full shelf).
# Usage: ios-sim-duo-replace.sh <old udid> <app path> <bundle id> <shelf root>
# stdout: `udid=<UDID>` (the old one when it is booted, the new one after a replacement). Exit 1 when no usable replacement could be made; one human line goes to stderr. macOS bash 3.2.
set -uo pipefail

[ "$#" -eq 4 ] || { echo "usage: $0 <old udid> <app path> <bundle id> <shelf root>" >&2; exit 2; }
DIR="$(cd "$(dirname "$0")" && pwd)"
old="$1"
app="$2"
bundle="$3"
shelf="$4"

export BUNDLE_ID="$bundle"
export STORE_BUNDLE_ID="$bundle"
export SIM_BEFORE_BOOT_SCRIPT="$DIR/ios-sim-store-prefs.sh"
export SIM_SETTLE_SECONDS="${SIM_SETTLE_SECONDS:-20}"

out="$(mktemp)"
trap 'rm -f "$out"' EXIT
if ! SIM_REPLACE_WARM_SECONDS=0 bash "$DIR/ios-sim-replace.sh" replace "$old" "$app" < /dev/null > "$out"; then # Slice 780: no driver warm-up here, the Duo loop's time budget does not count one
  echo "::warning::no replacement iPhone Duo simulator for $old" >&2
  exit 1
fi
line="$(tail -n 1 "$out")"
case "$line" in
  udid=?*) new="${line#udid=}" ;;
  *) echo "::warning::ios-sim-replace.sh printed no udid line: $line" >&2; exit 1 ;;
esac
if [ "$new" = "$old" ]; then
  echo "udid=$old"
  exit 0
fi
if ! bash "$DIR/ios-sim-shelf-packages.sh" "$new" "$bundle" "$shelf" < /dev/null >&2; then
  echo "::warning::the book packages could not be put on the replacement $new: the Duo flows need the full shelf" >&2
  # The new simulator exists and GITHUB_ENV already names it: say so, so the loop's SIM_UDID follows it (exit 1 still means no second try).
  echo "udid=$new"
  exit 1
fi
echo "udid=$new"
