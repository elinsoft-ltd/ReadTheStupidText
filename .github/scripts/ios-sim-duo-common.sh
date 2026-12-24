# Slice 444 (B2): what the iPhone Duo simulator scripts share (sourced by ios-sim-duo-unfold.sh, ios-sim-duo-orientation.sh and ios-sim-steady.sh; not run on its own).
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

# device_state <udid>: Booted, Shutdown, Booting ... as simctl lists it; "unknown" when simctl gives no answer in 20 s or does not know the device.
device_state() {
  local state
  state="$(limited 20 xcrun simctl list devices 2> /dev/null < /dev/null | grep -F "($1)" | sed 's/^.*(\([A-Za-z ]*\))[^(]*$/\1/' | head -n 1)"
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
