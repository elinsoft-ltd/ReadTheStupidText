#!/bin/bash
# Slice 648 F3: makes an ordinary emulator change its screen size with the app's Debug `fold-state` hook, as a real fold-out phone does. The fold flows (.maestro/dino/store-fold.yaml,
# dino-fold-corner-gate-settings.yaml) set the fold with `cmd: fold-state`, but an AVD's window never changes by itself; this script watches the app's test log and resizes the window to match.
#
# How to use (Git Bash, always emulator-5554, the Debug Dino app installed):
#   1. start it:        bash tools/emulator/fold-follow.sh fold8 1500 &      (fold8 = Galaxy Z Fold8, ultra = Fold8 Ultra; the second number is the most seconds it runs)
#   2. run the flow:    pwsh -NoProfile -File tools/emulator/run-flows.ps1 -App dino -Flow store-fold      (or -Flow store-duo, the unfolded Surface Duo)
#   3. stop it:         kill %1   (or kill <its pid>): TERM or INT puts the size and density back and stops the adb logcat child; it also stops by itself after the second number.
# It starts on the inner (unfolded) size. A "fold-state ok ...-outer" line shrinks the window to the outer size; a "...-inner" line grows it and sends the hook once more, because the hook puts the fold
# in the middle of the window it saw when it ran (the narrow one).
S=emulator-5554
PKG=uk.sirous.dinoreader.dbg
case "$1" in
  fold8) INNER=2250x1688; OUTER=1079x1727 ;;
  ultra) INNER=2100x2100; OUTER=1079x2520 ;;
  *) echo "usage: fold-follow.sh <fold8|ultra> <max seconds>"; exit 2 ;;
esac
MAX="${2:-600}"
LOGF=$(mktemp)
LPID=""
STOP=""

cleanup() {
  [ -n "$LPID" ] && kill "$LPID" 2>/dev/null
  adb -s $S shell wm size reset </dev/null
  adb -s $S shell wm density reset </dev/null
  rm -f "$LOGF"
  echo "size put back"
}
# TERM and INT only set a flag: the loop below looks at it every half second, so the reset in `cleanup` always runs (a trap on EXIT alone did not run when the script was killed).
trap 'STOP=1' TERM INT
trap cleanup EXIT

adb -s $S shell wm density 420 </dev/null
adb -s $S shell wm size $INNER </dev/null
CUR=$INNER
ACT=$(adb -s $S shell cmd package resolve-activity --brief $PKG </dev/null | tail -1 | tr -d '\r')
echo "start size=$CUR activity=$ACT"

adb -s $S logcat -T 1 -s RTST-TEST </dev/null >"$LOGF" 2>/dev/null &
LPID=$!
SEEN=0
while [ -z "$STOP" ] && [ "$SECONDS" -lt "$MAX" ]; do
  sleep 0.5
  TOTAL=$(wc -l <"$LOGF")
  [ "$TOTAL" -le "$SEEN" ] && continue
  while IFS= read -r line; do
    case "$line" in
      *"HOOK fold-state ok "*-outer*) WANT=$OUTER; MODE="" ;;
      *"HOOK fold-state ok "*-inner*) WANT=$INNER; MODE=$(echo "$line" | tr -d '\r' | sed 's/.*fold-state ok //') ;;
      *) continue ;;
    esac
    [ "$WANT" = "$CUR" ] && continue
    adb -s $S shell wm size $WANT </dev/null
    CUR=$WANT
    echo "$(date +%T) size=$CUR"
    if [ -n "$MODE" ]; then
      sleep 1
      adb -s $S shell am start -n "$ACT" --es cmd fold-state --es mode "$MODE" </dev/null >/dev/null
      echo "$(date +%T) hook sent again: $MODE"
    fi
  done < <(sed -n "$((SEEN + 1)),${TOTAL}p" "$LOGF")
  SEEN=$TOTAL
done
