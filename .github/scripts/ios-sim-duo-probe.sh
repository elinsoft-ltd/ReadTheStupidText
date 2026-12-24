#!/usr/bin/env bash
# Slice 444 (B1, B2): a diagnostic probe of the iPhone Duo simulator. It changes nothing in the store-shot path; its job log answers
#   1. why `simctl io recordVideo` failed with exit code 22 when Maestro 2.12.0 started it (`recordVideo --force --codec h264 <file>.mov`),
#   2. how the simulator names its outer and inner display (`--display` values, `io enumerate`, the device type's profile),
#   3. whether anything reachable from a script unfolds it (devicectl, a Simulator menu item, a Darwin notification).
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-probe.sh <udid>     (a booted iPhone Duo simulator; Xcode already selected)
#   PROBE_BUDGET_SECONDS  no new command starts after this many seconds (default 960)
# Every command is bounded in time and prints its output (each line after "| ") and exit code; a failing command never stops the probe.
# Exit code: 0 when the probe ran to its end, 2 on a missing udid. The findings are in the log, not in the exit code.
set -uo pipefail

UDID="${1:-}"
if [ -z "$UDID" ]; then
  echo "::error::usage: ios-sim-duo-probe.sh <udid>"
  exit 2
fi
BUDGET="${PROBE_BUDGET_SECONDS:-960}"
WORK="$(mktemp -d)"
OUT="$WORK/out.txt"
LAST_RC=0
DEV_DIR="$(xcode-select -p)"
XCODE_CONTENTS="$(dirname "$DEV_DIR")"
SETTINGS_BUNDLE_ID="com.apple.Preferences"
MAX_VIDEO_DISPLAYS=6
MAX_FOLD_TRIES=6

