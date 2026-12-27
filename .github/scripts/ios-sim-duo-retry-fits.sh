#!/usr/bin/env bash
# Slice 733 F2: decides whether a Duo flow gets its second try. A retry starts only when the flow's own limit
# (plus a reserve for the summary and uploads) still fits in what is left of the step's limit.
# The flows still to come keep the room for their own first try (<later s>), so retries never eat it.
# Slice 750 A7: when the simulator has to be replaced first, the replacement's time (<replace s>, 0 or left out when the simulator is booted) comes before the second try and is counted with it.
# Usage: ios-sim-duo-retry-fits.sh <flow limit s> <seconds used so far> <step limit s> <reserve s> <later flows' first tries s> [<replacement s>]
# Exit 0 = the retry fits. Exit 1 = it does not; one line on stdout says why. Exit 2 = bad arguments. macOS bash 3.2 compatible.
set -u
{ [ "$#" -eq 5 ] || [ "$#" -eq 6 ]; } || { echo "usage: $0 <flow limit s> <used s> <step limit s> <reserve s> <later s> [<replacement s>]" >&2; exit 2; }
for v in "$@"; do
  case "$v" in '' | *[!0-9]*) echo "not a whole number: '$v'" >&2; exit 2 ;; esac
done
flow_limit="$1"; used="$2"; step_limit="$3"; reserve="$4"; later="$5"; replace="${6:-0}"
left=$((step_limit - used - reserve - later))
if [ "$left" -ge $((flow_limit + replace)) ]; then
  exit 0
fi
[ "$left" -gt 0 ] || left=0
if [ "$replace" -gt 0 ]; then
  echo "no second try: the simulator is lost, so a replacement (${replace} s) and the flow's limit (${flow_limit} s) must both fit, but only ${left} s are free of the step's ${step_limit} s (${used} s used, ${reserve} s kept for the summary and uploads, ${later} s kept for the first tries of the flows after it)"
else
  echo "no second try: the flow's limit is ${flow_limit} s but only ${left} s are free of the step's ${step_limit} s (${used} s used, ${reserve} s kept for the summary and uploads, ${later} s kept for the first tries of the flows after it)"
fi
exit 1
