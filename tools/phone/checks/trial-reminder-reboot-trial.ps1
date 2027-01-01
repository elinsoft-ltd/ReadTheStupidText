# check: Apps=dino EstimateSeconds=360 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  trial-reminder-reboot-trial: after a restart the app itself decides to set the notice again for a trial that runs, and takes it away when the trial is cancelled (Slice 777 part B).
.DESCRIPTION
  RESTARTS THE PHONE. Needs a USB cable (or an emulator). It never touches the network.
  1. A clean dev app and the pretend store's 7 day trial, answered as Google Play does (fake-subscription store=google): the phone's read says only "active", with no end, and the Worker's answer then says trial and when it ends.
     The pretend store itself is gone after a restart, but the trial it wrote is a saved record.
  2. The log must show the real decision: "plan Set".
  3. adb reboot, the app is not opened. The log of the boot must show "plan Set why=New" again, with the same time: the boot receiver, the saved record and TrialReminder.Decide, with no test hold.
  4. The app is opened, the pretend trial is made again (the app's own store read after a restart may have ended it) and then cancelled: renew=off is the Worker saying the renewal is off. The log must show "plan Remove why=Cancelled".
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

# The pretend trial as an Android phone meets it: store=google is the phone's "active" with no end, then the Worker's answer, which is when the app sets (or takes away) the reminder.
function Send-PretendTrial([string]$AppPid, [hashtable]$Extra = @{}) {
    return (Send-DevHook $Phone $App 'fake-subscription' (@{ state = 'trial'; days = $TrialDays; plan = 'yearly'; store = 'google' } + $Extra))
}

# Step 4: a running trial whose reminder is set, then cancelled; returns the app's own line of the removal.
function Get-CancelledReminderLine {
    $appPid = Start-ReminderApp
    Invoke-ReminderHook $appPid 'fake-purchases' @{ mode = 'on' } 'ok on' | Out-Null
    $sent = Send-PretendTrial $appPid
    if (-not (Wait-LogMatch $Phone $package $appPid '\[TrialReminder\] plan (Set|Move|Keep)' $PlanSeconds $sent 'waiting for the reminder before the cancel')) { throw "Before the cancel the pretend trial set no reminder in $PlanSeconds s; $(Format-ReminderLog)" }
    $sent = Send-PretendTrial $appPid @{ renew = 'off' }
    $removed = Wait-LogMatch $Phone $package $appPid '\[TrialReminder\] plan Remove why=Cancelled' $PlanSeconds $sent 'waiting for the app to take the reminder of the cancelled trial away'
    if (-not $removed) { throw "The cancelled trial kept its reminder for $PlanSeconds s; $(Format-ReminderLog)" }
    return $removed.Line.Trim()
}

Assert-CanReboot
$setLog = $null
try {
    $appPid = Initialize-ReminderApp
    $setLog = Start-SetPhaseLog
    Invoke-ReminderHook $appPid 'fake-purchases' @{ mode = 'on' } 'ok on' | Out-Null
    $sent = Send-PretendTrial $appPid
    $set = Wait-LogMatch $Phone $package $appPid '\[TrialReminder\] plan (Set|Move)' $PlanSeconds $sent 'waiting for the app to set the reminder of the trial'
    if (-not $set) { throw "The pretend trial set no reminder in $PlanSeconds s; $(Format-ReminderLog)" }
    Write-Host "   before the restart: $($set.Line.Trim())"
    $beforeMs = Get-ReminderAtMs $set.Line

    Restart-PhoneAndWait   # at once: what the app saved only a moment ago must survive the restart too
    $line = Wait-BootReminderLine '\[TrialReminder\] plan ' $BootLineSeconds
    if (-not $line) { throw "The app did not decide anything after the restart in $BootLineSeconds s (with a PIN the boot message waits for the first unlock); $(Format-ReminderLog)" }
    Write-Host "   after the restart: $line"
    if ($line -notmatch 'plan Set why=New') { throw "After the restart the app did not set the trial's reminder again: $line" }
    if ([math]::Abs((Get-ReminderAtMs $line) - $beforeMs) -gt $SameTimeMs) { throw "After the restart the reminder has another time: $line" }

    $removed = Get-CancelledReminderLine
    Write-Host "   after the cancel: $removed"
    return (New-CheckResult $true "the restarted phone set the trial's reminder again by itself, for the same time ($line), and a cancelled trial lost it ($removed)")
} finally { Save-SetPhaseLog $setLog 'trial-reminder-reboot-trial'; Clear-Reminder -PretendTrial }