# Runs a command in its own process group with a time limit; exit code 124 on the limit (the same perl form as the workflow's duo_limited).
limited() {
  perl -e 'my $t = shift; my $pid = fork(); if (!$pid) { setpgrp(0, 0); exec @ARGV; exit 127; } $SIG{ALRM} = sub { kill "TERM", -$pid, $pid; sleep 2; kill "KILL", -$pid, $pid; waitpid($pid, 0); exit 124; }; alarm $t; waitpid($pid, 0); exit(($? & 127) ? 128 + ($? & 127) : ($? >> 8));' "$@"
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

# run <seconds> <max lines> <command...>: output in $OUT, exit code in LAST_RC. Never fails.
run() {
  local seconds="$1" lines="$2"
  shift 2
  echo "\$ $*"
  : > "$OUT"
  if [ "$SECONDS" -ge "$BUDGET" ]; then
    LAST_RC=125
    echo "SKIPPED: the probe's $BUDGET s are used up"
    return 0
  fi
  limited "$seconds" "$@" > "$OUT" 2>&1 < /dev/null
  LAST_RC=$?
  show "$OUT" "$lines"
  if [ "$LAST_RC" = "124" ]; then
    echo "exit code: 124 (stopped after $seconds s)"
  else
    echo "exit code: $LAST_RC"
  fi
}

# Keeps the lines about folding; words such as "folder" and "scaffold" do not count.
fold_lines() {
  LC_ALL=C perl -ne '(my $t = $_) =~ s/folder|scaffold|manifold//ig; print if $t =~ /fold|posture|hinge/i;'
}

# fold_strings <file>: the distinct fold strings of one binary (run through `bash -c`, so it is exported).
fold_strings() {
  strings -a "$1" | fold_lines | awk '!seen[$0]++'
}
export -f fold_lines fold_strings

# --- displays ---------------------------------------------------------------------------------------------------------------

# The values the --display paragraphs of a help text put in quotes, one per line.
help_display_values() {
  awk '/^[ \t]*--/ { on = ($1 ~ /^--display/) } /^[ \t]*$/ { on = 0 } on' "$1" | grep -oE '"[^"]+"' | tr -d '"'
}

# The names in the `io enumerate` output: any "...name: X" line, and any LCD-<n> token (the forum post saw a display named LCD-1).
enumerate_display_values() {
  sed -nE 's/^.*[Nn]ame:[[:space:]]*(.*[^[:space:]])[[:space:]]*$/\1/p' "$1"
  grep -oE 'LCD-?[0-9]+' "$1"
}

screenshot() {
  local file="$WORK/shot-$1.png"
  shift
  rm -f "$file"
  run 30 20 xcrun simctl io "$UDID" screenshot "$@" "$file"
  if [ -s "$file" ]; then
    echo "SIZE $(sips -g pixelWidth -g pixelHeight "$file" 2>&1 | awk '/pixelWidth/ {w = $2} /pixelHeight/ {h = $2} END {print w " x " h}'), $(wc -c < "$file" | tr -d ' ') bytes (screenshot ${*:-with no option}); a very small file means a blank display"
    return 0
  fi
  echo "NO FILE (screenshot ${*:-with no option})"
  return 1
}

# Which displays the device has now, and what a plain screenshot shows: run before and after each try to unfold.
measure() {
  echo "--- displays now: $1"
  run 30 120 xcrun simctl io "$UDID" enumerate
  screenshot measure || true
}

# --- recordings -------------------------------------------------------------------------------------------------------------

video_size() {
  echo "BYTES $(wc -c < "$1" | tr -d ' ')"
  if command -v ffprobe > /dev/null; then
    run 20 10 ffprobe -v error -select_streams v:0 -show_entries stream=codec_name,width,height,duration -of default=noprint_wrappers=1 "$1"
  fi
  if command -v avmediainfo > /dev/null; then
    run 20 40 avmediainfo "$1"
  fi
  # mdls answers null for a folder Spotlight does not index: a null here is no evidence about the file.
  run 20 10 mdls -name kMDItemPixelWidth -name kMDItemPixelHeight -name kMDItemCodecs -name kMDItemDurationSeconds "$1"
}

# Something that changes on the screen while a recording runs, about 5 seconds.
change_the_screen() {
  limited 10 xcrun simctl launch "$UDID" "$SETTINGS_BUNDLE_ID" > /dev/null 2>&1 < /dev/null
  sleep 1
  limited 10 xcrun simctl ui "$UDID" appearance dark > /dev/null 2>&1 < /dev/null
  sleep 2
  limited 10 xcrun simctl ui "$UDID" appearance light > /dev/null 2>&1 < /dev/null
  sleep 1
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

# record <file name> <options...>: starts the recorder, changes the screen, stops it with SIGINT.
record() {
  local file="$WORK/$1" pid rc i how="stopped with SIGINT"
  shift
  rm -f "$file"
  echo "\$ xcrun simctl io $UDID recordVideo $* $(basename "$file")"
  if [ "$SECONDS" -ge "$BUDGET" ]; then
    echo "SKIPPED: the probe's $BUDGET s are used up"
    return 0
  fi
  # A background process of a script starts with SIGINT ignored; perl puts the default back before it becomes xcrun, and keeps the pid.
  perl -e '$SIG{INT} = "DEFAULT"; exec @ARGV; exit 127;' xcrun simctl io "$UDID" recordVideo "$@" "$file" > "$OUT" 2>&1 < /dev/null &
  pid=$!
  # As Maestro does: up to 10 s for the recorder to fail or to create its file.
  for i in $(seq 1 100); do
    kill -0 "$pid" 2>/dev/null || break
    [ -e "$file" ] && break
    sleep 0.1
  done
  if kill -0 "$pid" 2>/dev/null; then
    [ -e "$file" ] || echo "(no file after 10 s, the recorder is still running)"
    change_the_screen
  fi
  if kill -0 "$pid" 2>/dev/null; then
    kill -INT "$pid" 2>/dev/null
    if ! wait_for_end "$pid" 20; then
      how="KILLED: it did not end within 20 s of SIGINT"
      kill -KILL "$pid" 2>/dev/null
    fi
  else
    how="ended by itself, before SIGINT"
  fi
  wait "$pid"
  rc=$?
  show "$OUT" 60
  echo "exit code: $rc ($how)"
  if [ -s "$file" ]; then
    video_size "$file"
  else
    echo "NO FILE (recordVideo $*)"
  fi
}

# --- unfolding --------------------------------------------------------------------------------------------------------------

# The Simulator and Device Hub apps under the selected Xcode, one path per line.
simulator_apps() {
  find "$DEV_DIR/Applications" "$XCODE_CONTENTS/Applications" -maxdepth 2 -name '*.app' 2>/dev/null | grep -iE '/(Simulator|Device ?Hub)[^/]*\.app$'
}

# The binaries whose strings may name a fold command: simctl, devicectl, the apps above with their frameworks, CoreSimulator and SimulatorKit.
fold_binaries() {
  local app folder
  echo "$DEV_DIR/usr/bin/simctl"
  xcrun --find devicectl 2>/dev/null
  while IFS= read -r app; do
    find "$app/Contents/MacOS" -type f 2>/dev/null
    find "$app/Contents/Frameworks" -maxdepth 1 -name '*.framework' 2>/dev/null | framework_binaries
  done < "$WORK/apps.txt"
  for folder in "$DEV_DIR/Library/PrivateFrameworks" "$XCODE_CONTENTS/SharedFrameworks" /Library/Developer/PrivateFrameworks; do
    find "$folder" -maxdepth 1 \( -iname '*Simulator*.framework' -o -iname '*DeviceHub*.framework' \) 2>/dev/null | framework_binaries
  done
  find /Library/Developer/PrivateFrameworks/CoreSimulator.framework/Versions/A/Resources/bin -type f 2>/dev/null
}

# A framework folder on stdin -> its main binary.
framework_binaries() {
  local framework
  while IFS= read -r framework; do
    echo "$framework/$(basename "$framework" .framework)"
  done
}

app_process_name() {
  /usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$1/Contents/Info.plist" 2>/dev/null || basename "$1" .app
}

write_menu_scripts() {
  # Prints one "menu<TAB>item[<TAB>submenu item]" line per menu item of the process named in the first argument.
  cat > "$WORK/list-menus.applescript" <<'EOF'
on run argv
  set found to ""
  tell application "System Events" to tell process (item 1 of argv)
    set frontmost to true
    repeat with topItem in menu bar items of menu bar 1
      set topName to (name of topItem) as text
      set found to found & topName & linefeed
      try
        repeat with entry in menu items of menu 1 of topItem
          set entryName to (name of entry) as text
          if entryName is not "missing value" then
            set found to found & topName & tab & entryName & linefeed
            try
              repeat with subEntry in menu items of menu 1 of entry
                set found to found & topName & tab & entryName & tab & ((name of subEntry) as text) & linefeed
              end repeat
            end try
          end if
        end repeat
      end try
    end repeat
  end tell
  return found
end run
EOF
  # Arguments: process, menu, item, and the submenu item when there is one.
  cat > "$WORK/click-menu.applescript" <<'EOF'
on run argv
  tell application "System Events" to tell process (item 1 of argv)
    set frontmost to true
    set entry to menu item (item 3 of argv) of menu 1 of menu bar item (item 2 of argv) of menu bar 1
    if (count of argv) > 3 then set entry to menu item (item 4 of argv) of menu 1 of entry
    set wasEnabled to enabled of entry
    click entry
    return "clicked; enabled was " & wasEnabled
  end tell
end run
EOF
  # The window's buttons: the fold control may sit in the window's toolbar and not in a menu.
  cat > "$WORK/list-buttons.applescript" <<'EOF'
on run argv
  set found to ""
  tell application "System Events" to tell process (item 1 of argv)
    repeat with win in windows
      set found to found & "window: " & ((name of win) as text) & linefeed
      repeat with element in entire contents of win
        try
          set found to found & ((role of element) as text) & tab & ((name of element) as text) & tab & ((description of element) as text) & linefeed
        end try
      end repeat
    end repeat
  end tell
  return found
end run
EOF
}

try_menu_items() {
  local process="$1" menu item sub tries=0
  while IFS=$'\t' read -r menu item sub <&3; do
    [ -n "$item" ] || continue
    [ "$tries" -lt "$MAX_FOLD_TRIES" ] || break
    tries=$((tries + 1))
    if [ -n "$sub" ]; then
      run 20 10 osascript "$WORK/click-menu.applescript" "$process" "$menu" "$item" "$sub"
    else
      run 20 10 osascript "$WORK/click-menu.applescript" "$process" "$menu" "$item"
    fi
    sleep 4
    measure "after the menu item $menu > $item${sub:+ > $sub} in $process"
  done 3< "$WORK/fold-menu.txt"
  [ "$tries" -gt 0 ] || echo "no menu item of $process names a fold, posture or hinge"
}

probe_app() {
  local app="$1" process
  process="$(app_process_name "$app")"
  echo "::group::menus of $app (process $process)"
  run 30 10 open -a "$app" --args -CurrentDeviceUDID "$UDID"
  sleep 10
  run 60 250 osascript "$WORK/list-menus.applescript" "$process"
  fold_lines < "$OUT" > "$WORK/fold-menu.txt"
  run 60 120 osascript "$WORK/list-buttons.applescript" "$process"
  echo "::endgroup::"
  echo "::group::fold menu items of $process"
  measure "with $process open, before any try"
  try_menu_items "$process"
  echo "::endgroup::"
}

# Darwin notification names (reverse-DNS strings) that name a fold, posted inside the simulator.
try_notifications() {
  local name tries=0
  while IFS= read -r name <&3; do
    [ "$tries" -lt "$MAX_FOLD_TRIES" ] || break
    tries=$((tries + 1))
    run 20 10 xcrun simctl spawn "$UDID" notifyutil -p "$name"
    sleep 3
    measure "after the notification $name"
  done 3< "$WORK/notifications.txt"
  [ "$tries" -gt 0 ] || echo "no notification name about a fold, posture or hinge in the binaries read"
}

# --- the probe --------------------------------------------------------------------------------------------------------------

probe_help() {
  local topic
  echo "::group::simctl help"
  run 20 200 xcrun simctl help
  for topic in io ui; do
    run 20 200 xcrun simctl help "$topic"
    cp "$OUT" "$WORK/help-$topic.txt"
  done
  for topic in recordVideo screenshot; do
    run 20 80 xcrun simctl io "$UDID" help "$topic"
    cat "$OUT" >> "$WORK/help-io.txt"
  done
  echo "::endgroup::"
}

probe_displays() {
  echo "::group::simctl io enumerate"
  run 30 200 xcrun simctl io "$UDID" enumerate
  cp "$OUT" "$WORK/enumerate.txt"
  echo "::endgroup::"
  { help_display_values "$WORK/help-io.txt"; enumerate_display_values "$WORK/enumerate.txt"; } | awk 'NF && !seen[$0]++' > "$WORK/displays.txt"
  echo "display values from the help text and enumerate:"
  show "$WORK/displays.txt" 40
}

probe_device_type() {
  local type bundle plist
  echo "::group::device type profile"
  limited 30 xcrun simctl list -j devices > "$WORK/devices.json" 2>/dev/null < /dev/null
  limited 30 xcrun simctl list -j devicetypes > "$WORK/devicetypes.json" 2>/dev/null < /dev/null
  type="$(jq -r --arg u "$UDID" '.devices[][] | select(.udid == $u) | .deviceTypeIdentifier' "$WORK/devices.json")"
  bundle="$(jq -r --arg t "$type" '.devicetypes[] | select(.identifier == $t) | .bundlePath' "$WORK/devicetypes.json")"
  echo "device type: ${type:-not found}; bundle: ${bundle:-not found}"
  if [ -d "$bundle" ]; then
    run 20 80 find "$bundle" -type f
    while IFS= read -r plist <&3; do
      run 20 260 plutil -p "$plist"
    done 3< <(find "$bundle" -name '*.plist' ! -name 'Info.plist')
  fi
  echo "::endgroup::"
}

probe_screenshots() {
  local value n=0
  echo "::group::screenshots"
  screenshot default || true
  # The names the help text and enumerate gave, then guesses; the last one is wrong on purpose: its error may list the valid values.
  cat "$WORK/displays.txt" > "$WORK/shot-displays.txt"
  printf '%s\n' LCD LCD-1 internal external inner outer 0 1 probe-invalid >> "$WORK/shot-displays.txt"
  : > "$WORK/video-displays.txt"
  while IFS= read -r value <&3; do
    n=$((n + 1))
    if screenshot "$n" "--display=$value"; then
      echo "$value" >> "$WORK/video-displays.txt"
    fi
  done 3< <(awk '!seen[$0]++' "$WORK/shot-displays.txt")
  echo "::endgroup::"
}

probe_recordings() {
  local value n=0
  echo "::group::recordVideo with no display"
  record none.mp4
  record h264.mp4 --codec=h264
  record hevc.mp4 --codec=hevc
  # Maestro 2.12.0's own command line (its screenrecord.sh): the one that gave exit code 22.
  record maestro.mov --force --codec h264
  echo "::endgroup::"
  echo "::group::recordVideo per display"
  # The displays a screenshot worked for first, then the others the help text or enumerate named.
  while IFS= read -r value <&3; do
    n=$((n + 1))
    if [ "$n" -gt "$MAX_VIDEO_DISPLAYS" ]; then
      echo "not recorded (limit of $MAX_VIDEO_DISPLAYS): $value"
      continue
    fi
    record "display-$n.mp4" --codec=h264 "--display=$value"
  done 3< <(cat "$WORK/video-displays.txt" "$WORK/displays.txt" | awk '!seen[$0]++')
  echo "::endgroup::"
}

probe_tools() {
  echo "::group::devicectl"
  run 30 80 xcrun devicectl help
  run 30 120 xcrun devicectl help device
  echo "::endgroup::"
  echo "::group::apps under $XCODE_CONTENTS"
  run 30 80 find "$DEV_DIR/Applications" "$XCODE_CONTENTS/Applications" -maxdepth 2 -name '*.app'
  simulator_apps > "$WORK/apps.txt"
  echo "::endgroup::"
}

probe_strings() {
  local binary
  : > "$WORK/fold-strings.txt"
  while IFS= read -r binary <&3; do
    [ -f "$binary" ] || continue
    echo "::group::fold strings of $binary"
    run 40 60 bash -c 'fold_strings "$1"' _ "$binary"
    cat "$OUT" >> "$WORK/fold-strings.txt"
    echo "::endgroup::"
  done 3< <(fold_binaries | awk '!seen[$0]++')
  # Whole reverse-DNS strings only; a format string or a path is no notification name.
  grep -E '^com\.apple\.[A-Za-z0-9._-]+$' "$WORK/fold-strings.txt" | awk '!seen[$0]++' > "$WORK/notifications.txt"
}

probe_unfold() {
  local app
  write_menu_scripts
  while IFS= read -r app <&4; do
    probe_app "$app"
  done 4< "$WORK/apps.txt"
  [ -s "$WORK/apps.txt" ] || echo "no Simulator or Device Hub app found under $XCODE_CONTENTS"
  echo "::group::fold notifications"
  try_notifications
  echo "::endgroup::"
}

probe_help
probe_displays
probe_device_type
probe_screenshots
probe_recordings
probe_tools
probe_strings
probe_unfold
rm -rf "$WORK"
echo "probe finished after $SECONDS s"
exit 0
