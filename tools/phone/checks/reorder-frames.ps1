# check: Apps=dino EstimateSeconds=300 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  reorder-frames: the shelf's reorder mode on a full shelf stays smooth and a drag keeps the order (Slice 604).
.DESCRIPTION
  1. Fresh process, skip-first-run, then `full-shelf` (12 books). 2. `shelf-reorder-move from=1 to=1` opens the reorder mode without changing the order and logs the order it opened with.
  3. `dumpsys gfxinfo <pkg> reset`, the mode stays open for -Seconds (10), then gfxinfo prints the frames drawn and the janky ones (the same framestats the system keeps per frame).
  4. One drag: `shelf-reorder-move from=12 to=1` must log the order with the 12th book first and the other eleven in their old order.
  FAIL over -MaxJankPercent (10) janky frames, or when the order does not hold. Also prints the app's `[Reorder]` summary lines (tag RTST), which show whether the tiles were built.
  Debug build only (the hooks): it never counts in production analytics. Dino only.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [int]$Seconds = 10,
    [double]$MaxJankPercent = 10,
    [int]$ShelfSeconds = 240,
    [int]$HookSeconds = 60
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'the reorder mode check is for Dino Reader only.') }

# "Total frames rendered: 612" / "Janky frames: 14 (2.29%)" from `dumpsys gfxinfo <pkg>`; $null when the app drew nothing.
function Get-GfxJank([string[]]$Lines) {
    $text = $Lines -join "`n"
    if ($text -notmatch 'Total frames rendered:\s*(\d+)') { return $null }
    $total = [int]$Matches[1]
    if ($text -notmatch 'Janky frames:\s*(\d+)\s*\(([\d.,]+)%\)') { return [pscustomobject]@{ Total = $total; Janky = 0; Percent = 0.0 } }
    return [pscustomobject]@{ Total = $total; Janky = [int]$Matches[1]; Percent = [double]::Parse(($Matches[2] -replace ',', '.'), [Globalization.CultureInfo]::InvariantCulture) }
}

# The drag of book 12 to the front: the 12th id first, the other eleven unchanged.
function Test-OrderHeld([string[]]$Before, [string[]]$After) {
    if ($Before.Count -lt 12 -or $After.Count -ne $Before.Count) { return $false }
    $expected = @($Before[11]) + @($Before[0..10])
    if ($Before.Count -gt 12) { $expected += @($Before[12..($Before.Count - 1)]) }   # for exactly 12 books 12..11 would run backwards and add the 12th id again
    return (($expected -join ',') -ceq ($After -join ','))
}

function Get-HookOrder([string]$AppPid, [string]$Command, [hashtable]$HookArgs) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command (moved|failed|fault)" $HookSeconds $sent "waiting for $Command"
    if (-not $answer) { throw "No 'HOOK $Command' answer within $HookSeconds s." }
    if ($answer.Line -notmatch "HOOK $Command moved (\S+)") { throw "$Command did not move: $(($answer.Line -split 'RTST-TEST ')[-1].Trim())" }
    return @($Matches[1] -split ',')
}

$appPid = Start-DevAppWithHook $Phone $package
if (-not (Wait-LogMatch $Phone $package $appPid 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
Set-DevNoUsageMarker $Phone $package
$sent = Send-DevHook $Phone $App 'full-shelf' @{}
$shelf = Wait-LogMatch $Phone $package $appPid 'HOOK full-shelf (ok|failed|fault)' $ShelfSeconds $sent 'waiting for the 12-book shelf'
if (-not $shelf -or $shelf.Line -notmatch 'HOOK full-shelf ok') { throw "The shelf was not filled: $(if ($shelf) { ($shelf.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $ShelfSeconds s" })" }

# The reorder mode opens only in grown-up mode: unlock for the default 600 s, so the lock timer cannot close the mode during the measurement.
$sent = Send-DevHook $Phone $App 'unlock' @{ seconds = '600' }
$unlock = Wait-LogMatch $Phone $package $appPid 'HOOK unlock (entered|failed|fault)' $HookSeconds $sent 'waiting for grown-up mode'
if (-not $unlock -or $unlock.Line -notmatch 'HOOK unlock entered') { throw "Grown-up mode was not entered: $(if ($unlock) { ($unlock.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $HookSeconds s" })" }

$before = Get-HookOrder $appPid 'shelf-reorder-move' @{ from = '1'; to = '1' }   # opens the mode; same position, same order
if ($before.Count -lt 12) { return (New-CheckResult $false "the shelf holds $($before.Count) books, the check needs 12 (full-shelf).") }
Invoke-Adb $Phone @('shell', 'dumpsys', 'gfxinfo', $package, 'reset') | Out-Null
Write-Host "   reorder mode open with $($before.Count) books; measuring $Seconds s"
$end = (Get-Date).AddSeconds($Seconds)
while ((Get-Date) -lt $end) { Assert-WithinBudget 'measuring the reorder mode'; Start-Sleep -Seconds 1 }
$jank = Get-GfxJank @(Invoke-Adb $Phone @('shell', 'dumpsys', 'gfxinfo', $package) | ForEach-Object { "$_" })

$after = Get-HookOrder $appPid 'shelf-reorder-move' @{ from = '12'; to = '1' }
$held = Test-OrderHeld $before $after
$summary = @(Get-PidLog $Phone $appPid | Where-Object { $_ -match '\[Reorder\] (open|tiles|frames|close)' } | ForEach-Object { ($_ -split ':\s', 2)[-1].Trim() })
Write-Host "   app summary: $($summary -join ' ; ')"
if ($null -eq $jank) { return (New-CheckResult $false "gfxinfo reported no frames for $package while the mode was open (the app drew nothing). Summary: $($summary -join ' ; ')") }
$detail = "{0} books, {1} frames, {2} janky ({3}%); drag order {4}" -f $before.Count, $jank.Total, $jank.Janky, $jank.Percent, $(if ($held) { 'held' } else { 'NOT held' })
if ($jank.Percent -gt $MaxJankPercent) { return (New-CheckResult $false "$detail; over $MaxJankPercent% janky frames") }
if (-not $held) { return (New-CheckResult $false "$detail; the order after moving book 12 to the front was $($after -join ',')") }
return (New-CheckResult $true $detail)
