#!/usr/bin/env bash
# Slice 444 (B1): a stand-in for `xcrun` that names the iPhone Duo's display. The Duo simulator has two displays, so `simctl io <udid> recordVideo` or `screenshot` without --display
# ends with exit code 22 ("Cannot choose between 2 displays", run 51589848748), and Maestro 2.12.0 cannot pass --display: its screenrecord.sh runs
# `xcrun simctl io "$DEVICE_ID" recordVideo --force --codec h264 "$RECORDING_PATH"`, with `xcrun` looked up through PATH.
#
# Use: copy this file as `xcrun` into an empty folder and put that folder first on PATH, for the Duo's Maestro calls only (never $GITHUB_PATH).
#   DUO_DISPLAY     outer (--display=LCD, 1398 x 2034) or inner (--display=LCD-1, 2007 x 2853); any other value makes a recording or screenshot fail with exit code 2
#   DUO_REAL_XCRUN  the real xcrun by absolute path (default /usr/bin/xcrun); only the self-check sets it
# Every other call, and a call that already names a display, goes through unchanged. It always ends in `exec`: the real xcrun keeps this process id, so Maestro's SIGINT and the exit code reach it.
#
# Self-check (no simulator needed): bash .github/scripts/ios-sim-duo-xcrun.sh --self-check     exit code 0 when every case passes, 1 when one fails.
# macOS bash 3.2.
REAL_XCRUN="${DUO_REAL_XCRUN:-/usr/bin/xcrun}"

has_display_option() {
  local arg
  for arg in "$@"; do
    case "$arg" in --display | --display=*) return 0 ;; esac
  done
  return 1
}

run_xcrun() {
  local udid operation display
  if [ "$1" != "simctl" ] || [ "$2" != "io" ]; then exec "$REAL_XCRUN" "$@"; fi
  case "$4" in recordVideo | screenshot) ;; *) exec "$REAL_XCRUN" "$@" ;; esac
  if has_display_option "$@"; then exec "$REAL_XCRUN" "$@"; fi
  case "${DUO_DISPLAY:-}" in
    outer) display="LCD" ;;
    inner) display="LCD-1" ;;
    *)
      echo "ios-sim-duo-xcrun.sh: DUO_DISPLAY must be outer or inner, got: '${DUO_DISPLAY:-}'" >&2
      exit 2
      ;;
  esac
  udid="$3"
  operation="$4"
  shift 4
  exec "$REAL_XCRUN" simctl io "$udid" "$operation" "--display=$display" "$@"
}

# --- self-check ---------------------------------------------------------------------------------------------------------------

# check <case name> <expected> <got>
check() {
  if [ "$2" = "$3" ]; then
    echo "ok: $1"
  else
    echo "FAILED: $1: expected '$2', got '$3'"
    failed=1
  fi
}

# through <display> <args...>: what the real xcrun receives, each argument in brackets.
through() {
  local display="$1"
  shift
  DUO_DISPLAY="$display" DUO_REAL_XCRUN="$folder/real" "$folder/bin/xcrun" "$@" 2>&1
}

self_check() {
  local pid got failed=0
  folder="$(mktemp -d)" || return 1
  mkdir "$folder/bin"
  cp "$1" "$folder/bin/xcrun"
  # The stand-in for the real xcrun: prints its arguments (or, for `pid`, its process id) and ends with exit code 7.
  printf '%s\n' '#!/usr/bin/env bash' 'if [ "$1" = "pid" ]; then echo "$$"; else printf "[%s]" "$@"; fi' 'exit 7' > "$folder/real"
  chmod +x "$folder/bin/xcrun" "$folder/real"

  check "Maestro's recording on the outer display" "[simctl][io][U][recordVideo][--display=LCD][--force][--codec][h264][/a b/r.mov]" "$(through outer simctl io U recordVideo --force --codec h264 "/a b/r.mov")"
  check "Maestro's recording on the inner display" "[simctl][io][U][recordVideo][--display=LCD-1][--force][--codec][h264][r.mov]" "$(through inner simctl io U recordVideo --force --codec h264 r.mov)"
  check "a screenshot" "[simctl][io][U][screenshot][--display=LCD][s.png]" "$(through outer simctl io U screenshot s.png)"
  check "a call that names its display (=)" "[simctl][io][U][screenshot][--display=LCD-1][s.png]" "$(through outer simctl io U screenshot --display=LCD-1 s.png)"
  check "a call that names its display (two words)" "[simctl][io][U][recordVideo][--display][LCD-1][r.mov]" "$(through outer simctl io U recordVideo --display LCD-1 r.mov)"
  check "another io operation" "[simctl][io][U][enumerate]" "$(through outer simctl io U enumerate)"
  check "another simctl command, no DUO_DISPLAY" "[simctl][openurl][U][dino-test://turn-page?dir=next]" "$(through "" simctl openurl U "dino-test://turn-page?dir=next")"
  check "another tool" "[xctrace][version]" "$(through outer xctrace version)"
  through outer simctl io U recordVideo r.mov > /dev/null
  check "the real exit code" 7 "$?"
  through folded simctl io U recordVideo r.mov > /dev/null
  check "an unknown DUO_DISPLAY is refused" 2 "$?"
  DUO_DISPLAY=outer DUO_REAL_XCRUN="$folder/real" "$folder/bin/xcrun" pid > "$folder/pid.txt" &
  pid=$!
  wait "$pid"
  got="$(cat "$folder/pid.txt")"
  check "the real xcrun keeps the process id" "$pid" "$got"

  rm -rf "$folder"
  return "$failed"
}

# As `xcrun` every argument belongs to the real one, so the self-check answers only under the script's own name.
if [ "$(basename "$0")" != "xcrun" ] && [ "${1:-}" = "--self-check" ]; then
  self_check "$0"
  exit $?
fi
run_xcrun "$@"
