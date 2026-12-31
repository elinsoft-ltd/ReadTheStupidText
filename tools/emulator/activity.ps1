# Shared "who is using the machine" helpers (Slice 180). Dot-sourced, not run.
# Every long device job (a build, a flows run, a VM run) registers an activity file for its lifetime; a timing run that needs a
# quiet machine (tools/phone/audio-timing.ps1) takes the quiet lock and waits for those jobs to end. While the lock is held, new
# jobs wait at their start instead of running, so a measurement never shares the CPU with a build.
$script:ToolsRepoRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$script:QuietMutexName = 'Global\RTST_QuietMachine'
$script:ActivityPollMs = 1000
$script:UnreadableActivitySeconds = 30
. (Join-Path $PSScriptRoot '..\pc-lock-check.ps1')
# Slice 713: the kinds that wait while another session has the PC lock. A build is not one: the PC lock lets builds go on, and the quiet lock still holds them off.
$script:PcLockHeavyKinds = @('vm-*', 'flows-*')

# The folder that holds every worktree of this repo (shared state and caches live there, not in any one worktree).
function Get-WorktreesRoot {
    $parent = Split-Path $script:ToolsRepoRoot -Parent
    if ((Split-Path $parent -Leaf) -like '*-worktrees') { return $parent }
    return Join-Path $parent ((Split-Path $script:ToolsRepoRoot -Leaf) + '-worktrees')
}
$script:ActivityDir = Join-Path (Get-WorktreesRoot) '.activity'

function Test-QuietHeld {
    $mutex = New-Object System.Threading.Mutex($false, $script:QuietMutexName)
    try {
        try { $got = $mutex.WaitOne(0) } catch [System.Threading.AbandonedMutexException] { $got = $true }
        if ($got) { $mutex.ReleaseMutex() }
        return (-not $got)
    } finally { $mutex.Dispose() }
}

# The registered job's process still runs: same pid and, when recorded, the same start time (a reused pid is a different process).
function Test-ActivityProcessAlive($Info) {
    if (-not $Info.pid) { return $false }
    $proc = Get-Process -Id $Info.pid -ErrorAction SilentlyContinue
    if (-not $proc) { return $false }
    if (-not $Info.procStart) { return $true }
    try { return ($proc.StartTime.ToFileTimeUtc() -eq [int64]$Info.procStart) } catch { return $true }
}

# Reads one activity file; $null when it cannot be read (still being written, or corrupt).
function Read-ActivityFile([string]$Path) {
    try { return (Get-Content $Path -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop) } catch { return $null }
}

# Live jobs only: an activity file whose process is gone (a crash) is deleted. An unreadable file counts as a live job (it is probably
# being written right now) until it is older than $script:UnreadableActivitySeconds, then it is deleted as corrupt.
# -ReadOnly lists the same jobs and deletes nothing (stop-idle.ps1 -DryRun changes nothing).
function Get-LiveActivities([switch]$ReadOnly) {
    if (-not (Test-Path $script:ActivityDir)) { return @() }
    $live = foreach ($file in Get-ChildItem $script:ActivityDir -Filter '*.json' -ErrorAction SilentlyContinue) {
        $info = Read-ActivityFile $file.FullName
        $dead = $false
        if (-not $info) {
            if (((Get-Date) - $file.LastWriteTime).TotalSeconds -gt $script:UnreadableActivitySeconds) { $dead = $true }
            else { [pscustomobject]@{ pid = 0; kind = 'starting' } }
        }
        elseif (Test-ActivityProcessAlive $info) { $info }
        else { $dead = $true }
        if ($dead -and -not $ReadOnly) { Remove-Item $file.FullName -Force -ErrorAction SilentlyContinue }
    }
    return @($live)
}

# Writes the activity file in one step (temp name, then rename), so a reader never sees half of it.
function Write-ActivityFile([string]$Kind) {
    $null = New-Item -ItemType Directory -Force $script:ActivityDir
    $path = Join-Path $script:ActivityDir ("{0}-{1}-{2}.json" -f $Kind, $PID, [guid]::NewGuid().ToString('N').Substring(0, 8))
    $start = (Get-Process -Id $PID).StartTime.ToFileTimeUtc()  # a number: ConvertFrom-Json would turn a date string into a DateTime
    @{ pid = $PID; procStart = $start; kind = $Kind; started = (Get-Date).ToString('o') } | ConvertTo-Json | Set-Content "$path.tmp"
    Move-Item "$path.tmp" $path -Force
    return $path
}

