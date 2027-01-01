# The hard time budget of one run-flows.ps1 call (-Budget; ClaudeSkills Slice 111 item 10). Dot-sourced, not run. The deadline itself is the phone runner's (tools/phone/deadline.ps1).
# Two halves: budget-watchdog.ps1, a process of its own, ends the run's child processes at the deadline, so a wait on a child (Maestro, a build, adb) returns at once; the
# checks here (Assert-RunBudget) then throw, and end the waits that have no child. The finally blocks of the run do their cleanup, and run-flows.ps1 exits 9 with a summary.
# Code that other callers share asks `if ($global:RtstRunBudget)` first: it is only set inside a run with a budget, so without one nothing changes.
. (Join-Path $PSScriptRoot '..\phone\deadline.ps1')

$script:ExitBudgetEnded = 9
$script:BudgetPausedText = 'paused'
$script:BudgetGraceSeconds = 20   # what the cleanup starts after the deadline (short adb calls) may take this long
$script:RunBudgetOver = $false
# Never ended, with everything below them: the emulator (start-warm.ps1 makes it a child of the run) and a second run-flows.ps1, which has the same deadline and its own watchdog.
$script:BudgetKeptTree = '^(emulator|qemu)'
$script:BudgetKeptRun = 'run-flows\.ps1'
$script:BudgetKeptConsole = '^(conhost|openconsole)'   # ends by itself with its console program; the run's own must stay
$script:AdbServerPattern = 'fork-server|nodaemon'      # one adb server serves every session on this PC

# ---- which processes may be ended

function Test-BudgetKept($Process, [int[]]$SkipIds) {
    if ($SkipIds -contains $Process.ProcessId -or $Process.Name -match $script:BudgetKeptTree -or $Process.Name -match $script:BudgetKeptConsole) { return $true }
    if ($Process.Name -like 'adb*' -and (-not $Process.CommandLine -or $Process.CommandLine -match $script:AdbServerPattern)) { return $true }
    return [bool]("$($Process.CommandLine)" -match $script:BudgetKeptRun)
}

# Pure: the descendants of $RootId to end now, parents first. $Processes are Win32_Process rows. A child is only a child when it is younger than its parent (Windows reuses
# ids), and a child of the root only when it started during the run. A young adb call may be a cleanup in progress, and so is anything started after the deadline: those get a grace time.
function Get-BudgetTargets([object[]]$Processes, [int]$RootId, [datetime]$RunStart, [datetime]$Deadline, [datetime]$Now, [int[]]$SkipIds) {
    $children = $Processes | Group-Object ParentProcessId -AsHashTable -AsString
    $queue = New-Object System.Collections.Queue
    $queue.Enqueue([pscustomobject]@{ ProcessId = $RootId; CreationDate = $RunStart })
    $seen = @{ "$RootId" = $true }
    while ($queue.Count -gt 0) {
        $parent = $queue.Dequeue()
        foreach ($child in @($children["$($parent.ProcessId)"] | Where-Object { $_ })) {
            if ($seen["$($child.ProcessId)"] -or $child.CreationDate -lt $parent.CreationDate -or (Test-BudgetKept $child $SkipIds)) { continue }
            $seen["$($child.ProcessId)"] = $true
            $queue.Enqueue($child)
            $young = ($Now - $child.CreationDate).TotalSeconds -lt $script:BudgetGraceSeconds
            if ($young -and ($child.Name -like 'adb*' -or $child.CreationDate -ge $Deadline)) { continue }
            $child
        }
    }
}

# ---- the time left

# The run's end: its own budget from its start, or a parent's earlier deadline; $null = no limit.
function Resolve-RunDeadline([double]$Minutes, [datetime]$RunStart, $Inherited) {
    if ($Minutes -le 0) { return $Inherited }
    $own = $RunStart.AddMinutes($Minutes)
    if ($Inherited -and $Inherited -lt $own) { return $Inherited }
    return $own
}

# The next five also run inside start-warm.ps1, install-debug.ps1 and lint-flows.ps1 (called with &), where $script: names those scripts and not this file: they read only the global.

