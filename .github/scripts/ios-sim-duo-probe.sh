#!/usr/bin/env bash
# Slice 444 (B2): the second diagnostic probe of the iPhone Duo simulator: what unfolds it, so its inner display shows something? It changes nothing in the store-shot path.
# The first probe (run 51589848748) settled the displays: outer LCD 1398 x 2034, inner LCD-1 2007 x 2853 (blank while folded), and recordVideo and screenshot need --display.
# This one answers, in its job log and in the draft release duo-probe-<run id> (pictures and the full text lists):
#   1. does Maestro's own recorder command work through ios-sim-duo-xcrun.sh,
#   2. DeviceHub: its process, its whole menu tree and window tree, and what each fold or posture control does to both displays,
#   3. the names about folding in devicectl's help, in DeviceHub's own code, in CoreDevice and CoreSimulator, and in the Duo's runtime.
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-probe.sh <udid>     (a booted iPhone Duo simulator; Xcode already selected; run from the repo root)
#   PROBE_BUDGET_SECONDS  no new command starts after this many seconds (default 360)
#   GH_TOKEN, GITHUB_REPOSITORY, GITHUB_RUN_ID, GITHUB_SHA  the draft release; without a token nothing is uploaded
# Every command is bounded in time and prints its output (each line after "| ") and exit code; a failing command never stops the probe.
# `simctl help` and `simctl io enumerate` are left out: both hung in the first run.
# Exit code: 0 when the probe ran to its end, 2 on a missing udid. The findings are in the log, not in the exit code.
set -uo pipefail

UDID="${1:-}"
if [ -z "$UDID" ]; then
  echo "::error::usage: ios-sim-duo-probe.sh <udid>"
  exit 2
fi
# Only gh gets the token (see gh_limited); no other command inherits it.
TOKEN="${GH_TOKEN:-}"
unset GH_TOKEN
BUDGET="${PROBE_BUDGET_SECONDS:-360}"
SCRIPTS="$(cd "$(dirname "$0")" && pwd)"
WORK="$(mktemp -d)"
OUT="$WORK/out.txt"
LAST_RC=0
DEV_DIR="$(xcode-select -p)"
XCODE_CONTENTS="$(dirname "$DEV_DIR")"
DEVICE_HUB="$XCODE_CONTENTS/Applications/DeviceHub.app"
RELEASE_TAG="duo-probe-${GITHUB_RUN_ID:-local}"
RELEASE_READY=no
OUTER_DISPLAY="LCD"
INNER_DISPLAY="LCD-1"
SETTINGS_BUNDLE_ID="com.apple.Preferences"
MAX_PRESSES=6
STRINGS_SECONDS=200
PROCESS=""

# --- running commands -------------------------------------------------------------------------------------------------------

# Runs a command in its own process group with a time limit; exit code 124 on the limit (the same perl form as the workflow's duo_limited).
limited() {
  perl -e 'my $t = shift; my $pid = fork(); if (!$pid) { setpgrp(0, 0); exec @ARGV; exit 127; } $SIG{ALRM} = sub { kill "TERM", -$pid, $pid; sleep 2; kill "KILL", -$pid, $pid; waitpid($pid, 0); exit 124; }; alarm $t; waitpid($pid, 0); exit(($? & 127) ? 128 + ($? & 127) : ($? >> 8));' "$@"
}

out_of_time() {
  [ "$SECONDS" -ge "$BUDGET" ]
}

# Prints the first $2 lines of file $1 behind "| ", so no output line can be read as a workflow command.
show() {
  local total
  total="$(wc -l < "$1" | tr -d ' ')"
  head -n "$2" "$1" | LC_ALL=C sed 's/^/| /'
  if [ "$total" -gt "$2" ]; then
    echo "| ... ($((total - $2)) more lines)"
  fi
}

