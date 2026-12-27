#!/usr/bin/env bash
# Slice 750 A8: checks that a record-language Duo flow left every picture it should, by NAME (not only by count).
# The names the flow makes are its `- takeScreenshot: <name>` lines; the files found are <name>.png anywhere under the try's output folder.
# Usage: ios-sim-duo-record-names.sh <flow yaml> <out folder>
# Exit 0 when every name has its file. Exit 1 when some are missing: one line on stdout names them. Exit 2 = bad arguments or a flow with no takeScreenshot line. macOS bash 3.2.
set -uo pipefail

[ "$#" -eq 2 ] || { echo "usage: $0 <flow yaml> <out folder>" >&2; exit 2; }
flow="$1"
out="$2"
[ -f "$flow" ] || { echo "no such flow file: $flow" >&2; exit 2; }
wanted="$(sed -n 's/^- takeScreenshot: *\([^ #]*\).*$/\1/p' "$flow" | sort -u)"
[ -n "$wanted" ] || { echo "no takeScreenshot line in $flow" >&2; exit 2; }
found="$(find "$out" -name 'store-dino-ios-duo-*.png' 2> /dev/null | sed 's#.*/##; s#\.png$##' | sort -u)"
missing=""
total=0
while IFS= read -r name; do
  [ -n "$name" ] || continue
  total=$((total + 1))
  grep -qxF "$name" <<< "$found" || missing="$missing $name"
done <<< "$wanted"
if [ -z "$missing" ]; then
  exit 0
fi
echo "missing $(wc -w <<< "$missing" | tr -d ' ') of $total pictures:$missing"
exit 1
