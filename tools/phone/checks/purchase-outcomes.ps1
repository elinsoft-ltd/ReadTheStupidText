# check: Apps=dino EstimateSeconds=240 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  purchase-outcomes: every started purchase says how it ended, once (Slice 721): the sheet closed, the app sent to the background with the sheet open, a declined card.
.DESCRIPTION
  NOT the real Google Play sheet: the dev app gets no products from Play, so every case runs on the Debug pretend store (Testing/FakePurchases.cs). What this covers is the app's own part: one outcome per started purchase, the
  store's code, and the read of the store after a sheet that went away without an answer. Play's own answers need the app from the Play test track.
  1. Fresh process with cleared data, skip-first-run, the Debug test store, `fake-purchases mode=on paid=<book>`; the `press-buy` hook does what the Buy button does.
  2. Sheet closed (buy=cancel): exactly one `purchase settled`, detail=book.cancelled, by the store's answer.
  3. Sheet left open (buy=leave), HOME, wait, back to the app: the buy itself ends (no page left waiting) and nothing is settled, neither while the app is away nor after it is back (within ten minutes the store may still answer).
     Then the app is stopped and started again, the pretend store is read, and exactly one `purchase settled`, detail=book.abandoned, by a read of the store, is written over the whole case.
     The app settles by a read only once it holds a config copy, which it fetches at its first online start, so the phone must be online.
  4. Card declined (buy=fail buycode=6): exactly one `purchase settled`, detail=book.failed code=6.
  After each case the check waits SettleSeconds and counts again, so a second outcome that comes late fails it. Every step is a log marker the app writes (RTST-TEST). Debug build only: it never counts in production analytics.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [string]$Book = 'tortoise-and-hare',
    [int]$HookSeconds = 60,
    [int]$AwaySeconds = 8,
    [int]$SettleSeconds = 6,
    [int]$DeclineCode = 6
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'the purchase outcome check is for Dino Reader only.') }

function Invoke-Hook([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [string]$Words) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command ($Words|failed|fault)" $HookSeconds $sent "waiting for $Command"
    if (-not $answer -or $answer.Line -match "HOOK $Command (failed|fault)") { throw "$Command did not work: $(if ($answer) { ($answer.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $HookSeconds s" })" }
    return $sent
}

# The 'purchase settled' lines the app wrote at or after the phone time $After.
function Get-SettledLines([string]$AppPid, [double]$After) {
    return @(Get-PidLog $Phone $AppPid $After | Where-Object {
            $_ -match '\[Purchases\] purchase settled ' -and $_ -match '^\s*(\d+\.\d+)' -and [double]::Parse($Matches[1], [Globalization.CultureInfo]::InvariantCulture) -ge $After
        })
}

function Wait-BuyEnded([string]$AppPid, [double]$After, [string]$Case) {
    $ended = Wait-LogMatch $Phone $package $AppPid 'HOOK press-buy (ended|failed|fault)' $HookSeconds $After "waiting for the buy to end ($Case)"
    if (-not $ended -or $ended.Line -notmatch 'press-buy ended') { throw "$Case : the buy did not end within $HookSeconds s, so a page would still be waiting." }
}

# Exactly one outcome after $After, and it is the expected one; counted again after SettleSeconds, so a late second one is seen.
function Assert-OneOutcome([string]$AppPid, [double]$After, [string]$Expected, [string]$Case) {
    Start-Sleep -Seconds $SettleSeconds
    Assert-WithinBudget $Case
    $settled = @(Get-SettledLines $AppPid $After)
    if ($settled.Count -ne 1) { throw "$Case : expected exactly one 'purchase settled', got $($settled.Count). None after a sheet that was left can also mean the app has no config copy yet (phone offline). $($settled -join ' | ')" }
    if ($settled[0] -notmatch $Expected) { throw "$Case : expected '$Expected', got: $($settled[0])" }
    Write-Host "   $Case : $(($settled[0] -split '\[Purchases\] ')[-1].Trim())"
}

function Start-Buy([string]$AppPid, [string]$Buy, [int]$Code) {
    Invoke-Hook $AppPid 'fake-purchases' @{ mode = 'on'; paid = $Book; buy = $Buy; buycode = "$Code" } 'ok on' | Out-Null
    $sent = Send-DevHook $Phone $App 'press-buy' @{ book = $Book }
    if (-not (Wait-LogMatch $Phone $package $AppPid '\[Purchases\] purchase started detail=book\.started' $HookSeconds $sent "waiting for the buy to start ($Buy)")) { throw "buy=$Buy : no 'purchase started' within $HookSeconds s." }
    return $sent
}

# A fresh app process with the test store set up; the call stops a running one first.
function Start-App {
    $started = Start-DevAppWithHook $Phone $package
    if (-not (Wait-LogMatch $Phone $package $started 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
    Set-DevNoUsageMarker $Phone $package
    Invoke-Hook $started 'test-store' @{ mode = 'ok' } 'ok' | Out-Null
    return $started
}

& (Join-Path (Join-Path $PSScriptRoot '..') 'reset-dev-app.ps1') -App $App -Level clear -Serial $Phone -AllowEmulator:((Get-DeviceKind $Phone) -eq $script:KindEmulator) | Out-Host
if ($LASTEXITCODE -ne 0) { throw "reset-dev-app -Level clear did not bring $package back alive (exit $LASTEXITCODE)." }
$appPid = Start-App

$sent = Start-Buy $appPid 'cancel' $DeclineCode
Wait-BuyEnded $appPid $sent 'sheet closed'
Assert-OneOutcome $appPid $sent 'by=answer detail=book\.cancelled ' 'sheet closed'

$sent = Start-Buy $appPid 'leave' $DeclineCode
if (-not (Wait-LogMatch $Phone $package $appPid '\[Purchases\] fake sheet open' $HookSeconds $sent 'waiting for the pretend sheet')) { throw 'the pretend sheet did not open.' }
Invoke-Adb $Phone @('shell', 'input', 'keyevent', 'KEYCODE_HOME') | Out-Null
Start-Sleep -Seconds $AwaySeconds
$early = @(Get-SettledLines $appPid $sent)
if ($early.Count -ne 0) { throw "app sent away : the purchase was settled while its sheet was still open: $($early -join ' | ')" }
Invoke-Adb $Phone @('shell', 'am', 'start', '-n', (Get-LauncherActivity $Phone $package)) | Out-Null
Wait-BuyEnded $appPid $sent 'app sent away and back'
Start-Sleep -Seconds $SettleSeconds
$back = @(Get-SettledLines $appPid $sent)
if ($back.Count -ne 0) { throw "app sent away and back : the purchase was settled within ten minutes, while the store could still answer: $($back -join ' | ')" }

# A later run of the app: the start itself or the read the subscription hook makes settles it, once.
$appPid = Start-App
Invoke-Hook $appPid 'fake-purchases' @{ mode = 'on'; paid = $Book } 'ok on' | Out-Null
Invoke-Hook $appPid 'fake-subscription' @{ state = 'none' } 'ok' | Out-Null
Assert-OneOutcome $appPid 0 'by=read detail=book\.abandoned ' 'app restarted'

$sent = Start-Buy $appPid 'fail' $DeclineCode
Wait-BuyEnded $appPid $sent 'card declined'
Assert-OneOutcome $appPid $sent "by=answer detail=book\.failed code=$DeclineCode " 'card declined'
return (New-CheckResult $true "one outcome each on the pretend store: sheet closed = cancelled, sent away, back and restarted = abandoned, declined = failed with code $DeclineCode. The real Play sheet is not covered.")
