# check: Apps=dino EstimateSeconds=240 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  paid-shelf-locked: an unowned paid book on the shelf is locked, and a purchase or the subscription opens it with no download (Slice 666, Decision 177).
.DESCRIPTION
  1. Fresh process, skip-first-run, the Debug test store, then `fake-purchases mode=on paid=<book> kept=<book>`: the book is sold, on the shelf and recorded "kept from before" (the Debug hook `kept=`), and the account owns nothing.
  2. Grown-up Books tab: the app must log `[Subscription] banners locked=1` (the locked-books banner), so the book is locked.
  3. `fake-subscription state=active`: `banners locked=0` (a running subscription opens it, nothing downloaded). Then `state=none`: `banners locked=1` again.
  4. `fake-purchases ... owned=<book>` (a real buyer) and a store read: `banners locked=0`, and it stays so with no subscription.
  Every step is a log marker the app writes (RTST-TEST). Debug build only (the hooks): it never counts in production analytics. Dino only.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [string]$Book = 'tortoise-and-hare',
    [int]$HookSeconds = 60
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'the paid shelf check is for Dino Reader only.') }

function Invoke-Hook([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [string]$Words) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command ($Words|failed|fault)" $HookSeconds $sent "waiting for $Command"
    if (-not $answer -or $answer.Line -match "HOOK $Command (failed|fault)") { throw "$Command did not work: $(if ($answer) { ($answer.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $HookSeconds s" })" }
    return $sent
}

function Assert-Banners([string]$AppPid, [double]$After, [int]$Locked, [string]$Step) {
    Assert-WithinBudget $Step
    $line = Wait-LogMatch $Phone $package $AppPid "\[Subscription\] banners locked=$Locked " $HookSeconds $After "waiting for banners locked=$Locked ($Step)"
    if (-not $line) { throw "$Step : the app did not log 'banners locked=$Locked' within $HookSeconds s." }
    Write-Host "   $Step : banners locked=$Locked"
}

# Start clean: app data cleared (kept records, the read-completed flag and stamps of an earlier run would change the locked count; the first run saw locked=2 where 1 was expected).
& (Join-Path (Join-Path $PSScriptRoot '..') 'reset-dev-app.ps1') -App $App -Level clear -Serial $Phone -AllowEmulator:((Get-DeviceKind $Phone) -eq $script:KindEmulator) | Out-Host
if ($LASTEXITCODE -ne 0) { throw "reset-dev-app -Level clear did not bring $package back alive (exit $LASTEXITCODE)." }
$appPid = Start-DevAppWithHook $Phone $package
if (-not (Wait-LogMatch $Phone $package $appPid 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
Set-DevNoUsageMarker $Phone $package
Invoke-Hook $appPid 'test-store' @{ mode = 'ok' } 'ok' | Out-Null
$sent = Invoke-Hook $appPid 'fake-purchases' @{ mode = 'on'; paid = $Book; kept = $Book } 'ok on'
Invoke-Hook $appPid 'fake-subscription' @{ state = 'none' } 'ok' | Out-Null
Invoke-Hook $appPid 'enter-grown-up' @{ tab = 'books' } '(ok|entered)' | Out-Null
Assert-Banners $appPid $sent 1 'unowned paid book kept from before'

$sent = Invoke-Hook $appPid 'fake-subscription' @{ state = 'active' } 'ok'
Assert-Banners $appPid $sent 0 'subscription running'
$sent = Invoke-Hook $appPid 'fake-subscription' @{ state = 'none' } 'ok'
Assert-Banners $appPid $sent 1 'subscription ended'

$sent = Invoke-Hook $appPid 'fake-purchases' @{ mode = 'on'; paid = $Book; kept = $Book; owned = $Book } 'ok on'
Invoke-Hook $appPid 'fake-subscription' @{ state = 'none' } 'ok' | Out-Null
Assert-Banners $appPid $sent 0 'the account owns the book'
return (New-CheckResult $true "$Book locked while unowned and unsubscribed, open with the subscription, open again for a buyer, no download.")