# run <seconds> <max lines> <command...>: output in $OUT, exit code in LAST_RC. Never fails. 0 lines prints the command and its exit code only.
run() {
  local seconds="$1" lines="$2"
  shift 2
  echo "\$ $*"
  : > "$OUT"
  if out_of_time; then
    LAST_RC=125
    echo "SKIPPED: the probe's $BUDGET s are used up"
    return 0
  fi
  limited "$seconds" "$@" > "$OUT" 2>&1 < /dev/null
  LAST_RC=$?
  if [ "$lines" -gt 0 ]; then
    show "$OUT" "$lines"
  fi
  if [ "$LAST_RC" = "124" ]; then
    echo "exit code: 124 (stopped after $seconds s)"
  else
    echo "exit code: $LAST_RC"
  fi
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
    --notes "Pictures and lists of the iPhone Duo probe (dinoreader-ios-sim.yml, duo_probe, Slice 444). Delete this draft once they are read."; then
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

# --- both displays and the Mac's screen -------------------------------------------------------------------------------------

file_bytes() {
  if [ -s "$1" ]; then wc -c < "$1" | tr -d ' '; else echo 0; fi
}

display_shot() {
  rm -f "$2"
  limited 20 xcrun simctl io "$UDID" screenshot "--display=$1" "$2" > "$OUT" 2>&1 < /dev/null || show "$OUT" 10
}

# shots <name>: <name>-outer.png, <name>-inner.png and <name>-mac.png, uploaded; the sizes land in OUTER_BYTES and INNER_BYTES.
shots() {
  local base="$WORK/$1"
  display_shot "$OUTER_DISPLAY" "$base-outer.png"
  display_shot "$INNER_DISPLAY" "$base-inner.png"
  limited 20 screencapture -x "$base-mac.png" > "$OUT" 2>&1 < /dev/null || { echo "screencapture failed:"; show "$OUT" 5; }
  OUTER_BYTES="$(file_bytes "$base-outer.png")"
  INNER_BYTES="$(file_bytes "$base-inner.png")"
  echo "SHOTS $1: $OUTER_DISPLAY $OUTER_BYTES bytes, $INNER_DISPLAY $INNER_BYTES bytes (a blank display is about 106 KB), Mac screen $(file_bytes "$base-mac.png") bytes"
  upload "$base-outer.png" "$base-inner.png" "$base-mac.png"
}

# --- 1. Maestro's recorder through the wrapper --------------------------------------------------------------------------------

# Something that changes on the screen while the recording runs.
change_the_screen() {
  limited 10 xcrun simctl launch "$UDID" "$SETTINGS_BUNDLE_ID" > /dev/null 2>&1 < /dev/null
  sleep 3
  limited 10 xcrun simctl terminate "$UDID" "$SETTINGS_BUNDLE_ID" > /dev/null 2>&1 < /dev/null
}

probe_wrapper() {
  local file="$WORK/maestro-recording.mov" pid rc i how="stopped with SIGINT"
  echo "::group::Maestro's recorder command through ios-sim-duo-xcrun.sh"
  mkdir -p "$WORK/bin"
  cp "$SCRIPTS/ios-sim-duo-xcrun.sh" "$WORK/bin/xcrun"
  chmod +x "$WORK/bin/xcrun"
  # Started the way Maestro 2.12.0 starts it: `bash -c` with `xcrun` found through PATH, as a background process (which ignores SIGINT until the recorder sets its own handler).
  DUO_DISPLAY=outer PATH="$WORK/bin:$PATH" bash -c 'xcrun simctl io "$1" recordVideo --force --codec h264 "$2" & echo $! > "$3"; wait $!; echo "recorder exit code: $?"' _ "$UDID" "$file" "$WORK/recorder.pid" > "$WORK/recorder.txt" 2>&1 < /dev/null &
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
  show "$WORK/recorder.txt" 20
  echo "WRAPPER RECORDING: $(file_bytes "$file") bytes ($how)"
  if [ -s "$file" ]; then
    run 20 40 avmediainfo "$file"
  fi
  echo "::endgroup::"
}

# --- 2. DeviceHub -----------------------------------------------------------------------------------------------------------

# The lists go out line by line with `log` (standard error), so a script stopped at its time limit still leaves what it found.
write_scripts() {
  # PROC <tab> name <tab> pid <tab> bundle id <tab> windows
  cat > "$WORK/list-processes.applescript" <<'EOF'
on run
  tell application "System Events"
    repeat with p in (every process whose name contains "Device" or name contains "Simulator")
      set windowCount to 0
      try
        set windowCount to count of windows of p
      end try
      log "PROC" & tab & (name of p) & tab & (unix id of p) & tab & ((bundle identifier of p) as text) & tab & windowCount
    end repeat
  end tell
end run
EOF
  # MENU <tab> menu index <tab> item index <tab> submenu item index or 0 <tab> names <tab> identifier <tab> enabled. MENUPARENT: an item that opens a submenu.
  cat > "$WORK/list-menus.applescript" <<'EOF'
on clean(v)
  try
    set t to v as text
  on error
    return ""
  end try
  if t is "missing value" then return ""
  return t
end clean

on identifierOf(entry)
  tell application "System Events"
    try
      return my clean(value of attribute "AXIdentifier" of entry)
    end try
  end tell
  return ""
end identifierOf

on run argv
  tell application "System Events" to tell process (item 1 of argv)
    set frontmost to true
    -- The first menu is the Apple menu.
    repeat with t from 2 to (count of menu bar items of menu bar 1)
      set topName to my clean(name of menu bar item t of menu bar 1)
      try
        set entryNames to name of every menu item of menu 1 of menu bar item t of menu bar 1
        repeat with i from 1 to (count of entryNames)
          set entryName to my clean(item i of entryNames)
          if entryName is not "" then
            set entry to menu item i of menu 1 of menu bar item t of menu bar 1
            set subNames to {}
            try
              set subNames to name of every menu item of menu 1 of entry
            end try
            set rowType to "MENU"
            if (count of subNames) > 0 then set rowType to "MENUPARENT"
            log rowType & tab & t & tab & i & tab & 0 & tab & topName & " > " & entryName & tab & my identifierOf(entry) & tab & my clean(enabled of entry)
            repeat with s from 1 to (count of subNames)
              set subName to my clean(item s of subNames)
              if subName is not "" then
                set subEntry to menu item s of menu 1 of entry
                log "MENU" & tab & t & tab & i & tab & s & tab & topName & " > " & entryName & " > " & subName & tab & my identifierOf(subEntry) & tab & my clean(enabled of subEntry)
              end if
            end repeat
          end if
        end repeat
      on error errorText
        log "NOTE" & tab & topName & ": " & errorText
      end try
    end repeat
  end tell
end run
EOF
  # Arguments: process, menu index, item index, submenu item index or 0.
  cat > "$WORK/press-menu.applescript" <<'EOF'
on run argv
  tell application "System Events" to tell process (item 1 of argv)
    set frontmost to true
    set entry to menu item ((item 3 of argv) as integer) of menu 1 of menu bar item ((item 2 of argv) as integer) of menu bar 1
    if (item 4 of argv) is not "0" then set entry to menu item ((item 4 of argv) as integer) of menu 1 of entry
    set wasEnabled to enabled of entry
    set entryName to name of entry
    click entry
    return "clicked " & entryName & "; enabled was " & wasEnabled
  end tell
end run
EOF
  # UI <tab> path <tab> role <tab> name <tab> description <tab> help <tab> identifier <tab> value. The path is the window's index and then each child's index, "1.3.2".
  # Breadth first, so the toolbar and the controls around the device come before anything deep; arguments: process, most elements, greatest depth.
  cat > "$WORK/list-window.applescript" <<'EOF'
on clean(v)
  try
    set t to v as text
  on error
    return ""
  end try
  if t is "missing value" then return ""
  if (count of t) > 120 then set t to text 1 thru 120 of t
  set oldDelimiters to AppleScript's text item delimiters
  set AppleScript's text item delimiters to {return, linefeed, tab}
  set parts to text items of t
  set AppleScript's text item delimiters to " "
  set t to parts as text
  set AppleScript's text item delimiters to oldDelimiters
  return t
end clean

on run argv
  set maxElements to (item 2 of argv) as integer
  set maxDepth to (item 3 of argv) as integer
  set queue to {}
  tell application "System Events" to tell process (item 1 of argv)
    repeat with w from 1 to (count of windows)
      set end of queue to {window w, w as text, 1}
    end repeat
  end tell
  set q to 1
  repeat while q <= (count of queue) and q <= maxElements
    set {el, trail, elLevel} to item q of queue
    set q to q + 1
    set {elRole, elName, elDescription, elHelp, elIdentifier, elValue} to {"", "", "", "", "", ""}
    set kids to {}
    tell application "System Events"
      try
        set elRole to role of el
      end try
      try
        set elName to name of el
      end try
      try
        set elDescription to description of el
      end try
      try
        set elHelp to help of el
      end try
      try
        set elIdentifier to value of attribute "AXIdentifier" of el
      end try
      try
        set elValue to value of el
      end try
      if elLevel < maxDepth then
        try
          set kids to UI elements of el
        end try
      end if
    end tell
    log "UI" & tab & trail & tab & my clean(elRole) & tab & my clean(elName) & tab & my clean(elDescription) & tab & my clean(elHelp) & tab & my clean(elIdentifier) & tab & my clean(elValue)
    repeat with k from 1 to (count of kids)
      set end of queue to {item k of kids, trail & "." & k, elLevel + 1}
    end repeat
  end repeat
  log "NOTE" & tab & "elements read: " & (q - 1) & " of " & (count of queue) & " found"
end run
EOF
  # Arguments: process, path.
  cat > "$WORK/press-window.applescript" <<'EOF'
on run argv
  set AppleScript's text item delimiters to "."
  set trail to text items of (item 2 of argv)
  tell application "System Events" to tell process (item 1 of argv)
    set frontmost to true
    set el to window ((item 1 of trail) as integer)
    repeat with i from 2 to (count of trail)
      set el to UI element ((item i of trail) as integer) of el
    end repeat
    try
      perform action "AXPress" of el
      return "pressed"
    on error errorText
      click el
      return "clicked (no AXPress: " & errorText & ")"
    end try
  end tell
end run
EOF
}

# Keeps the MENU and UI lines whose names, help or identifier match $1; a control's value does not count, and "folder", "scaffold" and "manifold" are no fold.
control_lines() {
  LC_ALL=C perl -ne 'BEGIN { $words = shift @ARGV } next unless /^(MENU|MENUPARENT|UI)\t/; chomp; my @f = split /\t/, $_, -1; my $t = $f[0] eq "UI" ? join("\t", @f[3 .. 6]) : join("\t", @f[4, 5]); $t =~ s/folder|scaffold|manifold//ig; print "$_\n" if $t =~ /$words/i;' "$1"
}

list_processes() {
  run 20 40 osascript "$WORK/list-processes.applescript"
  # The process with the most windows is the app itself; its helpers have none.
  PROCESS="$(awk -F '\t' '$1 == "PROC" && $5 > 0' "$OUT" | sort -t "$(printf '\t')" -k5,5nr | head -n 1 | cut -f 2)"
}

open_device_hub() {
  echo "::group::DeviceHub: its process"
  run 20 10 /usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' -c 'Print :CFBundleExecutable' -c 'Print :CFBundleURLTypes' "$DEVICE_HUB/Contents/Info.plist"
  run 30 10 open -a "$DEVICE_HUB" --args -CurrentDeviceUDID "$UDID"
  sleep 12
  list_processes
  if [ -z "$PROCESS" ]; then
    echo "no window yet: opening it once more"
    run 30 10 open -a "$DEVICE_HUB"
    sleep 6
    list_processes
  fi
  if [ -z "$PROCESS" ]; then
    PROCESS="DeviceHub"
    echo "no process with a window: going on with $PROCESS (the name the first run left behind)"
  fi
  echo "DEVICEHUB PROCESS: $PROCESS"
  echo "::endgroup::"
}

list_controls() {
  echo "::group::DeviceHub: every menu item"
  run 60 260 osascript "$WORK/list-menus.applescript" "$PROCESS"
  cp "$OUT" "$WORK/devicehub-menus.txt"
  echo "::endgroup::"
  echo "::group::DeviceHub: every element of its windows"
  run 70 260 osascript "$WORK/list-window.applescript" "$PROCESS" 500 16
  cp "$OUT" "$WORK/devicehub-window.txt"
  echo "::endgroup::"
  upload "$WORK/devicehub-menus.txt" "$WORK/devicehub-window.txt"
  cat "$WORK/devicehub-menus.txt" "$WORK/devicehub-window.txt" > "$WORK/controls.txt"
  echo "::group::DeviceHub: controls about fold, open, close, posture, hinge, rotate or display"
  control_lines 'fold|open|close|posture|hinge|rotat|display' < "$WORK/controls.txt" > "$WORK/candidates.txt"
  show "$WORK/candidates.txt" 80
  echo "::endgroup::"
}

# press <control line>: presses it; fails when it is nothing to press.
press() {
  local kind a b c
  IFS=$'\t' read -r kind a b c <<< "$1"
  case "$kind" in
    MENU) run 20 10 osascript "$WORK/press-menu.applescript" "$PROCESS" "$a" "$b" "${c%%$'\t'*}" ;;
    UI)
      case "$b" in
        AXButton | AXMenuButton | AXRadioButton | AXCheckBox | AXPopUpButton | AXMenuItem) run 20 10 osascript "$WORK/press-window.applescript" "$PROCESS" "$a" ;;
        *) return 1 ;;
      esac
      ;;
    *) return 1 ;;
  esac
}

