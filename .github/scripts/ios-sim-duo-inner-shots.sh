#!/usr/bin/env bash
# Slice 444 (B2): the six store shots of the iPhone Duo's inner display, without a Maestro flow. On the unfolded phone Maestro does not see the app where it is: the shelf was showing, but its elements stood at
# [-203,-273][748,396], so no `visible:` and no tap worked (run 51689865535). So every screen is reached with one test hook, given to the app as launch arguments (the form Maestro's
# launchApp `arguments` has: -cmd open-book -id ... -page 6; one hook per app start), the app's own HOOK line in Library/test-hook.log says when it is there, and simctl takes the picture.
# The same six screens as .maestro/dino/store-shot-ios-duo-1..6. All six are taken in PORTRAIT and again in LANDSCAPE_LEFT, because nobody has seen yet which one is right; the choice is made on the PC.
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.
#
# Usage: ios-sim-duo-inner-shots.sh <udid> <bundle id> <width> <height> <out folder>      (the portrait size in pixels; the phone is booted and unfolded, the book packages are in the app's folder)
#   Writes <out folder>/store-dino-iphone-duo-inner-<n>-<screen>-<portrait|landscape-left>.png, and for a screen that was never ready failed-<the same name> (only evidence, never a store shot).
#   INNER_BUDGET_SECONDS  the time of the whole call (default 7200): no screen starts with under 300 s left, and a screen under way ends within about 8 minutes after it
#   INNER_SHELF_SECONDS   how long the full shelf may take (default 600)
#   INNER_HOOK_SECONDS    how long one hook may take (default 180)
#   INNER_SETTLE_LOOKS    how many pictures are compared, 5 s apart, until two in a row are the same (default 8)
#   INNER_SCREENS         the screens to take, by name (default all six; the stub tests take fewer)
#   INNER_SOUND_SECONDS   how long the Spanish page's sound download may take (default 600)
#   INNER_RELEASE_TAG     the draft release each picture goes to as soon as it is taken, with GITHUB_REPOSITORY (empty: nothing is uploaded)
# Exit code: 0 when every screen has a picture in at least one orientation, 1 when one has none or a shot could not be uploaded, 2 on a wrong call.
set -uo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/ios-sim-duo-common.sh"

if [ "$#" -ne 5 ]; then
  echo "::error::usage: ios-sim-duo-inner-shots.sh <udid> <bundle id> <width> <height> <out folder>"
  exit 2
fi
UDID="$1"
BUNDLE_ID="$2"
WIDTH="$3"
HEIGHT="$4"
OUT="$5"
BUDGET="${INNER_BUDGET_SECONDS:-7200}"
SHELF_SECONDS="${INNER_SHELF_SECONDS:-600}"
HOOK_SECONDS="${INNER_HOOK_SECONDS:-180}"
SETTLE_LOOKS="${INNER_SETTLE_LOOKS:-8}"
SOUND_SECONDS="${INNER_SOUND_SECONDS:-600}"
RELEASE_TAG="${INNER_RELEASE_TAG:-}"
# How many lines the hook log had before the last launch.
HOOK_FROM=0
BOOK="three-little-pigs"
SCREENS="${INNER_SCREENS:-1-picture 2-voices 3-record 4-language 5-shelf 6-ages}"
PREFIX="store-dino-iphone-duo-inner"
LOOK_SECONDS=3
# The language the app has stored; empty while it is not known.
LANGUAGE=""
mkdir -p "$OUT"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

# within <seconds>: that many seconds, or what the budget has left when that is less (never under 1: `limited 0` would mean no limit).
within() {
  local left=$((BUDGET - SECONDS))
  if [ "$left" -gt "$1" ]; then left="$1"; fi
  if [ "$left" -lt 1 ]; then left=1; fi
  echo "$left"
}

log_lines() {
  if [ -f "$HOOK_LOG" ]; then wc -l < "$HOOK_LOG" | tr -d ' '; else echo 0; fi
}

