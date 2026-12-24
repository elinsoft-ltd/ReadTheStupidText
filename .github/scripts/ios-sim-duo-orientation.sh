#!/usr/bin/env bash
# Slice 444 (B2): finds the setOrientation name with which Maestro's takeScreenshot has exactly the wanted size on the unfolded iPhone Duo simulator. Opened, it stands in landscape
# (LCD-1 is 2853 x 2007, run 51599403497) and the store wants 2007 x 2853; no picture is ever turned, cropped or resized, so the device has to be held the right way.
# One short generated flow per name: the two setOrientation lines, launchApp, takeScreenshot. The first name with the wanted size wins; its two lines are what every store flow starts with.
# The app is started as the cold-start step starts it (no clearState, no launch arguments, no test hook), and is stopped after a match, so the first store flow finds it as before.
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-orientation.sh <udid> <bundle id> <width> <height> <out folder>
#   `xcrun` on PATH must be ios-sim-duo-xcrun.sh with DUO_DISPLAY set (simctl's screenshot needs the display's name).
#   Writes <out folder>/orientation.yaml (the lines for the flows) on a match, and each trial's picture as duo-orientation-<name>.png somewhere under the out folder.
# Exit code: 0 on a match, 1 when no name matches, 2 on a missing argument.
set -uo pipefail

if [ "$#" -ne 5 ]; then
  echo "::error::usage: ios-sim-duo-orientation.sh <udid> <bundle id> <width> <height> <out folder>"
  exit 2
fi
UDID="$1"
BUNDLE_ID="$2"
WANT="$3 x $4"
OUT="$5"
# The first trial may have to start Maestro's driver (up to 600 s when the warm-up failed).
FIRST_LIMIT_SECONDS=720
NEXT_LIMIT_SECONDS=300
mkdir -p "$OUT"
rm -f "$OUT/orientation.yaml"

# Runs a command in its own process group with a time limit; exit code 124 on the limit (the same perl form as the workflow's duo_limited).
limited() {
  perl -e 'my $t = shift; my $pid = fork(); if (!$pid) { setpgrp(0, 0); exec @ARGV; exit 127; } $SIG{ALRM} = sub { kill "TERM", -$pid, $pid; sleep 5; kill "KILL", -$pid, $pid; waitpid($pid, 0); exit 124; }; alarm $t; waitpid($pid, 0); exit(($? & 127) ? 128 + ($? & 127) : ($? >> 8));' "$@"
}

pixel_size() {
  limited 10 sips -g pixelWidth -g pixelHeight "$1" 2>/dev/null < /dev/null | awk '/pixelWidth/ { w = $2 } /pixelHeight/ { h = $2 } END { print (w ? w : "?") " x " (h ? h : "?") }'
}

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
  echo "- takeScreenshot: duo-orientation-$1"
}

# try_orientation <name> <seconds>: sets SIZE to the picture's size, or to why there is none.
try_orientation() {
  local folder="$OUT/$1" rc=0 png
  rm -rf "$folder"
  mkdir -p "$folder"
  write_trial "$1" > "$folder/trial.yaml"
  (cd "$folder" && limited "$2" maestro --device "$UDID" test --test-output-dir "$folder/maestro" "$folder/trial.yaml" < /dev/null) || rc=$?
  # A run stopped at the limit leaves its driver behind.
  if [ "$rc" = "124" ]; then pkill -f "xcodebuild.*$UDID" || true; fi
  if [ "$rc" != "0" ]; then
    SIZE="no picture (Maestro exit code $rc)"
    return
  fi
  png="$(find "$folder" -name "duo-orientation-$1.png" | head -n 1)"
  if [ -z "$png" ]; then SIZE="no picture (Maestro exit code 0)"; else SIZE="$(pixel_size "$png")"; fi
}

# The recording is simctl's, not Maestro's: its picture of the inner display says what size and way up the footage will be.
report_recording_size() {
  local size
  if ! limited 15 xcrun simctl io "$UDID" screenshot "$OUT/recording-size.png" < /dev/null; then
    echo "::warning::simctl took no picture of the display in $1; the recording's size is not known"
    return
  fi
  size="$(pixel_size "$OUT/recording-size.png")"
  echo "ORIENTATION $1: simctl's picture of the $DUO_DISPLAY display is $size, so the recording will be too"
  if [ "$size" != "$WANT" ]; then
    echo "::warning::in $1 Maestro's picture is $WANT but simctl's is $size: the recording will have that size, and the shots may be lying on their side; look at them"
  fi
}

found=""
sizes=""
limit="$FIRST_LIMIT_SECONDS"
for name in PORTRAIT LANDSCAPE_LEFT LANDSCAPE_RIGHT; do
  try_orientation "$name" "$limit"
  limit="$NEXT_LIMIT_SECONDS"
  echo "ORIENTATION $name: $SIZE (want $WANT), after $SECONDS s"
  sizes="$sizes${sizes:+; }$name $SIZE"
  if [ "$SIZE" = "$WANT" ]; then
    found="$name"
    report_recording_size "$name"
    break
  fi
done
if [ -z "$found" ]; then
  # The app stays as it is for the caller's diagnostics.
  echo "::error::no orientation gives a Maestro screenshot of $WANT: $sizes"
  exit 1
fi
limited 15 xcrun simctl terminate "$UDID" "$BUNDLE_ID" > /dev/null 2>&1 < /dev/null || true
orientation_lines "$found" > "$OUT/orientation.yaml"
echo "ORIENTATION FOUND: $found"
