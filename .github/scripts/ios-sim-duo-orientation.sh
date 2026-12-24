#!/usr/bin/env bash
# Slice 444 (B2): finds the setOrientation name with which Dino stands upright on the unfolded iPhone Duo simulator. Opened, the phone stands in landscape (LCD-1 is 2853 x 2007, run 51599403497)
# and the store wants a portrait screen. A picture's size does not answer it: Maestro's takeScreenshot gives the closed outer display and simctl's picture was 2853 x 2007 each time (run 51678396453).
# So `maestro hierarchy` is asked: held right, the app's window has the inner display's portrait frame, a third of the pixels (points at 3x): [0,0][669,951] (seen after LANDSCAPE_RIGHT).
# One short generated flow per name: the two setOrientation lines and launchApp. Then simctl's picture of the inner display and the hierarchy. The first name with the frame wins.
# When no name has it, the first one whose flow passed with a picture that is not blank is used, with a warning: the run then still brings pictures for someone to look at.
# A Maestro that lost its driver gets one more try per call; the phone is not booted again for it.
# The app is started as the cold-start step starts it (no clearState, no launch arguments, no test hook), and is stopped at the end, so the first store flow finds it as before.
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-orientation.sh <udid> <bundle id> <width> <height> <out folder>      (the portrait size in pixels)
#   ORIENTATION_BUDGET_SECONDS  the time of all Maestro calls together (default 2100): none starts with under 60 s left, and none runs longer than what is left
#   Writes <out folder>/orientation.yaml (the lines for the flows), and per name the folder <name> with duo-orientation-<name>.png and hierarchy.txt.
# Exit code: 0 when a name was chosen, 1 when no trial gave a usable picture or frame, 2 on a missing argument.
set -uo pipefail

if [ "$#" -ne 5 ]; then
  echo "::error::usage: ios-sim-duo-orientation.sh <udid> <bundle id> <width> <height> <out folder>"
  exit 2
fi
UDID="$1"
BUNDLE_ID="$2"
FRAME="[0,0][$(($3 / 3)),$(($4 / 3))]"
OUT="$5"
BUDGET="${ORIENTATION_BUDGET_SECONDS:-2100}"
# The first trial may have to start Maestro's driver (up to 600 s when the warm-up failed), and so does a try after a lost driver.
DRIVER_LIMIT_SECONDS=720
NEXT_LIMIT_SECONDS=300
HIERARCHY_LIMIT_SECONDS=120
mkdir -p "$OUT"
rm -f "$OUT/orientation.yaml"

# limited (exit code 124 on the limit); Maestro gets 5 s to stop its driver.
export LIMITED_GRACE_SECONDS=5
. "$(cd "$(dirname "$0")" && pwd)/ios-sim-duo-common.sh"

# The simulator keeps its rotation between flows, and the transition known to work is upright to sideways before the launch (ios-sim-store-shots.sh, run 45466463555):
# another orientation comes first, so every flow makes the same turn as the trial did.
orientation_lines() {
  if [ "$1" = "PORTRAIT" ]; then echo "- setOrientation: LANDSCAPE_LEFT"; else echo "- setOrientation: PORTRAIT"; fi
  echo "- setOrientation: $1"
}

write_trial() {
  echo "appId: $BUNDLE_ID"
  echo "name: iPhone Duo orientation trial $1"
  echo "---"
  orientation_lines "$1"
  echo "- launchApp"
  echo "- waitForAnimationToEnd:"
  echo "    timeout: 5000"
}