# hook <seconds> <marker> <launch arguments...>: starts the app with one hook and waits for "HOOK <marker>" in the lines written since. Ends at once when the hook itself says it failed.
hook() {
  local seconds marker name before rc=0 looks=0 start
  seconds="$(within "$1")"
  marker="$2"
  name="${marker%% *}"
  shift 2
  before="$(log_lines)"
  HOOK_FROM="$before"
  limited "$(within 90)" xcrun simctl launch --terminate-running-process "$UDID" "$BUNDLE_ID" "$@" > "$WORK/launch.txt" 2>&1 < /dev/null || rc=$?
  if [ "$rc" != "0" ]; then
    echo "$name: simctl launch ended with exit code $rc"
    quoted "$WORK/launch.txt"
    return "$rc"
  fi
  start=$SECONDS
  while :; do
    tail -n +$((before + 1)) "$HOOK_LOG" > "$WORK/new.txt" 2> /dev/null || true
    if grep -qF "HOOK $marker" "$WORK/new.txt"; then
      echo "$name: ready after $((SECONDS - start)) s"
      return 0
    fi
    if grep -qE "HOOK $name (failed|fault|unknown)" "$WORK/new.txt"; then break; fi
    looks=$((looks + 1))
    if [ $((looks * LOOK_SECONDS)) -gt "$seconds" ] || [ $((SECONDS - start)) -ge "$seconds" ]; then break; fi
    sleep "$LOOK_SECONDS"
  done
  echo "::warning::$name: no 'HOOK $marker' after $((SECONDS - start)) s (limit $seconds s); the last lines of the app's hook log:"
  tail -n 15 "$WORK/new.txt" | LC_ALL=C sed 's/^/| /'
  return 1
}

# Restarts the app in this language when it has another one; the hook ends on the shelf.
set_language() {
  LANGUAGE=""
  hook "$HOOK_SECONDS" "set-language ok $1" -cmd set-language -lang "$1" || return
  LANGUAGE="$1"
  # The next start of the app stops this one: give it time to store the language.
  sleep 3
}

want_language() {
  if [ "$LANGUAGE" != "$1" ]; then set_language "$1"; fi
}

open_page() {
  hook "$HOOK_SECONDS" "open-book opened page=$1 " -cmd open-book -id "$BOOK" -page "$1"
}

# sound_ended <language>: a page's sound is fetched after the app start and its bar stays until the run ends, which the app logs as an [AudioPack] line. A bar is never on a store shot:
# fails when the run gives up or does not end in time.
sound_ended() {
  local seconds looks=0 start=$SECONDS
  seconds="$(within "$SOUND_SECONDS")"
  while :; do
    tail -n +$((HOOK_FROM + 1)) "$HOOK_LOG" > "$WORK/new.txt" 2> /dev/null || true
    if grep -qE "shelf audio $1: (finished|nothing to fetch)" "$WORK/new.txt"; then
      echo "sound $1: ready after $((SECONDS - start)) s"
      return 0
    fi
    if grep -qE "shelf audio $1: (run failed|run ended by cancel|cancelled by|the store listing failed)" "$WORK/new.txt"; then break; fi
    looks=$((looks + 1))
    if [ $((looks * LOOK_SECONDS)) -gt "$seconds" ] || [ $((SECONDS - start)) -ge "$seconds" ]; then break; fi
    sleep "$LOOK_SECONDS"
  done
  echo "::warning::sound $1: the download did not end after $((SECONDS - start)) s (limit $seconds s); the app's sound lines:"
  grep -F "shelf audio" "$WORK/new.txt" | tail -n 15 | LC_ALL=C sed 's/^/| /'
  return 1
}

