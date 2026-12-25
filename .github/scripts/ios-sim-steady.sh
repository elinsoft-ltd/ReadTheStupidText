#!/usr/bin/env bash
# Slice 444 (B2): gets the steps after the unfold of the iPhone Duo simulator over a dropped CoreSimulatorService. Both attempts of run 51661529978 lost it one to two minutes after the unfold:
# a simctl call ended with "CoreSimulatorService: Connection interrupted" (code 53), and the next one said "device is not booted" (CoreSimError 405). The cause is not known, so a drop also prints evidence.
# Used for the inner display only. macOS bash 3.2, no `timeout` command.
#
# Usage: ios-sim-steady.sh run <udid> -- <program> <args...>   waits until simctl is quick, runs the program, and after a drop brings the phone back and runs it again (3 tries)
#        ios-sim-steady.sh ready <udid>                        waits until simctl is quick, and brings the phone back when it is not booted; for a step that runs its own programs
#        ios-sim-steady.sh note                                remembers CoreSimulatorService's process id, right before such a program
#        ios-sim-steady.sh recover <udid> <exit code>          after such a program failed: was it a drop, and is the phone back?
# A drop is: exit code 53, simctl's words for it in the output, another CoreSimulatorService than before, or a device that is no longer booted. Every other failure ends at once with its own exit code.
#   STEADY_BUDGET_SECONDS  the time of the whole call (default 900); nothing runs longer
#   STEADY_CALM_SECONDS    how long to wait for a quick simctl and a low load before the program (default 120)
#   STEADY_LOAD            the load average (1 minute) that counts as low (default 100); after 120 s of a higher one the program runs anyway: the outer runs passed at 285 to 542
#   STEADY_PAUSE_SECONDS   the pause between two looks (default 5)
#   STEADY_STATE           the file with the remembered process id (default $RUNNER_TEMP/ios-sim-steady.pid)
#   STEADY_REPORTS         the folders with crash reports, ':' between them (default the two DiagnosticReports folders)
# Exit code: run = the program's own (the last try's), 124 when the budget cut it; ready = 0 when the phone is booted and unfolded, else 1; recover = 0 when it was a drop and the phone is
# back (try again), 1 when it was no drop, 3 when it was one and the phone did not come back; 2 on a wrong call.
set -uo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/ios-sim-duo-common.sh"

BUDGET="${STEADY_BUDGET_SECONDS:-900}"
CALM_SECONDS="${STEADY_CALM_SECONDS:-120}"
LOW_LOAD="${STEADY_LOAD:-100}"
PAUSE="${STEADY_PAUSE_SECONDS:-5}"
STATE="${STEADY_STATE:-${RUNNER_TEMP:-/tmp}/ios-sim-steady.pid}"
REPORTS="${STEADY_REPORTS:-$HOME/Library/Logs/DiagnosticReports:/Library/Logs/DiagnosticReports}"
TRIES=3
# simctl's own words, as in the logs of run 51661529978.
DROP_WORDS='Connection interrupted|NSPOSIXErrorDomain, code=53|SimError, code=405|device is not booted|Bad or unknown session'
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

usage() {
  echo "::error::usage: ios-sim-steady.sh run <udid> -- <program> <args...> | ready <udid> | note | recover <udid> <exit code>"
  exit 2
}

# within <seconds>: that many seconds, or what the budget has left when that is less (never under 1: `limited 0` would mean no limit).
within() {
  local left=$((BUDGET - SECONDS))
  if [ "$left" -gt "$1" ]; then left="$1"; fi
  if [ "$left" -lt 1 ]; then left=1; fi
  echo "$left"
}

service_pid() {
  pgrep -f com.apple.CoreSimulator.CoreSimulatorService 2> /dev/null | sort -n | tr '\n' ' ' | sed 's/ *$//'
}

# Never fails: a missing process is written down as an empty line.
note_service() {
  service_pid > "$STATE" || true
}

load_now() {
  sysctl -n vm.loadavg 2> /dev/null | tr -d '{}' | awk '{ print $1 }'
}

simctl_answers() {
  limited "$(within "$1")" xcrun simctl list devices booted > /dev/null 2>&1 < /dev/null
}

# Waits (bounded) until simctl answers within 5 s and the load is low. It only says how it went: the program runs either way.
wait_for_calm() {
  local start=$SECONDS quick load
  while :; do
    quick=no
    if simctl_answers 5; then quick=yes; fi
    load="$(load_now)"
    if [ "$quick" = "yes" ] && awk -v now="${load:-9999}" -v low="$LOW_LOAD" 'BEGIN { exit !(now + 0 < low + 0) }'; then
      echo "steady: simctl is quick and the load is ${load}, after $((SECONDS - start)) s"
      return 0
    fi
    if [ $((SECONDS - start)) -ge "$CALM_SECONDS" ] || [ "$SECONDS" -ge "$BUDGET" ]; then
      echo "::warning::steady: not calm after $((SECONDS - start)) s (simctl answers within 5 s: $quick, load: ${load:-unknown}, low is under $LOW_LOAD); going on"
      return 0
    fi
    sleep "$PAUSE"
  done
}

