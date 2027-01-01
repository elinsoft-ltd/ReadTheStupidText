# check: Apps=dino EstimateSeconds=300 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  trial-reminder-reboot-trial: after a restart the app itself decides to set the notice again for a trial that runs (Slice 777 part B).
.DESCRIPTION
  RESTARTS THE PHONE. Needs a USB cable (or an emulator). It never touches the network.
  1. A clean dev app and the pretend store's 7 day trial (fake-purchases, fake-subscription state=trial). The pretend store itself is gone after a restart, but the trial it wrote is a saved record.
  2. The log must show the real decision: "plan Set".
  3. adb reboot, the app is not opened. The log of the boot must show "plan Set why=New" again, with the same time: the boot receiver, the saved record and TrialReminder.Decide, with no test hold.
  The notice itself is days away, so it is not waited for; that it comes is trial-reminder-reboot.ps1.
#>
param([Parameter(Mandatory)][string]$Phone, [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

if ($App -ne 'dino') { throw 'trial-reminder-reboot-trial runs on the Dino dev app only (RTST has no trial).' }
$package = Get-DevPackage $App
. (Join-Path $PSScriptRoot '_trial-reminder.ps1')

$TrialDays = '7'
$PlanSeconds = 45
$BootLineSeconds = 120
$SameTimeMs = 1000

Assert-CanReboot
try {
    $appPid = Initialize-ReminderApp
    Invoke-ReminderHook $appPid 'fake-purchases' @{ mode = 'on' } 'ok on' | Out-Null
    # events=real: as on a real phone, the Worker's answer (which confirms the trial) is announced after the store read, and that is when the app sets the reminder.
    $sent = Send-DevHook $Phone $App 'fake-subscription' @{ state = 'trial'; days = $TrialDays; plan = 'yearly'; events = 'real' }
    $set = Wait-LogMatch $Phone $package $appPid '\[TrialReminder\] plan (Set|Move)' $PlanSeconds $sent 'waiting for the app to set the reminder of the trial'
    if (-not $set) { throw "The pretend trial set no reminder in $PlanSeconds s; $(Format-ReminderLog)" }
    Write-Host "   before the restart: $($set.Line.Trim())"
    $beforeMs = Get-ReminderAtMs $set.Line

    Restart-PhoneAndWait
    $line = Wait-BootReminderLine '\[TrialReminder\] plan ' $BootLineSeconds
    if (-not $line) { throw "The app did not decide anything after the restart in $BootLineSeconds s (with a PIN the boot message waits for the first unlock); $(Format-ReminderLog)" }
    Write-Host "   after the restart: $line"
    if ($line -notmatch 'plan Set why=New') { throw "After the restart the app did not set the trial's reminder again: $line" }
    if ([math]::Abs((Get-ReminderAtMs $line) - $beforeMs) -gt $SameTimeMs) { throw "After the restart the reminder has another time: $line" }
    return (New-CheckResult $true "the restarted phone set the trial's reminder again by itself, for the same time: $line")
} finally { Clear-Reminder -PretendTrial }
