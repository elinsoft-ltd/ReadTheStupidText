#!/usr/bin/env bash
# Slice 444 (B2): opens (unfolds) the iPhone Duo simulator, so its inner display LCD-1 is on. simctl and devicectl have no command for it and System Events sees no window of Device Hub
# (run 51595518591), so this presses the "fully open" pose button in Device Hub's window with a mouse click at its place on the Mac's screen.
#   route 1: a CGEvent click from a small Swift program (compiled by --build-mouse before the boot, else here);  route 2: System Events `click at`.
# The proof is a screenshot of LCD-1 that is no longer blank, never a click's exit code. No screenshot at all is not "blank": right after the boot (load average 492, run 51652600806) simctl
# most likely needs more than 15 s for one, so nobody can say then whether a click worked. No permission setting of the Mac is changed; a refused click is only reported.
# Device Hub stays open afterwards: closing it shut the simulator down, and left open the phone ran for 18 minutes (run 51678396453).
# The simulator's screen service can also hang during the unfold (run 51724125836: no screenshot of either display after the first click until the step gave up). When the screenshots after a click
# hit their time limit twice in a row, the phone is shut down and booted again (installed app and files stay) and the unfold starts over, at most 2 times. A phone that does not shut down gets its
# simulator service stopped (it starts again by itself); one that is still not shut down then ends the run with 1.
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-unfold.sh <udid>                 (a booted iPhone Duo simulator; Xcode already selected)
#        ios-sim-duo-unfold.sh --build-mouse <file>   (before the boot, while the Mac is quiet: only compiles the mouse program to <file>; always exit code 0, a failure is a warning)
#   UNFOLD_MOUSE           the file --build-mouse wrote; when it is missing the program is compiled here
#   UNFOLD_BUDGET_SECONDS  no new try starts after this many seconds (default 600)
#   UNFOLD_SHOT_SECONDS    the limit of one simulator screenshot (default 60)
#   UNFOLD_CALM_SECONDS    how long to wait for a first real screenshot before the first click (default 180)
#   UNFOLD_LIGHT_SECONDS   how long to keep asking for a lit picture after a click (default 120)
#   UNFOLD_PICTURES        a folder: the Mac's screen after each click is kept there (default: a temporary folder)
# Exit code: 0 when the inner display shows a picture, 1 when none was seen, 2 on a wrong call.
set -uo pipefail

UDID="${1:-}"
MOUSE_OUT=""
if [ "$UDID" = "--build-mouse" ]; then
  MOUSE_OUT="${2:-}"
  UDID=""
fi
if [ -z "$UDID" ] && [ -z "$MOUSE_OUT" ]; then
  echo "::error::usage: ios-sim-duo-unfold.sh <udid> | --build-mouse <file>"
  exit 2
fi
# The longest run, every limit below hit: the last try of the budget ends after 863 s, each of the 2 restarts takes 841 s (135 s of them to see the phone shut down) and the clicks after it 413 s,
# the evidence 165 s: 3536 s (58.9 min), so the workflow step allows 60 min.
BUDGET="${UNFOLD_BUDGET_SECONDS:-600}"
SHOT_SECONDS="${UNFOLD_SHOT_SECONDS:-60}"
CALM_SECONDS="${UNFOLD_CALM_SECONDS:-180}"
LIGHT_UP_SECONDS="${UNFOLD_LIGHT_SECONDS:-120}"
WINDOW_WAIT_SECONDS=60
# So many screenshots in a row that hit their limit after a click mean a hung screen service. A restart of the phone waits this long for the boot and then leaves at least so long for the clicks.
HUNG_SHOTS=2
MAX_RESTARTS=2
BOOT_SECONDS=240
AFTER_RESTART_SECONDS=150
HUNG=0
RESTARTS=0
END="$BUDGET"
# A blank LCD-1 is an all black PNG of 106123 bytes (run 51595518591); a home screen is about 3 MB.
MIN_LIT_BYTES=300000
OUTER_DISPLAY="LCD"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
PICTURES="${UNFOLD_PICTURES:-$WORK}"
mkdir -p "$PICTURES"
DEVICE_HUB="$(dirname "$(xcode-select -p)")/Applications/DeviceHub.app"
MOUSE="$WORK/duo-mouse"
TARGET_X=""
TARGET_Y=""
CLICKS=0

# INNER_DISPLAY, limited, quoted, file_bytes, pixel_size.
. "$(cd "$(dirname "$0")" && pwd)/ios-sim-duo-common.sh"