# Presses only the fold and posture controls, and compares both displays before and after each.
press_fold_controls() {
  local line presses=0 outer_before inner_before
  control_lines 'fold|posture' < "$WORK/controls.txt" > "$WORK/to-press.txt"
  while IFS= read -r line <&3; do
    if [ "$presses" -ge "$MAX_PRESSES" ] || out_of_time; then
      echo "NOT PRESSED (limit of $MAX_PRESSES presses or $BUDGET s): $line"
      continue
    fi
    echo "::group::press $((presses + 1)): $(printf '%s' "$line" | tr '\t' ' ')"
    outer_before="$OUTER_BYTES"
    inner_before="$INNER_BYTES"
    if press "$line"; then
      presses=$((presses + 1))
      sleep 4
      shots "press-$presses"
      echo "PRESS RESULT $presses: $OUTER_DISPLAY $outer_before -> $OUTER_BYTES bytes, $INNER_DISPLAY $inner_before -> $INNER_BYTES bytes"
      # A pressed button may have opened a menu or a panel: name the fold controls it added.
      run 25 0 osascript "$WORK/list-window.applescript" "$PROCESS" 200 10
      control_lines 'fold|posture|hinge' < "$OUT" > "$WORK/after-press.txt"
      show "$WORK/after-press.txt" 20
    else
      echo "not pressed: no button or menu item"
    fi
    echo "::endgroup::"
  done 3< "$WORK/to-press.txt"
  [ "$presses" -gt 0 ] || echo "NO FOLD CONTROL: no menu item or button of $PROCESS names a fold or posture"
}

