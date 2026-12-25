# Slice 444 (B2): what the iPhone Duo simulator scripts share (sourced by ios-sim-duo-unfold.sh, ios-sim-duo-orientation.sh, ios-sim-duo-shot.sh, ios-sim-duo-inner-shots.sh and ios-sim-steady.sh; not run on its own).
# macOS bash 3.2: no associative arrays, no mapfile, no `timeout` command.

# limited <seconds> <command...>: runs a program (never a shell function) in its own process group with a time limit; exit code 124 on the limit, else the program's own.
# On the limit the group gets TERM, then KILL after LIMITED_GRACE_SECONDS (default 2). A TERM to this helper itself (from an outer `limited`) stops its group at once, before the outer KILL comes.
limited() {
  perl -e 'my $t = shift; my $grace = $ENV{LIMITED_GRACE_SECONDS} || 2; my $pid = fork(); if (!$pid) { setpgrp(0, 0); exec @ARGV; exit 127; } my $stop = sub { my ($code, $wait) = @_; kill "TERM", -$pid, $pid; select(undef, undef, undef, $wait); kill "KILL", -$pid, $pid; waitpid($pid, 0); exit $code; }; $SIG{ALRM} = sub { $stop->(124, $grace) }; $SIG{TERM} = sub { $stop->(143, 0.5) }; alarm $t; waitpid($pid, 0); exit(($? & 127) ? 128 + ($? & 127) : ($? >> 8));' "$@"
}

# Prints a file behind "| ", so no output line can be read as a workflow command.
quoted() {
  LC_ALL=C sed 's/^/| /' "$1" | head -n 40
}

# device_state <udid> [seconds]: Booted, Shutdown, Booting ... as simctl lists it; "unknown" when simctl gives no answer in that time (default 20 s) or does not know the device.
device_state() {
  local state
  state="$(limited "${2:-20}" xcrun simctl list devices 2> /dev/null < /dev/null | grep -F "($1)" | sed 's/^.*(\([A-Za-z ]*\))[^(]*$/\1/' | head -n 1)"
  echo "${state:-unknown}"
}

# boot_again <udid> <seconds>: boots a device that is no longer up and waits for the end of the boot; its data stays. Fails when it is not up in time.
boot_again() {
  local rc=0
  limited 30 xcrun simctl shutdown "$1" > /dev/null 2>&1 < /dev/null || true
  # `bootstatus -b` boots a device that is shut down, so its answer is the one that counts.
  limited 60 xcrun simctl boot "$1" 2>&1 < /dev/null | LC_ALL=C sed 's/^/| /' || true
  limited "$2" xcrun simctl bootstatus "$1" -b 2>&1 < /dev/null | LC_ALL=C sed 's/^/| /' | tail -n 5
  rc="${PIPESTATUS[0]}"
  echo "booted again: bootstatus ended with exit code $rc, the device is $(device_state "$1")"
  [ "$rc" = "0" ]
}

# --- pictures of the inner display ----------------------------------------------------------------------------------------------

INNER_DISPLAY="LCD-1"
# A black LCD-1 is a PNG of 106123 bytes (runs 51595518591 and 51678396453). The plainest store screen (3, the record page) was 254769 bytes on the outer display, which has half the pixels, so
# a shot counts as blank only under this; the unfold uses a higher limit, because it looks at the home screen (over 3 MB).
MIN_SHOT_BYTES=150000

file_bytes() {
  if [ -s "$1" ]; then wc -c < "$1" | tr -d ' '; else echo 0; fi
}

# The raw pixels as "W x H"; "?" for a side sips does not give.
pixel_size() {
  limited 10 sips -g pixelWidth -g pixelHeight "$1" 2>/dev/null < /dev/null | awk '/pixelWidth/ { w = $2 } /pixelHeight/ { h = $2 } END { print (w ? w : "?") " x " (h ? h : "?") }'
}

# inner_picture <udid> <file>: simctl's picture of the inner display (Maestro's takeScreenshot gives the closed outer one, run 51678396453). Up to 3 tries of 60 s each: simctl is slow under load.
# Fails when there is no picture or only a blank one; the last blank one stays in <file>, half a file never does.
inner_picture() {
  local try rc bytes log="$2.log"
  for try in 1 2 3; do
    rc=0
    rm -f "$2"
    limited 60 xcrun simctl io "$1" screenshot "--display=$INNER_DISPLAY" "$2" > "$log" 2>&1 < /dev/null || rc=$?
    bytes="$(file_bytes "$2")"
    if [ "$rc" != "0" ] || [ "$bytes" = "0" ]; then
      echo "$INNER_DISPLAY: no picture in try $try of 3 (exit code $rc; 124 is the limit of 60 s)"
      quoted "$log"
      rm -f "$2"
    elif [ "$bytes" -lt "$MIN_SHOT_BYTES" ]; then
      echo "$INNER_DISPLAY: a blank picture in try $try of 3: $bytes bytes (under $MIN_SHOT_BYTES)"
    else
      rm -f "$log"
      return 0
    fi
    if [ "$try" -lt 3 ]; then sleep 3; fi
  done
  rm -f "$log"
  return 1
}

# --- Maestro's driver -----------------------------------------------------------------------------------------------------------

# Maestro's own words when its driver on the phone is gone (run 51678396453); it then hangs until its time limit, so the exit code (124) says nothing.
LOST_DRIVER_WORDS='Device became unreachable|XCUITestServerError\$Unreachable|Connection refused'

# driver_was_lost <file with Maestro's output>
driver_was_lost() {
  grep -qE "$LOST_DRIVER_WORDS" "$1" 2> /dev/null
}

# stop_driver <udid>: ends the xcodebuild a stopped or broken Maestro run leaves behind for this device, so the next run starts its own.
stop_driver() {
  pkill -f "xcodebuild.*$1" || true
  sleep 2
}