# --- the inner display ------------------------------------------------------------------------------------------------------

# display_bytes <display>: the bytes of its screenshot, 0 when there is none (the reason goes to the log); the file stays as $WORK/<display>.png.
display_bytes() {
  local rc=0
  rm -f "$WORK/$1.png"
  limited "$SHOT_SECONDS" xcrun simctl io "$UDID" screenshot "--display=$1" "$WORK/$1.png" > "$WORK/shot.txt" 2>&1 < /dev/null || rc=$?
  if [ "$rc" = "0" ] && [ -s "$WORK/$1.png" ]; then
    file_bytes "$WORK/$1.png"
    return 0
  fi
  if [ "$rc" = "124" ]; then
    echo "$1: no screenshot in $SHOT_SECONDS s (after $SECONDS s)" >&2
  else
    echo "$1: no screenshot, simctl ended with exit code $rc and left no usable file (after $SECONDS s)" >&2
  fi
  quoted "$WORK/shot.txt" >&2
  # A stopped simctl can leave half a file: never measured.
  rm -f "$WORK/$1.png"
  echo 0
  # 124 tells the caller that simctl hung.
  if [ "$rc" = "124" ]; then return 124; fi
}

# HUNG counts the looks in a row at the inner display that hit their time limit: no answer at all, which is not "blank".
inner_is_lit() {
  local rc=0
  INNER_BYTES="$(display_bytes "$INNER_DISPLAY")" || rc=$?
  if [ "$rc" = "124" ]; then HUNG=$((HUNG + 1)); else HUNG=0; fi
  [ "$INNER_BYTES" -ge "$MIN_LIT_BYTES" ]
}

screen_hung() {
  [ "$HUNG" -ge "$HUNG_SHOTS" ]
}

# The last look at the inner display in words: no screenshot is never called blank.
inner_state() {
  if [ "$INNER_BYTES" -eq 0 ]; then
    echo "no screenshot of $INNER_DISPLAY, so it is not known whether it is lit"
  else
    echo "$INNER_DISPLAY is still blank: $INNER_BYTES bytes (under $MIN_LIT_BYTES)"
  fi
}

wait_until_lit() {
  local until=$((SECONDS + LIGHT_UP_SECONDS))
  while :; do
    if inner_is_lit; then return 0; fi
    if screen_hung || [ "$SECONDS" -ge "$until" ]; then return 1; fi
    sleep 2
  done
}

# Waits (bounded) until simctl gives any screenshot of the inner display: the Mac has calmed down enough then to see what a click does. The caller clicks either way.
wait_for_first_screenshot() {
  local start=$SECONDS
  while [ "$INNER_BYTES" -eq 0 ] && [ $((SECONDS - start)) -lt "$CALM_SECONDS" ]; do
    sleep 2
    inner_is_lit || true
  done
  if [ "$INNER_BYTES" -eq 0 ]; then
    echo "::warning::no screenshot of $INNER_DISPLAY within $CALM_SECONDS s: clicking anyway"
  else
    echo "first screenshot of $INNER_DISPLAY: $INNER_BYTES bytes, after $SECONDS s"
  fi
}

report_success() {
  local outer lit_bytes="$INNER_BYTES"
  # One more look once the opening animation is over. A second look without a screenshot does not take back the lit one already seen; a blank one does.
  sleep 3
  outer="$(display_bytes "$OUTER_DISPLAY")"
  if ! inner_is_lit; then
    if [ "$INNER_BYTES" -gt 0 ]; then return 1; fi
    echo "the second look gave no screenshot: the first one counts"
    INNER_BYTES="$lit_bytes"
  fi
  echo "UNFOLDED ($1): $INNER_DISPLAY $INNER_BYTES bytes, $(pixel_size "$WORK/$INNER_DISPLAY.png"); $OUTER_DISPLAY $outer bytes, $(pixel_size "$WORK/$OUTER_DISPLAY.png"); after $SECONDS s"
}

# --- Device Hub and the mouse -----------------------------------------------------------------------------------------------

