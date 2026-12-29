#!/usr/bin/env bash
# Slice 444 (B2): turns the unfolded iPhone Duo simulator to PORTRAIT or LANDSCAPE_LEFT with one short Maestro flow, which only has setOrientation lines: simctl has no known command for a turn.
# Nothing asks Maestro where the app is: on the unfolded phone its answer is wrong (run 51689865535). The simulator keeps the turn until it is booted again.
# A Maestro that lost its driver gets one more try; the phone is not booted again for it.
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-orientation.sh <udid> <bundle id> <PORTRAIT|LANDSCAPE_LEFT> <out folder>
#   ORIENTATION_BUDGET_SECONDS  the time of both tries together (default 1200): none starts with under 60 s left, and none runs longer than what is left
#   Writes the flow and Maestro's output to <out folder>/<name>/.
# Exit code: 0 when the flow passed, 1 when it did not, 2 on a wrong call.
set -uo pipefail

NAME="${3:-}"
if [ "$#" -ne 4 ] || { [ "$NAME" != "PORTRAIT" ] && [ "$NAME" != "LANDSCAPE_LEFT" ]; }; then
  echo "::error::usage: ios-sim-duo-orientation.sh <udid> <bundle id> <PORTRAIT|LANDSCAPE_LEFT> <out folder>"
  exit 2
fi
UDID="$1"
BUNDLE_ID="$2"
FOLDER="$4/$NAME"
BUDGET="${ORIENTATION_BUDGET_SECONDS:-1200}"
# Maestro's driver start alone may take 600 s (when the warm-up failed, or after a lost driver).
DRIVER_LIMIT_SECONDS=720

# limited (exit code 124 on the limit); Maestro gets 5 s to stop its driver.
export LIMITED_GRACE_SECONDS=5
. "$(cd "$(dirname "$0")" && pwd)/ios-sim-duo-common.sh"

# The turn known to work starts from another orientation (ios-sim-store-shots.sh, run 45466463555), so that one comes first.
write_flow() {
  echo "appId: $BUNDLE_ID"
  echo "name: iPhone Duo orientation $NAME"
  echo "---"
  if [ "$NAME" = "PORTRAIT" ]; then echo "- setOrientation: LANDSCAPE_LEFT"; else echo "- setOrientation: PORTRAIT"; fi
  echo "- setOrientation: $NAME"
}

# One Maestro call; its output goes to maestro.txt and to the log.
turn_once() {
  local limit="$DRIVER_LIMIT_SECONDS" left=$((BUDGET - SECONDS)) rc=0
  if [ "$left" -lt 60 ]; then
    echo "no Maestro call: only $left s left of $BUDGET s" | tee "$FOLDER/maestro.txt"
    return 124
  fi
  if [ "$left" -lt "$limit" ]; then limit="$left"; fi
  # Not a pipe: a driver Maestro leaves behind would hold it open for ever.
  limited "$limit" maestro --device "$UDID" test --test-output-dir "$FOLDER/maestro" "$FOLDER/turn.yaml" > "$FOLDER/maestro.txt" 2>&1 < /dev/null || rc=$?
  quoted "$FOLDER/maestro.txt"
  # A run stopped at the limit leaves its driver behind.
  if [ "$rc" = "124" ]; then stop_driver "$UDID"; fi
  return "$rc"
}

rm -rf "$FOLDER"
mkdir -p "$FOLDER"
write_flow > "$FOLDER/turn.yaml"
rc=0
turn_once || rc=$?
if [ "$rc" != "0" ] && driver_was_lost "$FOLDER/maestro.txt"; then
  echo "::warning::Maestro lost its driver (exit code $rc, after $SECONDS s): stopping what is left of it and trying once more"
  stop_driver "$UDID"
  rc=0
  turn_once || rc=$?
fi
if [ "$rc" != "0" ]; then
  echo "ORIENTATION $NAME: the flow failed (Maestro exit code $rc), after $SECONDS s"
  exit 1
fi
echo "ORIENTATION $NAME: turned, after $SECONDS s"