# --- the evidence -----------------------------------------------------------------------------------------------------------

# The newest five crash reports whose name has one of the simulator's processes: name, time and the lines that say why it ended.
print_reports() {
  local folder file
  : > "$WORK/reports.txt"
  while IFS= read -r folder; do
    [ -d "$folder" ] || continue
    for file in "$folder"/*CoreSimulator* "$folder"/*SimulatorTrampoline* "$folder"/*launchd_sim* "$folder"/*DeviceHub* "$folder"/*backboardd*; do
      if [ -f "$file" ]; then echo "$file" >> "$WORK/reports.txt"; fi
    done
  done < <(echo "$REPORTS" | tr ':' '\n')
  echo "| crash reports of the simulator's processes: $(wc -l < "$WORK/reports.txt" | tr -d ' ')"
  [ -s "$WORK/reports.txt" ] || return 0
  tr '\n' '\0' < "$WORK/reports.txt" | xargs -0 ls -t 2> /dev/null | head -n 5 > "$WORK/newest.txt"
  while IFS= read -r file; do
    echo "| $(ls -l "$file")"
    grep -E '^ *"(captureTime|procName|exception|termination|asi|reason)" *:|^(Process|Date/Time|Exception|Termination|Crashed Thread|Triggered by)' "$file" 2> /dev/null \
      | LC_ALL=C cut -c1-400 | head -n 40 | LC_ALL=C sed 's/^/|   /'
  done < "$WORK/newest.txt"
}

print_evidence() {
  local before now
  before="$(cat "$STATE" 2> /dev/null)"
  now="$(service_pid)"
  echo "::group::evidence of the simulator drop"
  echo "| $(date -u '+%Y-%m-%dT%H:%M:%SZ') $(uptime 2>&1)"
  if [ "$before" = "$now" ]; then
    echo "| CoreSimulatorService: the same process id as before (${now:-none})"
  else
    echo "| CoreSimulatorService: process id CHANGED from ${before:-none} to ${now:-none}"
  fi
  echo "| Device Hub's process id: $(pgrep -x DeviceHub 2> /dev/null | tr '\n' ' ')"
  { limited 10 sysctl vm.swapusage; limited 10 vm_stat; } 2>&1 < /dev/null | LC_ALL=C sed 's/^/| /' | head -n 40
  print_reports
  echo "::endgroup::"
}

# --- a drop and the way back ------------------------------------------------------------------------------------------------

# was_drop <exit code> [file with the output]: sets WHY to the sign that was seen.
was_drop() {
  local before now state
  WHY=""
  if [ "$1" = "53" ]; then WHY="exit code 53"; return 0; fi
  if [ -n "${2:-}" ] && grep -qE "$DROP_WORDS" "$2"; then WHY="simctl said: $(grep -E "$DROP_WORDS" "$2" | head -n 1 | LC_ALL=C cut -c1-160)"; return 0; fi
  before="$(cat "$STATE" 2> /dev/null)"
  now="$(service_pid)"
  if [ -n "$before" ] && [ "$before" != "$now" ]; then WHY="CoreSimulatorService's process id went from $before to ${now:-none}"; return 0; fi
  state="$(device_state "$UDID")"
  # "unknown" is no proof: under a high load simctl may only be slow.
  if [ "$state" != "Booted" ] && [ "$state" != "unknown" ]; then WHY="the device is $state"; return 0; fi
  return 1
}

# The list can still say Booted when the device's session is gone, so a program is started in it too.
# phone_probe <seconds>: 0 = up; 1 = proof that it is not (another listed state, or an error of the program); 2 = only no answer in time. 1 and 2 set WHY.
phone_probe() {
  local state rc=0
  state="$(device_state "$UDID" "$(within "$1")")"
  if [ "$state" = "unknown" ]; then WHY="simctl did not list it"; return 2; fi
  if [ "$state" != "Booted" ]; then WHY="the device is $state"; return 1; fi
  limited "$(within "$1")" xcrun simctl spawn "$UDID" launchctl list > /dev/null 2>&1 < /dev/null || rc=$?
  if [ "$rc" = "0" ]; then return 0; fi
  # 124 is the time limit of `limited`.
  if [ "$rc" = "124" ]; then WHY="a program started in it gave no answer in time"; return 2; fi
  WHY="a program started in it ended with exit code $rc"
  return 1
}

# Asks up to 3 times, with a longer limit each time, while the answer is only slow. Exit codes as phone_probe.
phone_check() {
  local seconds rc=2
  for seconds in 30 60 90; do
    rc=0
    phone_probe "$seconds" || rc=$?
    if [ "$rc" != "2" ] || [ "$SECONDS" -ge "$BUDGET" ]; then break; fi
    echo "steady: the look at the device is slow ($WHY, limit $seconds s)"
  done
  return "$rc"
}

wait_for_simctl() {
  local start=$SECONDS
  while ! simctl_answers 10; do
    if [ $((SECONDS - start)) -ge 120 ] || [ "$SECONDS" -ge "$BUDGET" ]; then
      echo "steady: simctl gave no answer in $((SECONDS - start)) s"
      return 1
    fi
    sleep "$PAUSE"
  done
  echo "steady: simctl answers again after $((SECONDS - start)) s"
}

# Leaves the phone booted and unfolded, or fails. ios-sim-duo-unfold.sh ends at once when the inner display is lit.
bring_phone_back() {
  local up=0
  wait_for_simctl || return 1
  phone_check || up=$?
  if [ "$up" = "1" ]; then
    echo "steady: the device is not up ($WHY): booting it again"
    boot_again "$UDID" "$(within 240)" || return 1
    up=0
    phone_check || up=$?
    if [ "$up" = "1" ]; then echo "steady: the device does not answer after the boot ($WHY)"; return 1; fi
  fi
  if [ "$up" = "2" ]; then echo "::warning::steady: the device is only slow ($WHY): not booted again, the unfold looks at the real screen"; fi
  if [ "$SECONDS" -ge "$BUDGET" ]; then
    echo "steady: no time left to look at the inner display"
    return 1
  fi
  UNFOLD_MOUSE="${UNFOLD_MOUSE:-${RUNNER_TEMP:-/tmp}/duo-mouse}" UNFOLD_BUDGET_SECONDS="$(within 240)" UNFOLD_CALM_SECONDS=60 limited "$(within 480)" bash "$HERE/ios-sim-duo-unfold.sh" "$UDID" < /dev/null || { echo "steady: the phone is not unfolded"; return 1; }
  note_service
  echo "steady: the phone is booted and unfolded again, after $SECONDS s"
}

# --- the four uses ----------------------------------------------------------------------------------------------------------

run_program() {
  local try=1 rc
  wait_for_calm
  while :; do
    note_service
    rc=0
    echo "steady: try $try of $TRIES: $*"
    # Not a pipe: a process the program leaves behind would hold it open for ever.
    limited "$(within "$BUDGET")" "$@" > >(tee "$WORK/out.txt") 2>&1 < /dev/null || rc=$?
    # The last lines may still be on their way through tee.
    sleep 1
    if [ "$rc" = "0" ]; then return 0; fi
    if ! was_drop "$rc" "$WORK/out.txt"; then
      echo "steady: exit code $rc and no sign of a simulator drop: not tried again"
      return "$rc"
    fi
    echo "::warning::steady: the simulator dropped in try $try of $TRIES ($WHY)"
    print_evidence
    if [ "$try" -ge "$TRIES" ]; then
      echo "::error::steady: the simulator dropped $TRIES times: giving up"
      return "$rc"
    fi
    if ! bring_phone_back || [ "$SECONDS" -ge "$BUDGET" ]; then
      echo "::error::steady: no new try after $SECONDS s of $BUDGET s"
      return "$rc"
    fi
    try=$((try + 1))
  done
}

make_ready() {
  local state
  wait_for_calm
  state="$(device_state "$UDID")"
  if [ "$state" != "Booted" ]; then
    echo "::warning::steady: the device is $state before the step"
    print_evidence
  fi
  bring_phone_back
}

recover() {
  if ! was_drop "$1"; then
    echo "steady: exit code $1 and no sign of a simulator drop: nothing to recover"
    return 1
  fi
  echo "::warning::steady: the simulator dropped ($WHY)"
  print_evidence
  bring_phone_back || return 3
}

MODE="${1:-}"
UDID="${2:-}"
case "$MODE" in
  run)
    if [ "$#" -lt 4 ] || [ -z "$UDID" ] || [ "$3" != "--" ]; then usage; fi
    shift 3
    run_program "$@"
    ;;
  ready)
    if [ -z "$UDID" ]; then usage; fi
    make_ready
    ;;
  note) note_service ;;
  recover)
    if [ "$#" -ne 3 ] || [ -z "$UDID" ]; then usage; fi
    recover "$3"
    ;;
  *) usage ;;
esac