# `duo-mouse where` prints the screen, the permissions and the line "TARGET x y" (exit code 3: no window of Device Hub yet); `duo-mouse click x y` clicks there. All positions are points, the origin top left.
build_mouse() {
  cat > "$WORK/duo-mouse.swift" <<'EOF'
import ApplicationServices
import CoreGraphics
import Foundation

// Measured on a 1024 x 768 screen (run 51595518591): window x 0 to 1024, bottom edge at 705; the two groups of buttons are centred between the 240 wide sidebar and
// the right edge (x 632), the "fully open" button is at (743, 679).
let sidebarWidth: CGFloat = 240
let fullyOpenFromCentre: CGFloat = 111
let fullyOpenFromBottom: CGFloat = 26

func deviceHubWindow() -> CGRect? {
    let options: CGWindowListOption = [.optionOnScreenOnly, .excludeDesktopElements]
    let windows = CGWindowListCopyWindowInfo(options, kCGNullWindowID) as? [[String: Any]] ?? []
    var largest: CGRect?
    for window in windows {
        guard let layer = window[kCGWindowLayer as String] as? Int, layer == 0,
              let bounds = window[kCGWindowBounds as String] as? NSDictionary,
              let frame = CGRect(dictionaryRepresentation: bounds as CFDictionary) else { continue }
        let owner = window[kCGWindowOwnerName as String] as? String ?? ""
        print("window of \(owner): \(frame)")
        guard owner.replacingOccurrences(of: " ", with: "").lowercased() == "devicehub", frame.width > 500, frame.height > 300 else { continue }
        if frame.width * frame.height > (largest?.width ?? 0) * (largest?.height ?? 0) { largest = frame }
    }
    return largest
}

func printWhere() -> Int32 {
    let display = CGMainDisplayID()
    let screen = CGDisplayBounds(display)
    let mode = CGDisplayCopyDisplayMode(display)
    print("main screen: \(Int(screen.width)) x \(Int(screen.height)) points, \(mode?.pixelWidth ?? 0) x \(mode?.pixelHeight ?? 0) pixels")
    print("may post events: \(CGPreflightPostEventAccess()), trusted for accessibility: \(AXIsProcessTrusted())")
    guard let window = deviceHubWindow() else {
        print("no window of Device Hub")
        return 3
    }
    let centre = (window.minX + sidebarWidth + window.maxX) / 2
    print("TARGET \(Int(centre + fullyOpenFromCentre)) \(Int(window.maxY - fullyOpenFromBottom))")
    return 0
}

func click(at point: CGPoint) -> Int32 {
    let allowed = CGPreflightPostEventAccess()
    print(allowed ? "permission: this process may post events" : "PERMISSION PROBLEM: this process may not post events; the click is posted anyway and is probably dropped")
    let source = CGEventSource(stateID: .hidSystemState)
    let types: [CGEventType] = [.mouseMoved, .leftMouseDown, .leftMouseUp]
    for type in types {
        guard let event = CGEvent(mouseEventSource: source, mouseType: type, mouseCursorPosition: point, mouseButton: .left) else {
            print("could not create a mouse event")
            return 1
        }
        if type != .mouseMoved { event.setIntegerValueField(.mouseEventClickState, value: 1) }
        event.post(tap: .cghidEventTap)
        usleep(150_000)
    }
    return 0
}

let arguments = CommandLine.arguments
if arguments.count == 2, arguments[1] == "where" {
    exit(printWhere())
}
if arguments.count == 4, arguments[1] == "click", let x = Double(arguments[2]), let y = Double(arguments[3]) {
    exit(click(at: CGPoint(x: x, y: y)))
}
print("usage: duo-mouse where | duo-mouse click <x> <y>")
exit(2)
EOF
  if limited 90 xcrun --sdk macosx swiftc -o "$MOUSE" "$WORK/duo-mouse.swift" > "$WORK/swiftc.txt" 2>&1 < /dev/null; then
    echo "mouse program compiled after $SECONDS s"
  else
    echo "::warning::the mouse program did not compile (or took over 90 s): $1"
    quoted "$WORK/swiftc.txt"
    rm -f "$MOUSE"
  fi
}

open_device_hub() {
  limited 20 open -a "$DEVICE_HUB" --args -CurrentDeviceUDID "$UDID" > "$WORK/open.txt" 2>&1 < /dev/null || { echo "open -a DeviceHub.app failed:"; quoted "$WORK/open.txt"; }
}

# Sets TARGET_X and TARGET_Y from the window's real place; fails while there is no window.
find_target() {
  [ -x "$MOUSE" ] || return 1
  limited 15 "$MOUSE" where > "$WORK/where.txt" 2>&1 < /dev/null || return 1
  read -r TARGET_X TARGET_Y <<< "$(awk '$1 == "TARGET" { print $2, $3 }' "$WORK/where.txt")"
  [ -n "$TARGET_X" ] && [ -n "$TARGET_Y" ]
}