# Measured limit (2026-10-28, i9-11950H, 32 GB): two emulators running flows plus the VM is too much (VM 0/3, one emulator flow failed);
# one emulator + the VM, or two emulators without the VM, are fine. Slice 207: the default is now one emulator running flows (plus the VM).
# Returns why a new job of $Kind must wait now, or $null.
function Get-ConcurrencyConflict([string]$Kind) {
    $live = @(Get-LiveActivities | Where-Object { $_.pid -ne $PID })
    $flows = @($live | Where-Object { $_.kind -like 'flows-*' })
    $vm = @($live | Where-Object { $_.kind -like 'vm-*' })
    if ($Kind -like 'vm-*' -and $flows.Count -ge 2) { return "two emulators are running flows ($(($flows | ForEach-Object { $_.kind }) -join ', ')); with the VM that is too much for this PC" }
    # Slice 207: two emulators running flows at once overloaded the PC again, so one emulator runs flows at a time unless RTST_ALLOW_TWO_EMULATORS=1.
    if ($Kind -like 'flows-*' -and $flows.Count -ge 1 -and $env:RTST_ALLOW_TWO_EMULATORS -ne '1') { return "another emulator is running flows ($(($flows | ForEach-Object { $_.kind }) -join ', ')); one emulator runs flows at a time (RTST_ALLOW_TWO_EMULATORS=1 allows two)" }
    if ($Kind -like 'flows-*' -and $vm.Count -gt 0 -and $flows.Count -ge 1) { return "the VM and another emulator's flows are running ($(($vm + $flows | ForEach-Object { $_.kind }) -join ', ')); a second emulator would overload this PC" }
    return $null
}

# Slice 612i: why a flows job of $Kind must not wait for another emulator's flows, or $null. Waiting there ended in a 440 s timeout.
# Only the case RTST_ALLOW_TWO_EMULATORS=1 would allow: another instance's flows live, the variable not '1', no VM live. The text must not start with "Not starting " (Start-FlowsActivity retries those).
function Get-OtherInstanceRefusal([string]$Kind) {
    if ($Kind -notlike 'flows-*' -or $env:RTST_ALLOW_TWO_EMULATORS -eq '1') { return $null }
    $mine = if ($Kind -match '-i([^-]+)$') { $Matches[1] } else { return $null }
    $live = @(Get-LiveActivities | Where-Object { $_.pid -ne $PID })
    $others = @($live | Where-Object { $_.kind -like 'flows-*' -and $_.kind -match '-i([^-]+)$' -and $Matches[1] -ne $mine })
    if ($others.Count -eq 0 -or @($live | Where-Object { $_.kind -like 'vm-*' }).Count -gt 0) { return $null }
    return "Refusing to start ${Kind}: another emulator instance is running flows ($(($others | ForEach-Object { $_.kind }) -join ', ')). Set RTST_ALLOW_TWO_EMULATORS=1 to run two emulators, or wait for it to end."
}

function Assert-NoOtherInstanceFlows([string]$Kind) {
    $refusal = Get-OtherInstanceRefusal $Kind
    if ($refusal) { throw $refusal }
}

# Runs a build at BelowNormal priority so flows and the VM keep the CPU; child processes (dotnet, msbuild) inherit it.
# Returns the previous priority for Restore-ProcessPriority.
function Set-BuildPriority {
    $proc = Get-Process -Id $PID
    $previous = $proc.PriorityClass
    try { $proc.PriorityClass = [Diagnostics.ProcessPriorityClass]::BelowNormal } catch { Write-Host "Could not lower the build priority: $($_.Exception.Message)" }
    return $previous
}

function Restore-ProcessPriority($Previous) {
    if ($null -eq $Previous) { return }
    try { (Get-Process -Id $PID).PriorityClass = $Previous } catch { }
}

# Why a job of $Kind waits for the PC lock, or $null: a light kind, a caller already inside, or no lock in the way.
function Get-PcLockConflict([string]$Kind) {
    if (@($script:PcLockHeavyKinds | Where-Object { $Kind -like $_ }).Count -eq 0 -or (Test-PcLockInside)) { return $null }
    return Get-PcLockHold
}