# --- 3. names (both run beside the DeviceHub part, into files) ----------------------------------------------------------------

# One help text without its OUTPUT OPTIONS block, which every devicectl command repeats.
help_body() {
  awk '/^[A-Z][A-Z ]*:/ { on = ($0 !~ /^OUTPUT OPTIONS:/) } on' "$1"
}

help_subcommands() {
  awk '/^SUBCOMMANDS:/ { on = 1; next } /^[^ ]/ { on = 0 } on && /^  [A-Za-z]/ { print $1 }' "$1"
}

# show_help <words...>: `devicectl <words> --help`; the whole body of the commands that change how a device behaves, else only the lines about a display or a fold.
show_help() {
  run 15 0 xcrun devicectl "$@" --help
  case "$*" in
    *simulate* | *orientation* | "device settings") help_body "$OUT" > "$OUT.body" ;;
    *) help_body "$OUT" | grep -iE 'fold|posture|hinge|(^|[^a-z])lid([^a-z]|$)|display|orientation|simulate' > "$OUT.body" ;;
  esac
  show "$OUT.body" 70
}

probe_devicectl() {
  local sub nested
  OUT="$WORK/out-devicectl.txt"
  show_help device
  help_subcommands "$OUT" > "$WORK/device-commands.txt"
  while IFS= read -r sub <&3; do
    show_help device "$sub"
    help_subcommands "$OUT" > "$WORK/device-nested.txt"
    while IFS= read -r nested <&4; do
      show_help device "$sub" "$nested"
    done 4< "$WORK/device-nested.txt"
  done 3< "$WORK/device-commands.txt"
}