# Without a window frame: the place on the desktop's size, for a window that fills the screen above the Dock (63 points high) as it did in run 51595518591.
guess_target() {
  local bounds
  bounds="$(limited 15 osascript -e 'tell application "Finder" to get bounds of window of desktop' 2> "$WORK/finder.txt" < /dev/null | tr -d ' ')"
  case "$bounds" in
    *,*,*,*) ;;
    *) echo "no desktop size from Finder:"; quoted "$WORK/finder.txt"; return 1 ;;
  esac
  TARGET_X="$(echo "$bounds" | awk -F, '{ print int((240 + $3) / 2 + 111) }')"
  TARGET_Y="$(echo "$bounds" | awk -F, '{ print int($4 - 63 - 26) }')"
  echo "GUESSED TARGET: ($TARGET_X, $TARGET_Y) from the desktop bounds $bounds"
}

wait_for_window() {
  local until=$((SECONDS + WINDOW_WAIT_SECONDS))
  while [ -x "$MOUSE" ] && [ "$SECONDS" -lt "$until" ]; do
    if find_target; then return 0; fi
    sleep 2
  done
  return 1
}

mac_picture() {
  limited 15 screencapture -x "$PICTURES/$1.png" > "$WORK/capture.txt" 2>&1 < /dev/null || { echo "screencapture failed:"; quoted "$WORK/capture.txt"; }
}

click_with_cgevent() {
  if [ ! -x "$MOUSE" ]; then
    echo "not tried: no mouse program"
    return 1
  fi
  limited 15 "$MOUSE" click "$TARGET_X" "$TARGET_Y" > "$WORK/click.txt" 2>&1 < /dev/null
  echo "exit code $?"
  quoted "$WORK/click.txt"
}

click_with_system_events() {
  local rc
  limited 15 osascript -e "tell application \"System Events\" to click at {$TARGET_X, $TARGET_Y}" > "$WORK/click.txt" 2>&1 < /dev/null
  rc=$?
  echo "exit code $rc"
  quoted "$WORK/click.txt"
  if grep -qiE 'not allowed|not authori[sz]ed|assistive access|-1719|-1743|-25211' "$WORK/click.txt"; then
    echo "PERMISSION PROBLEM: System Events may not click for this process"
  elif [ "$rc" = "124" ]; then
    echo "possible PERMISSION PROBLEM: no answer in 15 s (a permission question may be open on the Mac's screen)"
  else
    echo "permission: no problem reported"
  fi
}

# try_route <route name> <click function>: succeeds when the inner display lights up after the click.
try_route() {
  CLICKS=$((CLICKS + 1))
  echo "click $CLICKS, $1 at ($TARGET_X, $TARGET_Y), after $SECONDS s"
  # Only looks after this click count as hung.
  HUNG=0
  "$2" || return 1
  if wait_until_lit && report_success "$1"; then
    mac_picture "unfold-$CLICKS-$1"
    return 0
  fi
  mac_picture "unfold-$CLICKS-$1"
  echo "after click $CLICKS and $SECONDS s: $(inner_state)"
  return 1
}

# What the log can keep of a failed run (no Actions artifacts): the sizes of both displays' screenshots and of the Mac's screen.
report_failure() {
  local outer inner
  outer="$(display_bytes "$OUTER_DISPLAY")"
  inner="$(display_bytes "$INNER_DISPLAY")"
  mac_picture "unfold-failed"
  echo "EVIDENCE (0 bytes = no screenshot): $OUTER_DISPLAY $outer bytes, $(pixel_size "$WORK/$OUTER_DISPLAY.png"); $INNER_DISPLAY $inner bytes, $(pixel_size "$WORK/$INNER_DISPLAY.png"); the Mac's screen $(file_bytes "$PICTURES/unfold-failed.png") bytes, $(pixel_size "$PICTURES/unfold-failed.png")"
}

# wait_for_screen <picture name>: waits for Device Hub's window and then for a first screenshot.
wait_for_screen() {
  if ! wait_for_window; then
    echo "::warning::no window of Device Hub found within $WINDOW_WAIT_SECONDS s"
  fi
  if [ -s "$WORK/where.txt" ]; then quoted "$WORK/where.txt"; fi
  # The device's picture and the buttons under it come a little after the window.
  sleep 4
  mac_picture "$1"
  echo "the Mac's screen capture: $(pixel_size "$PICTURES/$1.png") pixels (compare the main screen's points above; clicks are in points)"
  wait_for_first_screenshot
}

