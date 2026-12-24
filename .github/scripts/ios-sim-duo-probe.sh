#!/usr/bin/env bash
# Slice 444 (B2): a cheap test, without the app or Maestro, of what the inner-display store run needs: ios-sim-duo-unfold.sh opens the iPhone Duo simulator, and Maestro's recorder command
# records its inner display through ios-sim-duo-xcrun.sh. Pictures of both displays and of the Mac's screen, before, during and after, go to the draft release duo-probe-<run id>, also when the unfold fails.
# Earlier probes (runs 51589848748 and 51595518591) settled the rest: the displays are LCD (outer, 1398 x 2034) and LCD-1 (inner, 2007 x 2853), and Device Hub's window cannot be read through accessibility.
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-probe.sh <udid>     (a booted iPhone Duo simulator; Xcode already selected)
#   GH_TOKEN, GITHUB_REPOSITORY, GITHUB_RUN_ID, GITHUB_SHA  the draft release; without a token nothing is uploaded
# Exit code: 0 when the simulator unfolded and the inner display was recorded, 1 when one of them failed (after the uploads), 2 on a missing udid.
set -uo pipefail

UDID="${1:-}"
if [ -z "$UDID" ]; then
  echo "::error::usage: ios-sim-duo-probe.sh <udid>"
  exit 2
fi
# Only gh gets the token (see gh_limited); no other command inherits it.
TOKEN="${GH_TOKEN:-}"
unset GH_TOKEN
SCRIPTS="$(cd "$(dirname "$0")" && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
OUT="$WORK/out.txt"
RELEASE_TAG="duo-probe-${GITHUB_RUN_ID:-local}"
RELEASE_READY=no
SETTINGS_BUNDLE_ID="com.apple.Preferences"
RC=0

# Runs a command in its own process group with a time limit; exit code 124 on the limit (the same perl form as the workflow's duo_limited).
limited() {
  perl -e 'my $t = shift; my $pid = fork(); if (!$pid) { setpgrp(0, 0); exec @ARGV; exit 127; } $SIG{ALRM} = sub { kill "TERM", -$pid, $pid; sleep 2; kill "KILL", -$pid, $pid; waitpid($pid, 0); exit 124; }; alarm $t; waitpid($pid, 0); exit(($? & 127) ? 128 + ($? & 127) : ($? >> 8));' "$@"
}

# Prints a file behind "| ", so no output line can be read as a workflow command.
show() {
  LC_ALL=C sed 's/^/| /' "$1" | head -n 40
}

file_bytes() {
  if [ -s "$1" ]; then wc -c < "$1" | tr -d ' '; else echo 0; fi
}

# --- the draft release ------------------------------------------------------------------------------------------------------

gh_limited() {
  GH_TOKEN="$TOKEN" limited 60 gh "$@" < /dev/null
}

create_release() {
  if [ -z "$TOKEN" ] || [ -z "${GITHUB_REPOSITORY:-}" ]; then
    echo "no GH_TOKEN or GITHUB_REPOSITORY: nothing is uploaded"
    return 0
  fi
  if gh_limited release create "$RELEASE_TAG" --repo "$GITHUB_REPOSITORY" --draft --target "$GITHUB_SHA" \
    --title "iPhone Duo probe, run ${GITHUB_RUN_ID:-}" \
    --notes "Pictures of the iPhone Duo unfold test (dinoreader-ios-sim.yml, duo_probe, Slice 444). Delete this draft once they are read."; then
    RELEASE_READY=yes
  else
    echo "::warning::could not create the draft release $RELEASE_TAG; the pictures are lost, the log is complete"
  fi
}

# upload <files...>: those that exist and are not empty.
upload() {
  local file files=()
  for file in "$@"; do
    if [ -s "$file" ]; then files+=("$file"); fi
  done
  if [ "$RELEASE_READY" != "yes" ] || [ "${#files[@]}" -eq 0 ]; then return 0; fi
  if gh_limited release upload "$RELEASE_TAG" "${files[@]}" --clobber --repo "$GITHUB_REPOSITORY" > /dev/null; then
    for file in "${files[@]}"; do echo "uploaded $(basename "$file") to $RELEASE_TAG"; done
  else
    echo "::warning::an upload to $RELEASE_TAG failed"
  fi
}

# --- pictures ---------------------------------------------------------------------------------------------------------------

