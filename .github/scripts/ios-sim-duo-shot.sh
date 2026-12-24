#!/usr/bin/env bash
# Slice 444 (B2): the store shots of the iPhone Duo's inner display. Maestro's takeScreenshot gives the closed outer display there (black, run 51678396453) and has no option for the other one,
# so the flow stops just before that line and simctl takes the picture while the app still shows the screen. Used by "Run the flow" of dinoreader-ios-sim.yml, for the inner display only.
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-shot.sh cut <flow.yaml>                              ends the flow before its takeScreenshot line and prints that line's picture name; a flow without exactly one is an error
#        ios-sim-duo-shot.sh take <udid> <width> <height> <file.png>      takes the picture. Only width x height or, lying on its side, height x width counts, and no blank one.
#                                                                         It is never cropped, scaled or turned here: the quarter turn is done on the PC after someone looked at it
#        ios-sim-duo-shot.sh driver-lost <udid> <Maestro's output file>   was the failure a lost driver? Then what is left of it is stopped, and the caller may run the flow once more
# Exit code: cut and take: 0 when it worked, else 1; driver-lost: 0 when it was lost, else 1; 2 on a wrong call.
set -uo pipefail
. "$(cd "$(dirname "$0")" && pwd)/ios-sim-duo-common.sh"

usage() {
  echo "::error::usage: ios-sim-duo-shot.sh cut <flow.yaml> | take <udid> <width> <height> <file.png> | driver-lost <udid> <file>" >&2
  exit 2
}

cut_flow() {
  local count shot
  count="$(grep -cE '^[[:space:]]*- takeScreenshot:' "$1")"
  shot="$(sed -n 's/^- takeScreenshot:[[:space:]]*\([A-Za-z0-9-][A-Za-z0-9-]*\)[[:space:]]*$/\1/p' "$1")"
  if [ "$count" != "1" ] || [ -z "$shot" ]; then
    echo "::error::$(basename "$1") must have exactly one line '- takeScreenshot: <name>' of its own, found ${count:-0}" >&2
    return 1
  fi
  awk '/^- takeScreenshot:/ { exit } { print }' "$1" > "$1.cut" && mv "$1.cut" "$1" || return 1
  echo "$shot"
}

take_shot() {
  local file="$4" size orientation
  if ! inner_picture "$1" "$file"; then
    echo "::error::$(basename "$file"): no usable picture of the inner display"
    return 1
  fi
  size="$(pixel_size "$file")"
  # simctl may write the turn as an EXIF tag instead of turning the pixels.
  orientation="$(limited 10 sips -g orientation "$file" 2> /dev/null < /dev/null | awk '/orientation:/ { print $2 }')"
  echo "DUO shot $(basename "$file"): $size, EXIF orientation ${orientation:-not given}, $(file_bytes "$file") bytes (want $2 x $3, or $3 x $2 on its side)"
  if [ "$size" != "$2 x $3" ] && [ "$size" != "$3 x $2" ]; then
    echo "::error::$(basename "$file") is $size, not the Duo's inner display"
    return 1
  fi
}

case "${1:-}" in
  cut)
    if [ "$#" -ne 2 ]; then usage; fi
    cut_flow "$2"
    ;;
  take)
    if [ "$#" -ne 5 ]; then usage; fi
    shift
    take_shot "$@"
    ;;
  driver-lost)
    if [ "$#" -ne 3 ]; then usage; fi
    driver_was_lost "$3" || exit 1
    stop_driver "$2"
    ;;
  *) usage ;;
esac
