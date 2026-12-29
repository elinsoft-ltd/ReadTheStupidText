<#
.SYNOPSIS
  Ends the child processes of a run-flows.ps1 run once its time budget is over (ClaudeSkills Slice 111 item 10). Started by run-budget.ps1, not by hand.
.DESCRIPTION
  A process of its own, so it also works while the run itself waits for a child. The deadline is in -StateFile ('paused' while a build runs). It never ends the run, the emulator,
  the adb server, another run-flows.ps1 or anything the run did not start (Get-BudgetTargets), and goes away when the run does.
#>
param(
    [Parameter(Mandatory)][int]$RunId,
    [Parameter(Mandatory)][string]$RunStart,
    [Parameter(Mandatory)][string]$StateFile
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'run-budget.ps1')
$started = ConvertFrom-DeadlineText $RunStart
$run = Get-Process -Id $RunId -ErrorAction SilentlyContinue
if (-not $run) { exit 0 }
$null = $run.Handle   # holds on to this process, so a reused id is never taken for it

function Read-BudgetState {
    try { return (ConvertFrom-DeadlineText ([IO.File]::ReadAllText($StateFile))) } catch { return $null }   # being written right now: read again next time
}

# Ends one process by its id, unless that id belongs to a newer process by now.
function Stop-BudgetTarget($Target) {
    try {
        $process = Get-Process -Id $Target.ProcessId -ErrorAction Stop
        if ([math]::Abs(($process.StartTime - $Target.CreationDate).TotalSeconds) -gt 1) { return }
        $process.Kill()
        Add-Content "$StateFile.log" "BUDGET: ended $($Target.Name) (pid $($Target.ProcessId))."
    } catch { return }   # it ended by itself
}

while (-not $run.WaitForExit(500)) {
    $deadline = Read-BudgetState
    if (-not (Test-PastDeadline $deadline (Get-Date))) { continue }
    try { $rows = @(Get-CimInstance -ClassName Win32_Process) } catch { continue }
    foreach ($target in @(Get-BudgetTargets $rows $RunId $started $deadline (Get-Date) @($PID))) { Stop-BudgetTarget $target }
}
Remove-Item $StateFile, "$StateFile.log" -Force -ErrorAction SilentlyContinue   # the run was killed before it could
exit 0