runtime_root() {
  local runtime
  limited 30 xcrun simctl list -j devices > "$WORK/devices.json" 2>/dev/null < /dev/null
  limited 30 xcrun simctl list -j runtimes > "$WORK/runtimes.json" 2>/dev/null < /dev/null
  runtime="$(jq -r --arg u "$UDID" '.devices | to_entries[] | select(any(.value[]; .udid == $u)) | .key' "$WORK/devices.json")"
  jq -r --arg r "$runtime" '.runtimes[] | select(.identifier == $r) | .runtimeRoot' "$WORK/runtimes.json"
}

# The files whose strings are read, the likeliest first: DeviceHub's own code, then CoreDevice and CoreSimulator, then the runtime's SpringBoard and backboardd.
files_to_read() {
  local root="$1" folder
  find "$DEVICE_HUB/Contents" -type f -size +8k 2>/dev/null
  for folder in "$XCODE_CONTENTS/SharedFrameworks" "$DEV_DIR/Library/PrivateFrameworks" /Library/Developer/PrivateFrameworks; do
    find "$folder" -maxdepth 1 \( -iname '*Simulator*.framework' -o -iname '*DeviceHub*.framework' -o -iname '*DeviceKit*.framework' -o -iname 'CoreDevice*.framework' \) 2>/dev/null
  done | while IFS= read -r folder; do find "$folder" -type f -size +8k 2>/dev/null; done
  if [ -d "$root" ]; then
    find "$root/System/Library/CoreServices/SpringBoard.app" "$root/usr/libexec/backboardd" -type f -size +8k 2>/dev/null
    find "$root/System/Library/PrivateFrameworks" -maxdepth 2 -type f \( -name 'SpringBoard*' -o -name 'BackBoard*' -o -name 'FrontBoard*' \) 2>/dev/null
  fi
}