# A boot of a phone that is still Booted changes nothing and `bootstatus` answers at once, so a restart counts only after the phone was seen as Shutdown. A shutdown that fails or hangs is followed by
# stopping the simulator service of this runner's own user (the Mac is thrown away after the run).
shut_down_phone() {
  local look state
  limited 30 xcrun simctl shutdown "$UDID" > /dev/null 2>&1 < /dev/null || true
  state="$(device_state "$UDID")"
  if [ "$state" = "Shutdown" ]; then return 0; fi
  echo "::warning::simctl shutdown left the phone $state: stopping CoreSimulatorService, which starts again by itself"
  pkill -9 -U "$(id -u)" -f com.apple.CoreSimulator.CoreSimulatorService || true
  for look in 1 2 3; do
    sleep 5
    state="$(device_state "$UDID")"
    if [ "$state" = "Shutdown" ]; then return 0; fi
  done
  echo "the phone is still $state: not booted again"
  return 1
}

# More clicks cannot help a hung screen service, so the phone is shut down and booted again (boot_again keeps the installed app and the files). Not through ios-sim-steady.sh: that one runs this script.
restart_phone() {
  if [ "$RESTARTS" -ge "$MAX_RESTARTS" ]; then
    echo "no screenshot again after $MAX_RESTARTS restarts of the phone: no more clicks"
    return 1
  fi
  RESTARTS=$((RESTARTS + 1))
  echo "::warning::$HUNG_SHOTS screenshots in a row hung after click $CLICKS: restart $RESTARTS of $MAX_RESTARTS of the phone, after $SECONDS s"
  # A simctl that outlived its time limit would hold the screen service.
  pkill -9 -f "simctl io $UDID" || true
  shut_down_phone || return 1
  boot_again "$UDID" "$BOOT_SECONDS" || { echo "the phone did not boot again"; return 1; }
  open_device_hub
  INNER_BYTES=0
  wait_for_screen "unfold-restart-$RESTARTS"
}

# Clicks until the inner display is lit; no new try starts after <seconds>, but a restart of the phone leaves time for one more.
unfold_until() {
  END="$1"
  while [ "$SECONDS" -lt "$END" ]; do
    # Brings the window to the front again, and finds it again: it may have moved or come late.
    open_device_hub
    sleep 1
    if find_target || guess_target; then
      if try_route cgevent click_with_cgevent; then return 0; fi
      if ! screen_hung; then
        if [ "$SECONDS" -ge "$END" ]; then break; fi
        if try_route system-events click_with_system_events; then return 0; fi
      fi
      if screen_hung; then
        restart_phone || return 1
        # The click before the restart may have worked: no blind second click.
        if [ "$INNER_BYTES" -ge "$MIN_LIT_BYTES" ] && report_success "open after the restart"; then return 0; fi
        if [ $((SECONDS + AFTER_RESTART_SECONDS)) -gt "$END" ]; then END=$((SECONDS + AFTER_RESTART_SECONDS)); fi
      fi
    fi
    sleep 2
  done
  return 1
}

give_up() {
  echo "::error::the iPhone Duo simulator was not seen unfolded after $CLICKS click(s) and $SECONDS s: $(inner_state)"
  report_failure
  exit 1
}

# --- only the mouse program, before the boot ----------------------------------------------------------------------------------

if [ -n "$MOUSE_OUT" ]; then
  build_mouse "the unfold step tries once more"
  if [ -x "$MOUSE" ] && ! mv "$MOUSE" "$MOUSE_OUT"; then
    echo "::warning::could not put the mouse program at $MOUSE_OUT: the unfold step compiles it again"
  fi
  exit 0
fi

# --- unfolding --------------------------------------------------------------------------------------------------------------

if inner_is_lit && report_success "it was open already"; then exit 0; fi
echo "before: $(inner_state)"
open_device_hub
if [ -x "${UNFOLD_MOUSE:-}" ]; then
  MOUSE="$UNFOLD_MOUSE"
  echo "mouse program: the one compiled before the boot"
else
  echo "mouse program: none from before the boot, compiling it now"
  build_mouse "only System Events can click"
fi
wait_for_screen "unfold-0-window"

unfold_until "$BUDGET" || give_up
