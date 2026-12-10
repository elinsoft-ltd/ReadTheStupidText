<#
.SYNOPSIS
  Starts the VM refresh (New-TestVm.ps1 -UpdateOnly) through the scheduled task the owner registered once with
  Register-ElevatedRunner.ps1, waits for it, prints the log tail and exits 0 only when the refresh succeeded (Slice 600).
  Needs no elevation. It runs only that fixed task: nothing is passed through to it.
#>
param(
    [int] $TimeoutMin = 500,   # above the task's own 8 h (480 min) execution limit (Register-ElevatedRunner.ps1)
    [int] $PollSec = 10,
    [int] $StartGraceSec = 180,
    [int] $TailLines = 40
)
$ErrorActionPreference = 'Stop'

# Keep these in sync with Register-ElevatedRunner.ps1.
$TaskName = 'Rtst-DesktopVm-Refresh'
$RootName = 'RtstDesktopVm'
$ResultPattern = '^EXIT \d+$'
$EndedReadsNeeded = 2

function Write-Line([string] $Text) { [Console]::WriteLine($Text) }

function Get-RefreshOutcome {
    # Pure: reads result.txt text (or $null) and the task state; returns 'success', 'failed', 'running' or 'ended-without-result'.
    # Only a complete "EXIT <n>" line counts as a result; anything else (a half-written file) means still running.
    param([string] $ResultText, [string] $TaskState, [double] $SecondsSinceStart, [int] $GraceSec)
    if ($ResultText -and $ResultText.Trim() -match $ResultPattern) { return $(if ($ResultText.Trim() -eq 'EXIT 0') { 'success' } else { 'failed' }) }
    if ($TaskState -in 'Running', 'Queued' -or $SecondsSinceStart -lt $GraceSec) { return 'running' }
    return 'ended-without-result'
}

function Read-FreshFile {
    # The file's text only when it was written after $Since (the task clears old files itself); $null when absent, old or locked.
    param([string] $Path, [datetime] $Since)
    try {
        if (-not (Test-Path -LiteralPath $Path)) { return $null }
        if ((Get-Item -LiteralPath $Path).LastWriteTime -lt $Since) { return $null }
        return Get-Content -LiteralPath $Path -Raw
    }
    catch { return $null }   # no-fallback: a file being written is read again at the next poll
}

function Show-LogTail([string] $LogFile, [datetime] $Since) {
    $text = Read-FreshFile -Path $LogFile -Since $Since
    if ($null -eq $text) { Write-Line "(no log from this run at $LogFile)"; return }
    Write-Line "--- last $TailLines lines of $LogFile"
    ($text -split "`r?`n") | Select-Object -Last $TailLines | ForEach-Object { Write-Line $_ }
}

$logDir = Join-Path (Join-Path $env:ProgramData $RootName) 'logs'
$logFile = Join-Path $logDir 'refresh.log'
$resultFile = Join-Path $logDir 'result.txt'

$task = Get-ScheduledTask -TaskName $TaskName -ErrorAction SilentlyContinue
if (-not $task) {
    Write-Line "FAIL: the scheduled task '$TaskName' is not registered. The owner registers it once, in an elevated PowerShell 7 shell: pwsh -NoProfile -File `"$(Join-Path $PSScriptRoot 'Register-ElevatedRunner.ps1')`""
    exit 2
}
if ([string]$task.State -in 'Running', 'Queued') { Write-Line "FAIL: '$TaskName' is already running (another refresh); wait for it."; exit 3 }

$started = Get-Date   # result.txt and refresh.log older than this are a previous run's (the admin-only folder is cleared by the task itself)
& schtasks.exe /run /tn $TaskName | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Line "FAIL: schtasks /run $TaskName exited $LASTEXITCODE."; exit 4 }
Write-Line "Started '$TaskName' at $($started.ToString('HH:mm:ss')); polling every $PollSec s (limit $TimeoutMin min). Log: $logFile"

$endedReads = 0
while ($true) {
    Start-Sleep -Seconds $PollSec   # fixed-wait: polling interval of a scheduled-task run
    $text = Read-FreshFile -Path $resultFile -Since $started.AddSeconds(-2)
    $state = try { [string](Get-ScheduledTask -TaskName $TaskName -ErrorAction Stop).State } catch { 'Running' }   # a failed read counts as unknown, never as ended
    $elapsed = ((Get-Date) - $started).TotalSeconds
    $outcome = Get-RefreshOutcome -ResultText $text -TaskState $state -SecondsSinceStart $elapsed -GraceSec $StartGraceSec
    # A single non-running state read can be a blip: give up on "ended without result" only after two reads in a row.
    $endedReads = if ($outcome -eq 'ended-without-result') { $endedReads + 1 } else { 0 }
    if ($outcome -ne 'running' -and ($outcome -ne 'ended-without-result' -or $endedReads -ge $EndedReadsNeeded)) { break }
    if ($elapsed -ge $TimeoutMin * 60) { $outcome = 'timeout'; break }
}

Show-LogTail $logFile $started.AddSeconds(-2)
switch ($outcome) {
    'success' { Write-Line 'OK: the VM refresh finished (result EXIT 0).'; exit 0 }
    'failed' { Write-Line "FAIL: the VM refresh failed ($($text.Trim()))."; exit 1 }
    'timeout' { Write-Line "FAIL: no result after $TimeoutMin min; the task may still be running (state $state)."; exit 5 }
    default { Write-Line "FAIL: the task ended without writing $resultFile (it did not start, was stopped, hit its 8 h limit, or the owner is not logged on: the task runs only while the owner is)."; exit 1 }
}