display_shot() {
  limited 20 xcrun simctl io "$UDID" screenshot "--display=$1" "$2" > "$OUT" 2>&1 < /dev/null || show "$OUT"
}

# shots <name>: <name>-outer.png, <name>-inner.png and <name>-mac.png, uploaded.
shots() {
  local base="$WORK/$1"
  display_shot LCD "$base-outer.png"
  display_shot LCD-1 "$base-inner.png"
  limited 20 screencapture -x "$base-mac.png" > "$OUT" 2>&1 < /dev/null || { echo "screencapture failed:"; show "$OUT"; }
  echo "SHOTS $1: LCD $(file_bytes "$base-outer.png") bytes, LCD-1 $(file_bytes "$base-inner.png") bytes (blank is 106123), Mac screen $(file_bytes "$base-mac.png") bytes"
  upload "$base-outer.png" "$base-inner.png" "$base-mac.png"
}

# --- Maestro's recorder through the wrapper, on the inner display -------------------------------------------------------------

# Something that changes on the screen while the recording runs.
change_the_screen() {
  limited 10 xcrun simctl launch "$UDID" "$SETTINGS_BUNDLE_ID" > /dev/null 2>&1 < /dev/null
  sleep 3
  limited 10 xcrun simctl terminate "$UDID" "$SETTINGS_BUNDLE_ID" > /dev/null 2>&1 < /dev/null
}

# Waits up to $2 seconds for the end of process $1; fails when it is still running.
wait_for_end() {
  local i
  for i in $(seq 1 "$2"); do
    kill -0 "$1" 2>/dev/null || return 0
    sleep 1
  done
  ! kill -0 "$1" 2>/dev/null
}

record_inner() {
  local file="$WORK/inner-recording.mov" pid i how="stopped with SIGINT"
  mkdir -p "$WORK/bin"
  cp "$SCRIPTS/ios-sim-duo-xcrun.sh" "$WORK/bin/xcrun"
  chmod +x "$WORK/bin/xcrun"
  # Started the way Maestro 2.12.0 starts it: `bash -c` with `xcrun` found through PATH, as a background process (which ignores SIGINT until the recorder sets its own handler).
  DUO_DISPLAY=inner PATH="$WORK/bin:$PATH" bash -c 'xcrun simctl io "$1" recordVideo --force --codec h264 "$2" & echo $! > "$3"; wait $!; echo "recorder exit code: $?"' _ "$UDID" "$file" "$WORK/recorder.pid" > "$WORK/recorder.txt" 2>&1 < /dev/null &
  pid=$!
  for i in $(seq 1 100); do
    if [ -e "$file" ] || ! kill -0 "$pid" 2>/dev/null; then break; fi
    sleep 0.1
  done
  if kill -0 "$pid" 2>/dev/null; then
    change_the_screen
    kill -INT "$(cat "$WORK/recorder.pid")" 2>/dev/null
    if ! wait_for_end "$pid" 15; then
      how="KILLED: it did not end within 15 s of SIGINT"
      kill -KILL "$(cat "$WORK/recorder.pid")" "$pid" 2>/dev/null
    fi
  else
    how="ended by itself, before SIGINT"
  fi
  wait "$pid" 2>/dev/null
  show "$WORK/recorder.txt"
  echo "WRAPPER RECORDING (inner): $(file_bytes "$file") bytes ($how)"
  [ -s "$file" ] || return 1
  limited 20 avmediainfo "$file" > "$OUT" 2>&1 < /dev/null
  show "$OUT"
  upload "$file"
}

# --- the probe --------------------------------------------------------------------------------------------------------------

create_release
echo "::group::before the unfold"
shots before
echo "::endgroup::"
echo "::group::ios-sim-duo-unfold.sh"
mkdir -p "$WORK/unfold"
UNFOLD_PICTURES="$WORK/unfold" bash "$SCRIPTS/ios-sim-duo-unfold.sh" "$UDID" || { RC=1; echo "UNFOLD FAILED"; }
echo "::endgroup::"
upload "$WORK"/unfold/*.png
echo "::group::after the unfold"
shots after
echo "::endgroup::"
echo "::group::Maestro's recorder command through ios-sim-duo-xcrun.sh, inner display"
record_inner || { RC=1; echo "::error::no recording of the inner display"; }
echo "::endgroup::"
echo "probe finished after $SECONDS s, exit code $RC"
exit "$RC"