# The deadline the checks go by: $null without a budget, while it is paused for a build, and once the run cleans up.
function Get-RunBudgetDeadline {
    if (-not $global:RtstRunBudget -or $global:RtstRunBudget.CleaningUp) { return $null }
    return $global:RtstRunBudget.Deadline
}

function Limit-MinutesToRunBudget([double]$Minutes) {
    $deadline = Get-RunBudgetDeadline
    if (-not $deadline) { return $Minutes }
    return [math]::Max(0.0, [math]::Min($Minutes, ($deadline - (Get-Date)).TotalMinutes))   # 0.0: with an int 0 PowerShell takes Max(int,int) and a wait under 30 s becomes 0
}

function Assert-RunBudget([string]$What) {
    $deadline = Get-RunBudgetDeadline
    if ($deadline -and (Get-Date) -ge $deadline) { throw ($global:RtstRunBudget.Message -f $What) }
}

# Start-Sleep for a wait loop: never sleeps past the end of the budget.
function Start-BudgetSleep([double]$Seconds, [string]$What) {
    Start-Sleep -Milliseconds ([int](1000 * 60 * (Limit-MinutesToRunBudget ($Seconds / 60))))
    Assert-RunBudget $What
}

# WaitOne on a mutex for at most $Seconds, or the time left; $false when it was not given.
function Wait-BudgetMutex($Mutex, [double]$Seconds, [string]$What) {
    $got = $Mutex.WaitOne([TimeSpan]::FromMinutes((Limit-MinutesToRunBudget ($Seconds / 60))))
    if (-not $got) { Assert-RunBudget $What }
    return $got
}

# $true when an error (or the end of the run) came from the budget: past the deadline any error does, because the watchdog may have ended the child that failed.
function Test-RunBudgetOver([string]$Message) {
    return [bool]($script:RunBudgetOver -or $Message.StartsWith($script:BudgetExceededPrefix) -or ($global:RtstRunBudget -and (Test-PastDeadline $global:RtstRunBudget.Deadline (Get-Date))))
}

# ---- starting, pausing and stopping it

function Write-BudgetState([string]$Path, $Deadline) {
    [IO.File]::WriteAllText($Path, $(if ($Deadline) { ConvertTo-DeadlineText $Deadline } else { $script:BudgetPausedText }))
}

# Not Start-Process: its child would hold the caller's output pipe open (tools/detached-process.ps1).
function Start-BudgetWatchdog([datetime]$RunStart, [string]$StateFile) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = (Get-Process -Id $PID).Path
    $psi.Arguments = "-NoProfile -File `"$(Join-Path $PSScriptRoot 'budget-watchdog.ps1')`" -RunId $PID -RunStart `"$(ConvertTo-DeadlineText $RunStart)`" -StateFile `"$StateFile`""
    $psi.UseShellExecute = $true
    $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
    return [System.Diagnostics.Process]::Start($psi)
}

# Returns the budget for Stop-RunBudget, or $null when there is no limit or this process already runs under one (`-App auto` calls run-flows.ps1 in its own process).
function Start-RunBudget([double]$Minutes, [datetime]$RunStart, [string]$StateDir) {
    if ($global:RtstRunBudget) { return $null }
    $inherited = Get-ActiveDeadline
    $deadline = Resolve-RunDeadline $Minutes $RunStart $inherited
    if (-not $deadline) { return $null }
    $null = New-Item -ItemType Directory -Force $StateDir
    $stateFile = Join-Path $StateDir ("run-budget-$PID-" + [guid]::NewGuid().ToString('N').Substring(0, 8) + '.txt')
    Write-BudgetState $stateFile $deadline
    $budget = [pscustomobject]@{
        StateFile = $stateFile; Watchdog = (Start-BudgetWatchdog $RunStart $stateFile); CleaningUp = $false; Paused = $null
        Deadline = $deadline; Message = (New-BudgetExceededMessage '{0}')
        Movable = ($deadline -ne $inherited)   # the end set by a parent run stays where it is
        Inherited = $inherited   # and an end of our own never moves past it
        PriorVariable = (Get-Variable -Name $script:DeadlineVariable -Scope Global -ErrorAction SilentlyContinue | ForEach-Object { $_.Value })
        PriorText = [Environment]::GetEnvironmentVariable($script:DeadlineEnvVariable)
    }
    $global:RtstRunBudget = $budget
    Set-CheckDeadline $deadline   # also in the environment, for the runs this one starts
    Write-Host ("BUDGET: this run ends at {0:HH:mm:ss} at the latest." -f $deadline)
    return $budget
}