# show_screen <screen>: the app shows it when this succeeds.
show_screen() {
  case "$1" in
    1-picture) want_language en && open_page 1 ;;
    2-voices) want_language en && open_page 6 ;;
    3-record) want_language en && hook "$HOOK_SECONDS" "open-record opened $BOOK" -cmd open-record -id "$BOOK" ;;
    4-language) want_language es && open_page 6 && sound_ended es ;;
    5-shelf) set_language en ;;
    # mode=hide: the lock's countdown would show a time on the picture.
    6-ages)
      want_language en && hook "$HOOK_SECONDS" "enter-grown-up entered" -cmd enter-grown-up -tab books -mode hide &&
        echo "::notice::6-ages: a person must check this picture for a price; the script does not look for one" ;;
    *) echo "unknown screen $1"; return 1 ;;
  esac
}

# The app says when a screen is open, not when its pictures are drawn and its animations have ended: waits until two pictures in a row are the same.
# A screen that keeps moving is only a warning (the app said it is open, and someone looks at every shot); no picture at all is a failure.
settle() {
  local look=1 last="" now
  sleep 5
  while [ "$look" -le "$SETTLE_LOOKS" ]; do
    now="$WORK/look-$((look % 2)).png"
    inner_picture "$UDID" "$now" || return 1
    if [ -n "$last" ] && cmp -s "$last" "$now"; then
      echo "the screen is still (picture $look)"
      return 0
    fi
    last="$now"
    if [ $((BUDGET - SECONDS)) -lt 60 ]; then break; fi
    look=$((look + 1))
    sleep 5
  done
  echo "::warning::the screen still changes after $SETTLE_LOOKS pictures at most: taken as it is"
}

upload() {
  limited 300 gh release upload "$RELEASE_TAG" "$1" --clobber --repo "${GITHUB_REPOSITORY:-}" < /dev/null
}

# Each picture goes to the draft release as it is taken, so a time cap or a cancel loses nothing. A failed upload is tried again at the end.
send() {
  if [ -z "$RELEASE_TAG" ] || [ ! -s "$1" ]; then return 0; fi
  if upload "$1"; then return 0; fi
  echo "::warning::could not upload $(basename "$1"): tried again at the end"
  echo "$1" >> "$WORK/unsent.txt"
}

# The second try: fails when a store shot is still not on the release; evidence that stays behind is only a warning.
send_rest() {
  local file lost=0
  if [ ! -f "$WORK/unsent.txt" ]; then return 0; fi
  while IFS= read -r file; do
    if [ ! -s "$file" ] || upload "$file"; then continue; fi
    case "$(basename "$file")" in
      failed-*) echo "::warning::could not upload $(basename "$file")" ;;
      *) echo "::error::could not upload $(basename "$file")"; lost=1 ;;
    esac
  done < "$WORK/unsent.txt"
  return "$lost"
}

take_screen() {
  local file="$OUT/$PREFIX-$1-$2.png" rc=0
  { show_screen "$1" && settle; } || rc=$?
  if [ "$rc" = "0" ]; then bash "$HERE/ios-sim-duo-shot.sh" take "$UDID" "$WIDTH" "$HEIGHT" "$file" || rc=$?; fi
  if [ "$rc" = "0" ]; then
    send "$file"
    return 0
  fi
  # Never left under a store shot's name.
  if [ -s "$file" ]; then
    mv "$file" "$OUT/failed-$(basename "$file")"
    send "$OUT/failed-$(basename "$file")"
  else
    keep_evidence "$PREFIX-$1-$2"
  fi
  return "$rc"
}

# One picture of what the phone shows now, blank or not.
keep_evidence() {
  limited 60 xcrun simctl io "$UDID" screenshot "--display=$INNER_DISPLAY" "$OUT/failed-$1.png" > /dev/null 2>&1 < /dev/null || rm -f "$OUT/failed-$1.png"
  send "$OUT/failed-$1.png"
}

turn_phone() {
  local left=$((BUDGET - SECONDS))
  if [ "$left" -gt 1200 ]; then left=1200; fi
  ORIENTATION_BUDGET_SECONDS="$left" bash "$HERE/ios-sim-duo-orientation.sh" "$UDID" "$BUNDLE_ID" "$1" "$OUT/orientation"
}

