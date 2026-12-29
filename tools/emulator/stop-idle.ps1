<#
.SYNOPSIS
  Slice 760 item 11: stops an emulator that these tools started (start-warm.ps1) and that nothing uses, so a forgotten 6 GB emulator does not hold night slots or the Windows VM checks.
  It stops only when all of this holds: the state file says startedBy 'start-warm'; the recorded pid is alive with the recorded start time; that process (or its own child, qemu under emulator.exe) owns
  the emulator's port; no live emulator lease; no flows run registered; and the last-use stamp (Set-EmulatorLastUsed) is at least -MinIdleMinutes old (default 45). No stamp keeps it.
  It writes nothing until it decides to stop, so -DryRun only prints the verdict and changes nothing. The decision is Get-IdleEmulatorVerdict in tools/lease-common.ps1.
#>
param(
    [ValidateSet('1', '2', '3', 'tablet')][string]$Instance = '1',
    [double]$MinIdleMinutes = 45,
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')
Set-EmulatorInstance (Resolve-EmulatorInstance $Instance)

# The verdict from what is on disk and running now. Reads only: no stamp, marker or activity file is written or removed.
function Get-InstanceIdleVerdict {
    $state = Get-Content $script:StateFile -Raw | ConvertFrom-Json
    $proc = Get-Process -Id $state.pid -ErrorAction SilentlyContinue
    $match = Get-RecordedProcessMatch $state.procStart ([bool]$proc) (Get-ProcessStartStamp $proc)
    $owns = ($match -eq 'same') -and (Test-RecordedEmulator $state ([int](Get-EmulatorPortOwnerPid)))
    $leased = [bool](Read-Lease $script:Serial 0 'emulator')
    $flows = @(Get-LiveActivities -ReadOnly | Where-Object { "$($_.kind)" -like 'flows-*' }).Count -gt 0
    return Get-IdleEmulatorVerdict "$($state.startedBy)" $match $owns $leased $flows (Get-EmulatorIdleMinutes $script:Serial) $MinIdleMinutes
}

if (-not (Test-Path $script:StateFile)) { Write-Host 'keep-no-state: no emulator recorded by start-warm.ps1.'; exit 0 }
$verdict = Get-InstanceIdleVerdict
Write-Host "Emulator $($script:Serial): $verdict."
if ($verdict -ne 'stop' -or $DryRun) { exit 0 }
$mutex = Lock-Emulator 60 -Stopping   # a start, or a reuse by start-warm, cannot run between the second look and the stop
try {
    $again = if (Test-Path $script:StateFile) { Get-InstanceIdleVerdict } else { 'keep-no-state' }
    if ($again -eq 'stop') { & (Join-Path $PSScriptRoot 'stop.ps1') -Instance $Instance }
    else { Write-Host "Emulator $($script:Serial): $again (changed while waiting); not stopped." }
} finally {
    $mutex.ReleaseMutex()
}
