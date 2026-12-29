<#
.SYNOPSIS
  Slice 760 item 11: stops an emulator that these tools started (start-warm.ps1) and that nothing uses, so a forgotten 6 GB emulator does not hold night slots or the Windows VM checks.
  It stops nothing a person started or adopted (state file without startedBy 'start-warm'), nothing with a live emulator lease, nothing while a flows run is registered, and nothing idle for less than
  -MinIdleMinutes (default 45; idle = since the state file or the lease file last changed). -DryRun only prints the verdict. The decision is Get-IdleEmulatorVerdict in tools/lease-common.ps1.
#>
param(
    [ValidateSet('1', '2', '3', 'tablet')][string]$Instance = '1',
    [double]$MinIdleMinutes = 45,
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')
Set-EmulatorInstance (Resolve-EmulatorInstance $Instance)

function Get-IdleMinutes {
    $times = @((Get-Item $script:StateFile).LastWriteTimeUtc)
    $leaseFile = Get-LeasePath $script:Serial 'emulator'
    if (Test-Path $leaseFile) { $times += (Get-Item $leaseFile).LastWriteTimeUtc }
    return ([datetime]::UtcNow - ($times | Sort-Object -Descending | Select-Object -First 1)).TotalMinutes
}

if (-not (Test-Path $script:StateFile)) { Write-Host 'keep-no-state: no emulator recorded by start-warm.ps1.'; exit 0 }
$state = Get-Content $script:StateFile -Raw | ConvertFrom-Json
$running = [bool]((Get-Process -Id $state.pid -ErrorAction SilentlyContinue) -or (Get-EmulatorPortOwnerPid))
$flows = @(Get-LiveActivities | Where-Object { "$($_.kind)" -like 'flows-*' }).Count -gt 0
$verdict = Get-IdleEmulatorVerdict $running "$($state.startedBy)" ([bool](Read-Lease $script:Serial 0 'emulator')) $flows (Get-IdleMinutes) $MinIdleMinutes
Write-Host "Emulator $($script:Serial): $verdict."
if ($verdict -eq 'stop' -and -not $DryRun) { & (Join-Path $PSScriptRoot 'stop.ps1') -Instance $Instance }
