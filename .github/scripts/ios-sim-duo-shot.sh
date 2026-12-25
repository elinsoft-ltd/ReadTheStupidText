#!/usr/bin/env bash
# Slice 444 (B2): one store shot of the iPhone Duo's inner display, taken by simctl of what the app shows now. Maestro's takeScreenshot gives the closed outer display there (black, run 51678396453).
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-shot.sh take <udid> <width> <height> <file.png>
#   Only width x height or, lying on its side, height x width counts, and no blank picture. It is never cropped, scaled or turned here: a quarter turn is done on the PC after someone looked at it.
# Exit code: 0 when the picture is there, 1 when it is not, 2 on a wrong call.
set -uo pipefail
. "$(cd "$(dirname "$0")" && pwd)/ios-sim-duo-common.sh"

if [ "$#" -ne 5 ] || [ "$1" != "take" ]; then
  echo "::error::usage: ios-sim-duo-shot.sh take <udid> <width> <height> <file.png>" >&2
  exit 2
fi
shift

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

take_shot "$@"