# came_back <exit code>: succeeds when the failure was a dropped simulator service and the phone is booted and unfolded again.
came_back() {
  if [ $((BUDGET - SECONDS)) -lt 900 ]; then return 1; fi
  STEADY_BUDGET_SECONDS=600 bash "$HERE/ios-sim-steady.sh" recover "$UDID" "$1"
}

# try_screen <screen> <orientation> <name of it in the file>: one more time after a dropped simulator service; the boot turns the phone back, so it is turned again first.
try_screen() {
  local rc=0
  bash "$HERE/ios-sim-steady.sh" note
  take_screen "$1" "$3" || rc=$?
  if [ "$rc" = "0" ]; then return 0; fi
  came_back "$rc" || return 1
  echo "$1 is taken once more after the simulator drop"
  turn_phone "$2" || return 1
  take_screen "$1" "$3" || return 1
  rm -f "$OUT/failed-$PREFIX-$1-$3.png"
}

# skip-first-run answers while the test books are still being imported, and the next launch stops the app: import-test-book answers only when they are all in.
install_shelf() {
  hook "$HOOK_SECONDS" "skip-first-run ok" -cmd skip-first-run -lang en &&
    hook "$SHELF_SECONDS" "import-test-book ok all" -cmd import-test-book -id all &&
    hook "$SHELF_SECONDS" "full-shelf ok" -cmd full-shelf
}

# take_set <orientation> <name of it in the files>
take_set() {
  local screen turn_rc=0
  bash "$HERE/ios-sim-steady.sh" note
  turn_phone "$1" || turn_rc=$?
  if [ "$turn_rc" != "0" ] && came_back "$turn_rc"; then
    turn_rc=0
    turn_phone "$1" || turn_rc=$?
  fi
  if [ "$turn_rc" != "0" ]; then
    echo "::warning::the phone was not turned to $1: no shots in it"
    return
  fi
  for screen in $SCREENS; do
    if [ $((BUDGET - SECONDS)) -lt 300 ]; then
      echo "::warning::$screen in $1 and the screens after it are not taken: only $((BUDGET - SECONDS)) s left"
      return
    fi
    echo "::group::$screen $2"
    if try_screen "$screen" "$1" "$2"; then echo "INNER $screen $2: taken, after $SECONDS s"; else echo "::warning::INNER $screen $2: no shot, after $SECONDS s"; fi
    echo "::endgroup::"
  done
}

container="$(limited 60 xcrun simctl get_app_container "$UDID" "$BUNDLE_ID" data 2> /dev/null < /dev/null)"
if [ -z "$container" ]; then
  echo "::error::simctl does not give the data folder of $BUNDLE_ID"
  exit 1
fi
HOOK_LOG="$container/Library/test-hook.log"
# The record page asks for the microphone otherwise, and nobody can tap its dialog away.
limited 60 xcrun simctl privacy "$UDID" grant microphone "$BUNDLE_ID" < /dev/null || echo "::warning::simctl could not grant the microphone (exit code $?): look for its dialog on the record shots"

bash "$HERE/ios-sim-steady.sh" note
shelf_rc=0
install_shelf || shelf_rc=$?
if [ "$shelf_rc" != "0" ] && came_back "$shelf_rc"; then
  shelf_rc=0
  install_shelf || shelf_rc=$?
fi
if [ "$shelf_rc" != "0" ]; then
  keep_evidence full-shelf
  send_rest
  echo "::error::the full shelf was not installed: no shots are taken"
  exit 1
fi

take_set PORTRAIT portrait
take_set LANDSCAPE_LEFT landscape-left

missing=0
for screen in $SCREENS; do
  if [ ! -s "$OUT/$PREFIX-$screen-portrait.png" ] && [ ! -s "$OUT/$PREFIX-$screen-landscape-left.png" ]; then
    echo "::error::$screen has no shot in any orientation"
    missing=1
  fi
done
send_rest || missing=1
exit "$missing"
