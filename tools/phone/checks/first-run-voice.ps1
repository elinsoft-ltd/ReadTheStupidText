# check: Apps=dino EstimateSeconds=240 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  first-run-voice: a book opened right after a clean first run waits for its sound pack and then plays it (Slice 720 C1).
.DESCRIPTION
  1. `pm clear` of the dev app: wipes its shelf, settings and installed sound packs (nothing of the store app). 2. skip-first-run in Farsi puts the four test books on the shelf.
  3. `shelf-audio lang=fa` starts the shelf's run against the LIVE store (needs the internet; the test store's made-up packs are not used). 4. As soon as the run starts, `open-book play=auto` opens the
  book, so its own auto-play starts while the pack is still on its way. PASS: `[Reading] pack-wait waiting percent=<n>`, then `pack-wait ended=Installed`, then `[AudioPack] premade clip plays`, with no
  clip before the wait ended. A read that did not wait is a FAIL with the reason it logged (`ended=NotNeeded` means the pack was in, or nobody was fetching it); when the log shows the pack came in before the book opened the result is MEASURED (inconclusive), not a FAIL. Dino only.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [string]$Book = 'three-little-pigs',
    [int]$PackSeconds = 120
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'sound packs of a book exist in Dino Reader only.') }
$language = 'fa'

Write-Host "   pm clear $package (the shelf, the settings and any installed packs of the dev app are wiped)"
Stop-DevApp $Phone $package
$cleared = (Invoke-Adb $Phone @('shell', 'pm', 'clear', $package)) -join ' '
if ($global:LASTEXITCODE -ne 0 -or $cleared -notmatch 'Success') { throw "pm clear $package failed: $cleared" }
Set-DevNoUsageMarker $Phone $package

$appPid = Start-DevAppWithHook $Phone $package 'skip-first-run' $language
if (-not (Wait-LogMatch $Phone $package $appPid 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
Send-DevHook $Phone $App 'shelf-audio' @{ lang = $language } | Out-Null
# The app's own launch resume may have started the run before this hook, which then joins it and logs nothing new: the line counts from the app's start (logcat was cleared at launch).
if (-not (Wait-LogMatch $Phone $package $appPid "shelf audio ${language}: run starts" 30 0 'waiting for the shelf to ask for its sound packs')) { throw 'The shelf audio run did not start within 30 s.' }

$opened = Send-DevHook $Phone $App 'open-book' @{ id = $Book; play = 'auto' }
$ended = Wait-LogMatch $Phone $package $appPid '\[Reading\] pack-wait ended=\w+' $PackSeconds $opened 'waiting for the book to stop waiting for its sound'
if (-not $ended) { return (New-CheckResult $false "no 'pack-wait ended' line within $PackSeconds s: the read still waits, or never started") }
$how = if ($ended.Line -match 'pack-wait ended=(\w+)') { $Matches[1] } else { 'unknown' }
$waited = Wait-LogMatch $Phone $package $appPid '\[Reading\] pack-wait waiting percent=\d+' 1 $opened 'reading whether the book waited'
if ($how -eq 'NotNeeded' -and -not $waited) {
    # The pack was in before the book opened (a fast line): the build did nothing wrong, the run only saw no wait. That is inconclusive (MEASURED, never PASS or FAIL); nobody fetching it still fails below.
    $early = Wait-LogMatch $Phone $package $appPid "\[AudioPack\] shelf audio ${language}: \S+ pack in" 1 0 'reading whether the pack was in before the book opened'
    if ($early -and $early.Time -le $ended.Time) {
        Stop-DevApp $Phone $package
        return (New-CheckResult $true 'inconclusive: the pack was in before the book opened, so the read had no wait to show; run again on a slower line or with the pack removed' $true)
    }
}
$hint = if ($how -eq 'NotNeeded') { ' (the pack was in before the book opened, or nobody was fetching it: this run saw no wait)' } else { '' }
if (-not $waited -or $how -ne 'Installed') { return (New-CheckResult $false "the read did not wait for its pack to come in: waited=$([bool]$waited), ended=$how$hint") }

$played = Wait-LogMatch $Phone $package $appPid 'premade clip plays' 30 $opened 'waiting for the first clip'
Stop-DevApp $Phone $package
if (-not $played) { return (New-CheckResult $false 'the pack came in but no premade clip played within 30 s') }
if ($played.Time -lt $ended.Time) { return (New-CheckResult $false 'a clip played before the wait for the pack ended') }
return (New-CheckResult $true "the read waited $([math]::Round($ended.Time - $waited.Time, 1)) s for its pack, then played its clips")