# Registers a job; waits first while a quiet-machine run or another session's PC lock is on, or the concurrency limit would be broken (and says why).
# Checking and registering happen under one mutex, so two jobs starting together never both slip past the limit.
# Pass the returned path to Stop-Activity in a finally.
function Start-Activity([string]$Kind, [int]$WaitMinutes = 90) {
    $deadline = (Get-Date).AddMinutes($WaitMinutes)
    $admit = New-Object System.Threading.Mutex($false, 'Global\RTST_ActivityAdmit')
    try {
        while ($true) {
            Assert-NoOtherInstanceFlows $Kind
            $why = if (Test-QuietHeld) { 'a quiet-machine run (a recording or a timing run) is in progress' } else { Get-PcLockConflict $Kind }
            if (-not $why) {
                try { $got = $admit.WaitOne([TimeSpan]::FromSeconds(30)) } catch [System.Threading.AbandonedMutexException] { $got = $true }
                if (-not $got) { $why = 'another job is registering' }
                if ($got) {
                    try {
                        Assert-NoOtherInstanceFlows $Kind   # again under the mutex: the other job may have registered while this one waited
                        $why = Get-ConcurrencyConflict $Kind
                        if (-not $why) {
                            # Register first, then look at the lock again: a timing run that took the lock in between sees this file or this job backs out.
                            $path = Write-ActivityFile $Kind
                            if (-not (Test-QuietHeld)) { Add-PcLockInside (Split-Path $path -Leaf); return $path }
                            Remove-Item $path -Force -ErrorAction SilentlyContinue
                            $why = 'a quiet-machine run (a recording or a timing run) is in progress'
                        }
                    } finally { $admit.ReleaseMutex() }
                }
            }
            if ((Get-Date) -gt $deadline) { throw "Not starting ${Kind}: still waiting after $WaitMinutes minutes because $why." }
            Write-Host "Waiting before starting ${Kind}: $why..."
            if ($global:RtstRunBudget) { Start-BudgetSleep 15 "waiting to start $Kind" } else { Start-Sleep -Seconds 15 }
        }
    } finally { $admit.Dispose() }
}

function Stop-Activity([string]$Path) {
    if ($Path) { Remove-Item $Path -Force -ErrorAction SilentlyContinue; Remove-PcLockInside (Split-Path $Path -Leaf) }
}

# Takes the PC lock (no heavy work starts anywhere on this PC) and the quiet lock (no build of this repo starts either), then waits until the jobs that were
# already running end (both emulators' flows, the VM, builds). Returns the mutex for Exit-QuietMachine, with the PC lock's handle on it.
function Enter-QuietMachine([int]$WaitMinutes = 60) {
    $deadline = (Get-Date).AddMinutes($WaitMinutes)   # one deadline for the PC lock, the mutex wait and the wait for busy jobs together
    $pcLock = Request-PcLock 'a recording or a timing run' $deadline
    try { return (Enter-QuietMutex $deadline $WaitMinutes | Add-Member -NotePropertyName PcLock -NotePropertyValue $pcLock -PassThru) }
    catch { Release-PcLock $pcLock; throw }
}

function Enter-QuietMutex([datetime]$Deadline, [int]$WaitMinutes) {
    $mutex = New-Object System.Threading.Mutex($false, $script:QuietMutexName)
    $left = [TimeSpan]::FromTicks([math]::Max([long]0, ($Deadline - (Get-Date)).Ticks))
    try { $got = $mutex.WaitOne($left) } catch [System.Threading.AbandonedMutexException] { $got = $true }
    if (-not $got) { throw "Another quiet-machine run (a recording or a timing run) held the machine for over $WaitMinutes minutes." }
    try {
        while (@(Get-LiveActivities | Where-Object { $_.pid -ne $PID }).Count -gt 0) {
            if ((Get-Date) -gt $Deadline) { throw "Builds or device runs were still busy after $WaitMinutes minutes." }
            $busy = (Get-LiveActivities | ForEach-Object { $_.kind }) -join ', '
            Write-Host "Waiting for the machine to go quiet (busy: $busy)..."
            Start-Sleep -Seconds 15
        }
    } catch { $mutex.ReleaseMutex(); throw }
    return $mutex
}

function Exit-QuietMachine($Mutex) {
    if (-not $Mutex) { return }
    try { $Mutex.ReleaseMutex() } finally { Release-PcLock $Mutex.PcLock }
}