# Reads file names on standard input; prints "<file> <tab> <string>" once per file for each string about a fold, posture, hinge or lid. In perl, not `strings`: that hung on three files in the first run.
fold_strings() {
  LC_ALL=C perl -e '
    $| = 1; my ($read, $hits) = (0, 0);
    while (my $file = <STDIN>) {
      chomp $file;
      open(my $in, "<:raw", $file) or next;
      read($in, my $magic, 4);
      next unless $magic =~ /^(?:\xcf\xfa\xed\xfe|\xca\xfe\xba[\xbe\xbf])/ && -s $file < 400_000_000;
      seek($in, 0, 0); { local $/; $data = <$in>; }
      $read++; my (%seen, $n);
      while ($data =~ /([\x20-\x7e]{4,300})/g) {
        my $s = $1; next if $seen{$s};
        (my $t = $s) =~ s/folder|scaffold|manifold|(?:case|string|unicode)[ _]?fold(?:ing|ed)?|fold(?:ing)?[ _]?case//ig;
        next unless $t =~ /fold|posture|hinge/i || $t =~ /(?<![A-Za-z])[Ll]id(?![a-z])|[a-z]Lid(?![a-z])/;
        $seen{$s} = 1; $hits++; last if ++$n > 80;
        print "$file\t$s\n";
      }
    }
    print "ALL READ: $read binaries, $hits strings\n";'
}
export -f fold_strings

probe_strings() {
  local root
  root="$(runtime_root)"
  echo "RUNTIME ROOT: ${root:-not found}"
  if [ -d "$root" ]; then
    echo "--- files of the runtime named after a fold, posture or hinge"
    limited 40 find "$root" \( -iname '*fold*' -o -iname '*posture*' -o -iname '*hinge*' \) ! -iname '*folder*' < /dev/null 2>/dev/null | head -n 60
  fi
  echo "--- strings (at most 80 per file; no ALL READ line at the end means the $STRINGS_SECONDS s ran out)"
  files_to_read "$root" | awk '!seen[$0]++' > "$WORK/binaries.txt"
  # The list goes in as a file name: `limited` keeps standard input, but a killed reader must not leave a half-read pipe.
  limited "$STRINGS_SECONDS" bash -c 'fold_strings < "$1"' _ "$WORK/binaries.txt"
}

# show_background <pid> <seconds> <title> <file> <max lines>
show_background() {
  if ! wait_for_end "$1" "$2"; then
    echo "::warning::$3: still running after $2 more seconds, stopped; its list is not complete"
    pkill -P "$1" 2>/dev/null
    kill "$1" 2>/dev/null
  fi
  wait "$1" 2>/dev/null
  echo "::group::$3"
  show "$4" "$5"
  echo "::endgroup::"
  upload "$4"
}

# --- the probe --------------------------------------------------------------------------------------------------------------

create_release
probe_devicectl > "$WORK/devicectl-help.txt" 2>&1 &
DEVICECTL_PID=$!
probe_strings > "$WORK/fold-strings.txt" 2>&1 &
STRINGS_PID=$!
probe_wrapper
echo "::group::before DeviceHub"
shots before
echo "::endgroup::"
write_scripts
open_device_hub
echo "::group::with DeviceHub open"
shots devicehub-open
echo "::endgroup::"
list_controls
press_fold_controls
show_background "$DEVICECTL_PID" 30 "devicectl help" "$WORK/devicectl-help.txt" 500
show_background "$STRINGS_PID" 60 "names in the binaries" "$WORK/fold-strings.txt" 400
rm -rf "$WORK"
echo "probe finished after $SECONDS s"
exit 0
