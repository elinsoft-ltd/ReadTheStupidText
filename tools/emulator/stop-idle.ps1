<#
.SYNOPSIS
  Slice 760 item 11: stops an emulator that these tools started (start-warm.ps1) and that nothing uses, so a forgotten 6 GB emulator does not hold night slots or the Windows VM checks.
  It stops nothing a person started or adopted (state file without startedBy 'start-warm'), nothing with a live emulator lease, nothing while a flows run is registered, and nothing idle for less than
  -MinIdleMinutes (default 45; idle = since the first look that found it unused; a busy look resets it). -DryRun only prints the verdict. The decision is Get-IdleEmulatorVerdict in tools/lease-common.ps1.
#>
param(
    [ValidateSet('1', '2', '3', 'tablet')][string]$Instance = '1',
    [double]$MinIdleMinutes = 45,
    [switch]$DryRun
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')
Set-EmulatorInstance (Resolve-EmulatorInstance $Instance)

# A finished run deletes its lease, and the state file is written only at start, so neither says when the emulator was last used. The first look that finds it unused writes a marker; idle is the time since that marker.
# A look that finds it used removes the marker, so the idle time always counts from the last busy look (run this script on a schedule or at slot changes).
function Get-IdleMinutes([bool]$Busy) {
    $marker = Join-Path (Split-Path $script:StateFile -Parent) ('idle-since-' + [IO.Path]::GetFileName($script:StateFile))
    if ($Busy) { Remove-Item $marker -Force -ErrorAction SilentlyContinue; return 0 }
    # A marker older than the state file belongs to an earlier emulator (the state file is rewritten at every start): it is dropped.
    if ((Test-Path $marker) -and (Get-Item $marker).LastWriteTimeUtc -lt (Get-Item $script:StateFile).LastWriteTimeUtc) { Remove-Item $marker -Force -ErrorAction SilentlyContinue }
    if (-not (Test-Path $marker)) { Set-Content $marker (Get-Date).ToUniversalTime().ToString('o'); return 0 }
    return ([datetime]::UtcNow - (Get-Item $marker).LastWriteTimeUtc).TotalMinutes
}

if (-not (Test-Path $script:StateFile)) { Write-Host 'keep-no-state: no emulator recorded by start-warm.ps1.'; exit 0 }
$state = Get-Content $script:StateFile -Raw | ConvertFrom-Json
$running = [bool]((Get-Process -Id $state.pid -ErrorAction SilentlyContinue) -or (Get-EmulatorPortOwnerPid))
$flows = @(Get-LiveActivities | Where-Object { "$($_.kind)" -like 'flows-*' }).Count -gt 0
$leased = [bool](Read-Lease $script:Serial 0 'emulator')
$verdict = Get-IdleEmulatorVerdict $running "$($state.startedBy)" $leased $flows (Get-IdleMinutes ($leased -or $flows)) $MinIdleMinutes
Write-Host "Emulator $($script:Serial): $verdict."
if ($verdict -eq 'stop' -and -not $DryRun) { & (Join-Path $PSScriptRoot 'stop.ps1') -Instance $Instance }
