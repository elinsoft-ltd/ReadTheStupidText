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

# Slice 480 (third failed run): jobs that are not registered as activities still load the host (another session's MSBuild, an Android emulator's qemu, a busy node). A recording also waits for those to go quiet.
$script:ForeignNames = @('MSBuild', 'qemu-system-x86_64', 'qemu-system-aarch64', 'node')
$script:ForeignBusyCpuSeconds = 0.5   # a candidate counts only when it used more CPU than this over the sample (an idle node server or a resting emulator does not block a recording)
$script:ForeignSampleSeconds = 2
# Pure. True when the same process (same start time) used more than the busy limit of CPU between two samples; a reused PID (another process started in the 2 s sample) is never counted.
function Test-ForeignBusy([double]$CpuBefore, [datetime]$StartBefore, [double]$CpuNow, [datetime]$StartNow) {
    if ($StartNow -ne $StartBefore) { return $false }
    return ($CpuNow - $CpuBefore) -gt $script:ForeignBusyCpuSeconds
}
# Slice 480 item 2g: other sessions' watchers keep a core busy for as long as their session runs, so a recording that waited for them would never start. Only these scripts are let through.
$script:SessionWatcherScripts = @('watch-agents.mjs', 'usage-tick.mjs')
# Pure. True when a node command line runs one of those as its script, the first argument after node. A node option before the script, or a watcher named in any other argument, is not a match.
function Test-SessionWatcher([string]$CommandLine) {
    if ($CommandLine -notmatch '^\s*(?:"[^"]*"|[^\s"]+)\s+(?:"(?<script>[^"]*)"|(?<script>[^\s"]+))(?:\s|$)') { return $false }
    return $script:SessionWatcherScripts -contains ($Matches['script'] -split '[\\/]')[-1]
}
# True when a busy candidate holds a recording off. $ReadCommandLine is called for a node only; a command line that can't be read (it throws or is empty) counts as busy.
function Test-ForeignCounted([string]$Name, [scriptblock]$ReadCommandLine) {
    if ($Name -ne 'node') { return $true }
    try { return -not (Test-SessionWatcher (& $ReadCommandLine)) } catch { return $true }   # no-fallback: an unreadable command line counts as busy, the safe side for a recording
}
function Get-ProcessCommandLine([int]$Id) { return (Get-CimInstance Win32_Process -Filter "ProcessId=$Id" -Property CommandLine -OperationTimeoutSec 10 -ErrorAction Stop).CommandLine }
# Returns the names of unregistered candidate processes busy right now; replaced by tests through $script:ForeignProcessProbe.
function Get-BusyForeignProcess {
    if ($script:ForeignProcessProbe) { return @(& $script:ForeignProcessProbe) }
    $before = @{}
    foreach ($p in @(Get-Process -ErrorAction SilentlyContinue | Where-Object { $script:ForeignNames -contains $_.ProcessName -and $_.Id -ne $PID })) { try { $before[$p.Id] = [pscustomobject]@{ Name = $p.ProcessName; Cpu = $p.TotalProcessorTime.TotalSeconds; Start = $p.StartTime } } catch { $null = $_ } }   # no-fallback: a process that exited or denies its times is not a candidate
    if ($before.Count -eq 0) { return @() }
    Start-Sleep -Seconds $script:ForeignSampleSeconds
    $busy = @()
    foreach ($id in $before.Keys) {
        $now = Get-Process -Id $id -ErrorAction SilentlyContinue
        try { if ($now -and (Test-ForeignBusy $before[$id].Cpu $before[$id].Start $now.TotalProcessorTime.TotalSeconds $now.StartTime) -and (Test-ForeignCounted $before[$id].Name { Get-ProcessCommandLine $id })) { $busy += $before[$id].Name } } catch { $null = $_ }   # no-fallback: a process that exited after the sleep is not busy
    }
    return @($busy | Sort-Object -Unique)
}

# Waits (until $Deadline) for the foreign jobs to be gone; throws naming them at the deadline.
function Wait-ForeignLoadGone([datetime]$Deadline, [int]$PauseSeconds = 15) {
    while ($true) {
        $busy = @(Get-BusyForeignProcess)
        if ($busy.Count -eq 0) { return }
        if ((Get-Date) -gt $Deadline) { throw "Not recording: $($busy -join ', ') (not registered with the activity lock) were still busy at the deadline; a recording on a loaded host comes out choppy. Stop them or record later." }
        Write-Host "RECORDING LOCK: waiting for $($busy -join ', ') to go quiet (not registered with the activity lock)..."
        Start-Sleep -Seconds $PauseSeconds
    }
}

# Takes the lock and waits for the machine to go quiet. Take it BEFORE this job's own Start-Activity: a job registered in this process is not waited for, but a second
# recording that waits on the lock while holding an activity would be waited on by the first, and neither would start.
function Enter-RecordingLock([int]$WaitMinutes = 60) {   # $WaitMinutes is one deadline for the lock and for the busy jobs together
    Write-Host 'RECORDING LOCK: waiting for a quiet machine (no builds, emulator flows or VM runs); new ones wait until this recording ends.'
    $deadline = (Get-Date).AddMinutes($WaitMinutes)
    $lock = Enter-QuietMachine $WaitMinutes
    try { Wait-ForeignLoadGone $deadline }
    catch { Exit-RecordingLock $lock; throw }
    Write-Host 'RECORDING LOCK: held, the machine is quiet.'
    return $lock
}

function Exit-RecordingLock($Lock) {
    # Never throws: a release failure must not replace the error of the run that is ending (the early-failure paths call this inside a catch).
    if (-not $Lock) { return }
    try { Exit-QuietMachine $Lock; Write-Host 'RECORDING LOCK: released.' }
    catch { Write-Warning "Exit-RecordingLock failed: $($_.Exception.Message)" }
}
