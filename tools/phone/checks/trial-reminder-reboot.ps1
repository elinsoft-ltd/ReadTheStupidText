# check: Apps=dino EstimateSeconds=540 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  trial-reminder-reboot: a waiting trial notice still comes after the phone was restarted and the app was not opened (Slice 777 part B).
.DESCRIPTION
  RESTARTS THE PHONE. Needs a USB cable (or an emulator): a wireless connection does not come back by itself. It never touches the network.
  1. A clean dev app, notices allowed, a made-up reminder 4 minutes ahead (enough to outlast the boot).
  2. adb reboot; wait for sys.boot_completed. Android drops every alarm here: only the app's own boot receiver can set it again.
  3. The app is not opened. The log must show that the boot set it again ("set-ahead PutBack", a Debug-only hold on the made-up reminder, through the same schedule call as the real one).
  4. The notice 7770 on channel trial_reminder appears; the check reports how late it was (the alarm is inexact).
  The real decision for a real trial record after a boot is trial-reminder-reboot-trial.ps1. On a phone with a PIN the boot message waits for the first unlock.
#>
param([Parameter(Mandatory)][string]$Phone, [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

if ($App -ne 'dino') { throw 'trial-reminder-reboot runs on the Dino dev app only (RTST has no trial).' }
$package = Get-DevPackage $App
. (Join-Path $PSScriptRoot '_trial-reminder.ps1')

$MinutesAhead = 4
$BootLineSeconds = 120
$NoticeWaitSeconds = 360     # from the boot on; the run's own 10 minute budget ends it earlier when needed

Assert-CanReboot
$setLog = $null
try {
    $appPid = Initialize-ReminderApp
    $setLog = Start-SetPhaseLog
    $dueMs = Set-ReminderAhead $appPid $MinutesAhead
    Restart-PhoneAndWait
    $leftSeconds = [int](($dueMs - (Get-PhoneNowMs)) / 1000)
    if ($leftSeconds -le 0) { throw "The phone took too long to start: the reminder time had passed $(-$leftSeconds) s before the boot ended, so this run says nothing about the alarm." }
    $line = Wait-BootReminderLine 'set-ahead (PutBack|Leave|Drop)' $BootLineSeconds
    if (-not $line) { throw "The app did not wake after the restart in $BootLineSeconds s: no [TrialReminder] line (with a PIN the boot message waits for the first unlock)." }
    Write-Host "   after the boot: $line"
    if ($line -notmatch 'PutBack') { throw "The boot did not set the lost reminder again: $line" }
    $seen = Wait-ReminderNotice $dueMs $NoticeWaitSeconds
    return (New-CheckResult $true "after a restart, with the app never opened, the notice came $($seen.LateSeconds) s after its time ($leftSeconds s were left when the phone was back)")
} finally { Save-SetPhaseLog $setLog 'trial-reminder-reboot'; Clear-Reminder }