# Build time does not count (as in tools/phone/run-checks.ps1): the clock stops before the build, and the end moves by the build's length after it.
function Suspend-RunBudget {
    $budget = $global:RtstRunBudget
    if (-not $budget -or -not $budget.Movable -or $budget.Paused) { return }
    $budget.Paused = $budget.Deadline
    $budget.Deadline = $null
    Write-BudgetState $budget.StateFile $null
    Set-CheckDeadline $null
}

function Resume-RunBudget([TimeSpan]$BuildTime) {
    $budget = $global:RtstRunBudget
    if (-not $budget -or -not $budget.Paused) { return }
    $deadline = $budget.Paused.Add($BuildTime)
    if ($budget.Inherited -and $budget.Inherited -lt $deadline) { $deadline = $budget.Inherited }
    $budget.Paused = $null
    $budget.Deadline = $deadline
    Set-CheckDeadline $deadline
    Write-BudgetState $budget.StateFile $deadline
    Write-Host ("BUDGET: the build and its wait for the build locks took {0:n0} s, which does not count; this run now ends at {1:HH:mm:ss} at the latest." -f $BuildTime.TotalSeconds, $deadline)
}

# From here on the checks no longer throw, so the cleanup runs to its end (the watchdog still ends a cleanup call that hangs).
function Set-RunBudgetCleaningUp([bool]$On) {
    if ($global:RtstRunBudget) { $global:RtstRunBudget.CleaningUp = $On }
}

function Stop-RunBudget($Budget) {
    if (-not $Budget) { return }
    $script:RunBudgetOver = Test-RunBudgetOver ''
    $global:RtstRunBudget = $null
    Stop-Process -InputObject $Budget.Watchdog -Force -ErrorAction SilentlyContinue
    $null = $Budget.Watchdog.WaitForExit(5000)
    if (Test-Path $Budget.StateFile) { Get-Content "$($Budget.StateFile).log" -ErrorAction SilentlyContinue | ForEach-Object { Write-Host $_ } }
    Remove-Item $Budget.StateFile, "$($Budget.StateFile).log" -Force -ErrorAction SilentlyContinue
    Set-CheckDeadline $Budget.PriorVariable
    [Environment]::SetEnvironmentVariable($script:DeadlineEnvVariable, $Budget.PriorText)
}

# ---- reporting

# Pure: the lines of a cut run. $Results are the flows that ended, $Current the one that was running; every other name never started. None of these is a pass.
function Format-BudgetSummary([string]$App, [string[]]$Names, [object[]]$Results, [string]$Current, [double]$Seconds) {
    $ended = @($Results | Where-Object { $_ })
    $open = @($Names | Where-Object { $_ -and @($ended | ForEach-Object { $_.Name }) -notcontains $_ })
    $cut = @($open | Where-Object { $_ -eq $Current })
    $never = @($open | Where-Object { $_ -ne $Current })
    foreach ($name in $cut) { "TIMEOUT $name (budget)" }
    foreach ($name in $never) { "NOTRUN $name (budget)" }
    $failed = @($ended | Where-Object { $_.Problem }).Count
    $skipped = @($ended | Where-Object { -not $_.Problem -and $_.NotRun }).Count
    $skippedText = if ($skipped -gt 0) { ", $skipped skipped" } else { '' }
    '{0}: {1} passed, {2} failed{3}, {4} timed out (budget), {5} not run (budget) in {6:n1} s.' -f $App, ($ended.Count - $failed - $skipped), $failed, $skippedText, $cut.Count, $never.Count, $Seconds
}

# Pure: the exit code of `-App auto` after one more app: a failed app (1) wins, then a run cut by its budget (9), then a cache miss (6).
function Join-AutoExitCode([int]$Worst, [int]$Code) {
    if ($Code -eq 0 -or $Worst -eq 1) { return $Worst }
    if ($Code -eq $script:ExitBudgetEnded) { return $Code }
    if ($Code -eq 6 -and $Worst -in 0, 6) { return $Code }
    return 1
}
