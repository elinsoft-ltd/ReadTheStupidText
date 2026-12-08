# Slice 480: the recording lock. Dot-sourced, not run.
# Every video recording (VM footage such as dino-store-shots, emulator or phone screen recordings, any promo footage captured on this PC) runs alone on the machine:
# a recording takes the machine-wide quiet lock (Slice 180, tools/emulator/activity.ps1), waits until no build, flows run or VM run is registered, and holds every
# new build, flows run and VM run off (Start-Activity waits on the lock) until the recording ends. A busy host made the first trailer's clips freeze and jump.
# Usage: $lock = Enter-RecordingLock ... try { <record> } finally { Exit-RecordingLock $lock }
. (Join-Path $PSScriptRoot 'emulator\activity.ps1')

# The desktop-test checks that record footage; a run of any of them takes the lock.
$script:RecordingChecks = @('dino-store-shots')

function Test-RecordingRun([string[]]$Checks) {
    foreach ($check in @($Checks)) { if ($script:RecordingChecks -contains $check) { return $true } }
    return $false
}

# Takes the lock and waits for the machine to go quiet. Take it BEFORE this job's own Start-Activity: a job registered in this process is not waited for, but a second
# recording that waits on the lock while holding an activity would be waited on by the first, and neither would start.
function Enter-RecordingLock([int]$WaitMinutes = 60) {   # $WaitMinutes is one deadline for the lock and for the busy jobs together
    Write-Host 'RECORDING LOCK: waiting for a quiet machine (no builds, emulator flows or VM runs); new ones wait until this recording ends.'
    $lock = Enter-QuietMachine $WaitMinutes
    Write-Host 'RECORDING LOCK: held, the machine is quiet.'
    return $lock
}

function Exit-RecordingLock($Lock) {
    # Never throws: a release failure must not replace the error of the run that is ending (the early-failure paths call this inside a catch).
    if (-not $Lock) { return }
    try { Exit-QuietMachine $Lock; Write-Host 'RECORDING LOCK: released.' }
    catch { Write-Warning "Exit-RecordingLock failed: $($_.Exception.Message)" }
}