# maestro_once <seconds> <output file> <args...>: one Maestro call in the current folder; its output also goes to the log.
maestro_once() {
  local limit="$1" log="$2" left=$((BUDGET - SECONDS)) rc=0
  shift 2
  if [ "$left" -lt 60 ]; then
    echo "no Maestro call: only $left s left of $BUDGET s" | tee "$log"
    return 124
  fi
  if [ "$left" -lt "$limit" ]; then limit="$left"; fi
  # Not a pipe: a driver Maestro leaves behind would hold it open for ever.
  limited "$limit" maestro --device "$UDID" "$@" > "$log" 2>&1 < /dev/null || rc=$?
  # A run stopped at the limit leaves its driver behind.
  if [ "$rc" = "124" ]; then stop_driver "$UDID"; fi
  return "$rc"
}

# maestro_call <seconds> <output file> <args...>: maestro_once, and one more time when the driver was lost.
maestro_call() {
  local limit="$1" log="$2" rc=0
  shift 2
  maestro_once "$limit" "$log" "$@" || rc=$?
  if [ "$rc" != "0" ] && driver_was_lost "$log"; then
    echo "::warning::Maestro lost its driver (exit code $rc, after $SECONDS s): stopping what is left of it and trying once more"
    LC_ALL=C grep -E "$LOST_DRIVER_WORDS" "$log" | head -n 3 | LC_ALL=C cut -c1-200 | sed 's/^/| /'
    stop_driver "$UDID"
    rc=0
    maestro_once "$DRIVER_LIMIT_SECONDS" "$log" "$@" || rc=$?
  fi
  return "$rc"
}

# try_orientation <name> <seconds>: sets RESULT to match (the app has the wanted frame), picture (a usable picture, another frame) or none.
try_orientation() {
  local folder="$OUT/$1" rc=0 picture="no" frames
  RESULT="none"
  rm -rf "$folder"
  mkdir -p "$folder"
  write_trial "$1" > "$folder/trial.yaml"
  maestro_call "$2" "$folder/maestro.txt" test --test-output-dir "$folder/maestro" "$folder/trial.yaml" || rc=$?
  quoted "$folder/maestro.txt"
  if [ "$rc" != "0" ]; then
    echo "ORIENTATION $1: the trial flow failed (Maestro exit code $rc), after $SECONDS s"
    return
  fi
  if inner_picture "$UDID" "$folder/duo-orientation-$1.png"; then picture="yes"; RESULT="picture"; fi
  maestro_call "$HIERARCHY_LIMIT_SECONDS" "$folder/hierarchy.txt" hierarchy || echo "::warning::maestro hierarchy gave no full answer in $1 (exit code $?)"
  frames="$(grep -oE '\[0,0\]\[[0-9]+,[0-9]+\]' "$folder/hierarchy.txt" | sort -u | tr '\n' ' ')"
  echo "ORIENTATION $1: picture $(pixel_size "$folder/duo-orientation-$1.png"), usable: $picture; frames at the corner: ${frames:-none} (want $FRAME); after $SECONDS s"
  if grep -qF "$FRAME" "$folder/hierarchy.txt"; then RESULT="match"; fi
}

found=""
fallback=""
limit="$DRIVER_LIMIT_SECONDS"
for name in LANDSCAPE_LEFT LANDSCAPE_RIGHT PORTRAIT; do
  try_orientation "$name" "$limit"
  limit="$NEXT_LIMIT_SECONDS"
  if [ "$RESULT" = "match" ]; then found="$name"; break; fi
  if [ "$RESULT" = "picture" ] && [ -z "$fallback" ]; then fallback="$name"; fi
done
if [ -z "$found" ] && [ -n "$fallback" ]; then
  found="$fallback"
  echo "::warning::in no orientation does the app have the frame $FRAME: going on with $found, the first with a picture; look at which way up the shots are"
fi
if [ -z "$found" ]; then
  # The app stays as it is for the caller's diagnostics.
  echo "::error::no orientation trial gave a picture of the inner display"
  exit 1
fi
limited 15 xcrun simctl terminate "$UDID" "$BUNDLE_ID" > /dev/null 2>&1 < /dev/null || true
orientation_lines "$found" > "$OUT/orientation.yaml"
echo "ORIENTATION FOUND: $found"
