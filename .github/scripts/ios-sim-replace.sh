#!/usr/bin/env bash
# Slice 748: an iOS simulator run survives a simulator that dies mid-batch (dinoreader-ios-sim.yml, step "Run the flow").
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command. Human lines go to stderr; stdout carries only `udid=<UDID>`.
#
# Usage:
#   ios-sim-replace.sh replace <old-udid> <app-path>   old one booted: prints udid=<old>. Else save what is readable of its app log,
#                                                      make a new simulator with ios-sim-boot.sh (the same SIM_DEVICE_PATTERNS), install
#                                                      the app, print udid=<new>. Exit 1 when no new simulator could be made.
#   ios-sim-replace.sh wait-booted <udid>              `simctl bootstatus -b`, really cut off after the cap (TERM, then KILL).
#   ios-sim-replace.sh force-loss <udid>               delete the simulator (the switch of the `force_sim_loss` input); prints the udid it deleted.
#   SIM_REPLACE_BOOT_SECONDS    cap of the replacement's boot (default 600)
#   SIM_BOOTSTATUS_SECONDS      cap of wait-booted (default 300)
#   SIM_KILL_GRACE_SECONDS      seconds between TERM and KILL (default 5)
#   SIM_LOST_LOG                file that gets the old simulator's app log lines (default $RUNNER_TEMP/sim-lost-log.txt)
set -uo pipefail

DIR="$(cd "$(dirname "$0")" && pwd)"
BOOT_CAP="${SIM_REPLACE_BOOT_SECONDS:-600}"
BOOTSTATUS_CAP="${SIM_BOOTSTATUS_SECONDS:-300}"
GRACE="${SIM_KILL_GRACE_SECONDS:-5}"
LOST_LOG="${SIM_LOST_LOG:-${RUNNER_TEMP:-/tmp}/sim-lost-log.txt}"

say() { echo "$@" >&2; }

# Send a signal to a process and all its descendants, children first.
kill_tree() {
  local sig="$1" pid="$2" child
  while IFS= read -r child; do
    [ -n "$child" ] && kill_tree "$sig" "$child"
  done < <(pgrep -P "$pid" 2>/dev/null)
  kill "-$sig" "$pid" 2>/dev/null || true
}

# run_capped <seconds> <stdout-file, or - for stderr> <command...>: stdin is /dev/null (a caller's loop reads its list from stdin). Returns the command's
# exit code, or 124 after the cap: TERM, a grace, then KILL, so a child that ignores TERM cannot hold the later `wait`.
run_capped() {
  local cap="$1" out="$2" pid waited=0 grace=0 rc=0
  shift 2
  if [ "$out" = "-" ]; then
    "$@" < /dev/null >&2 &
  else
    "$@" < /dev/null > "$out" &
  fi
  pid=$!
  while kill -0 "$pid" 2>/dev/null && [ "$waited" -lt "$cap" ]; do sleep 1; waited=$((waited + 1)); done
  if kill -0 "$pid" 2>/dev/null; then
    say "::warning::$1 did not finish in $cap s: stopping it"
    kill_tree TERM "$pid"
    while kill -0 "$pid" 2>/dev/null && [ "$grace" -lt "$GRACE" ]; do sleep 1; grace=$((grace + 1)); done
    kill_tree KILL "$pid"
    wait "$pid" 2>/dev/null || true
    return 124
  fi
  wait "$pid" || rc=$?
  return "$rc"
}

is_booted() {
  local booted
  booted="$(xcrun simctl list devices booted < /dev/null || true)"
  grep -q "$1" <<<"$booted"
}

cmd_wait_booted() {
  say "simctl bootstatus $1 -b (at most $BOOTSTATUS_CAP s)"
  run_capped "$BOOTSTATUS_CAP" - xcrun simctl bootstatus "$1" -b || say "::warning::simctl bootstatus $1 -b did not finish cleanly; continuing"
  return 0
}

cmd_force_loss() {
  say "FORCED SIM LOSS: deleting simulator $1 now (force_sim_loss)"
  xcrun simctl shutdown "$1" < /dev/null >&2 || true
  xcrun simctl delete "$1" < /dev/null >&2 || say "::warning::FORCED SIM LOSS: simctl delete $1 failed"
}

# What is still readable of the old simulator's app log goes to the lost-log file, so the log checks later in the job can still read it.
save_old_log() {
  local old="$1" process="${PROCESS_NAME:-}" data
  [ -n "$process" ] || return 0
  {
    echo "--- app log of lost simulator $old ---"
    xcrun simctl spawn "$old" log show --last 60m --style compact --predicate "process == \"$process\"" < /dev/null 2>/dev/null || true
    data="$(xcrun simctl get_app_container "$old" "${BUNDLE_ID:-}" data < /dev/null 2>/dev/null || true)"
    if [ -n "$data" ] && [ -f "$data/Library/test-hook.log" ]; then cat "$data/Library/test-hook.log"; fi
  } >> "$LOST_LOG" 2>/dev/null || true
}

cmd_replace() {
  local old="$1" app="$2" out new line
  if is_booted "$old"; then
    say "simulator $old is booted: no replacement"
    echo "udid=$old"
    return 0
  fi
  say "::warning::simulator $old is not booted: saving its app log where readable, then making a new simulator"
  save_old_log "$old"
  out="$(mktemp)"
  run_capped "$BOOT_CAP" "$out" env RETRY_ATTEMPT=2 SIM_SETTLE_SECONDS="${SIM_SETTLE_SECONDS:-20}" bash "$DIR/ios-sim-boot.sh" || {
    say "::warning::the replacement simulator could not be made or booted (see the lines above)"
    return 1
  }
  line="$(tail -n 1 "$out")"
  case "$line" in
    udid=?*) new="${line#udid=}" ;;
    *) say "::warning::ios-sim-boot.sh printed no udid line: $line"; return 1 ;;
  esac
  say "REPLACEMENT SIM: $old -> $new"
  say "REPLACEMENT SIM: installing the app on $new"
  run_capped 300 - xcrun simctl install "$new" "$app" || { say "::warning::the app could not be installed on the replacement $new"; return 1; }
  say "::warning::the replacement simulator $new starts with a clean app state: nothing a flow wrote on $old (data, logs, signed-in state) is there"
  echo "udid=$new"
}

case "${1:-}" in
  replace) cmd_replace "${2:?old udid}" "${3:?app path}" ;;
  wait-booted) cmd_wait_booted "${2:?udid}" ;;
  force-loss) cmd_force_loss "${2:?udid}" ;;
  *) echo "usage: ios-sim-replace.sh replace <old-udid> <app> | wait-booted <udid> | force-loss <udid>" >&2; exit 2 ;;
esac
