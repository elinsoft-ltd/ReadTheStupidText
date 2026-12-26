#!/usr/bin/env bash
# Slice 733 F2: decides whether a Duo flow gets its second try. A retry starts only when the flow's own limit
# (plus a reserve for the summary and uploads) still fits in what is left of the step's limit.
# Usage: ios-sim-duo-retry-fits.sh <flow limit s> <seconds used so far> <step limit s> <reserve s>
# Exit 0 = the retry fits. Exit 1 = it does not; one line on stdout says why. Exit 2 = bad arguments. macOS bash 3.2 compatible.
set -u
[ "$#" -eq 4 ] || { echo "usage: $0 <flow limit s> <used s> <step limit s> <reserve s>" >&2; exit 2; }
for v in "$@"; do
  case "$v" in '' | *[!0-9]*) echo "not a whole number: '$v'" >&2; exit 2 ;; esac
done
flow_limit="$1"; used="$2"; step_limit="$3"; reserve="$4"
left=$((step_limit - used - reserve))
if [ "$left" -ge "$flow_limit" ]; then
  exit 0
fi
[ "$left" -gt 0 ] || left=0
echo "no second try: the flow's limit is ${flow_limit} s but only ${left} s are left of the step's ${step_limit} s (${used} s used, ${reserve} s kept for the summary and uploads)"
exit 1
