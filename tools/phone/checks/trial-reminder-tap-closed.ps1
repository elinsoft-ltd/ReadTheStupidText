# check: Apps=dino EstimateSeconds=420 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  trial-reminder-tap-closed: a tap on the day-5 trial notice that came while the app was closed never posts the notice again (Slice 777 part B).
.DESCRIPTION
  1. A clean dev app, notices allowed, and a pretend confirmed Google Play trial whose day 5 at 10:00 is 2 minutes ahead (Debug hooks fake-purchases and trial-reminder mode=due-in, which saves a made-up time zone).
     The app's real decision sets the alarm; the receiver, the notice, the mark and the later start are the real ones.
  2. Home, then am kill: the app's process is gone, its alarm is not (am force-stop would remove it).
  3. The notice 7770 comes (inexact alarm, up to 200 seconds after its time), with no screen of the app open; it is pressed in the shade and the grown-up lock shows.
  4. 15 seconds later there is no notice of ours, the log holds no "plan ShowLate", and "count shown" and "count opened" are in it once each. After another kill and start there is no notice and nothing is posted or counted again.
  The clean-up takes the pretend trial, the reminder and the made-up time zone away.
#>
param([Parameter(Mandatory)][string]$Phone, [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

if ($App -ne 'dino') { throw 'trial-reminder-tap-closed runs on the Dino dev app only (RTST has no trial).' }
$package = Get-DevPackage $App
. (Join-Path $PSScriptRoot '_trial-reminder.ps1')

$MinutesAhead = 2
$LateAllowedSeconds = 200     # past the time the app holds (due-in rounds it up, to 3 minutes ahead): Android brought this inexact alarm up to 131 s late
$QuietSeconds = 15            # a second post would come with the start the tap makes

# Sets the pretend trial's reminder by the app's own decision and returns the time the system holds it for (ms since 1970).
function Set-ReminderDueIn([string]$AppPid) {
    Invoke-ReminderHook $AppPid 'fake-purchases' @{ mode = 'on' } 'ok on' | Out-Null
    Invoke-ReminderHook $AppPid $script:ReminderHook @{ mode = 'due-in'; minutes = "$MinutesAhead" } 'ok due-in' | Out-Null
    $state = Invoke-ReminderHook $AppPid $script:ReminderHook @{ mode = 'state' } 'ok pending='
    Write-Host "   after due-in: $state"
    if ($state -notmatch 'pending=True') { throw "The system holds no waiting reminder after due-in: $state" }
    return (Get-ReminderAtMs $state)
}

# Whether an activity of the app is the resumed one.
function Test-AppOnScreen {
    $resumed = "$(Invoke-Adb $Phone @('shell', 'dumpsys activity activities | grep -E "topResumedActivity|mResumedActivity"'))"
    if (-not $resumed.Trim()) { throw 'The phone names no resumed activity, so nothing is known about the app''s screen.' }
    return ($resumed -match [regex]::Escape($package))
}

# After $When: no notice of ours, and the log since $SinceMs says it was never posted again and was counted shown and opened $Counts times each.
function Assert-NoSecondNotice([int64]$SinceMs, [string]$When, [int]$Counts) {
    Start-Sleep -Seconds $QuietSeconds
    if (Get-ReminderNotice) { throw "A notice of the reminder is there $QuietSeconds s after $When; $(Format-ReminderLog)" }
    $fault = Get-TapLogFault (Get-LinesSince (Get-ReminderLog) $SinceMs) $Counts
    if ($fault) { throw "After ${When}: $fault" }
}

$setLog = $null
try {
    $appPid = Initialize-ReminderApp
    $setLog = Start-SetPhaseLog
    Wait-NoForegroundService
    $sinceMs = Get-PhoneNowMs
    $dueMs = Set-ReminderDueIn $appPid
    Stop-AppLikeTheSystem
    if ((Get-PhoneNowMs) -ge $dueMs) { throw 'The app was closed only after the reminder time; the notice was not tried with the app closed.' }
    Write-Host '   the app process is gone; waiting for the notice'
    $waitSeconds = [int][math]::Ceiling(($dueMs - (Get-PhoneNowMs)) / 1000) + $LateAllowedSeconds
    $seen = Wait-ReminderNotice $dueMs $waitSeconds
    if (Test-AppOnScreen) { throw 'A screen of the app was open when the notice came; the tap on a closed app was not tried.' }

    Invoke-NoticeTap
    if (-not (Wait-ReminderLock)) { throw "The tap on the notice opened no grown-up lock in $($script:UiWaitSeconds) s; $(Format-ReminderLog)" }
    Assert-NoSecondNotice $sinceMs 'the tap' 1

    Stop-AppLikeTheSystem
    Start-ReminderApp | Out-Null
    Assert-NoSecondNotice $sinceMs 'the next start' 0     # this start emptied the log, so nothing may be counted in it
    return (New-CheckResult $true "the notice came with the app closed, $($seen.LateSeconds) s after its time; after the tap and after another start there is no second notice, and it was counted shown and opened once each")
} finally { Save-SetPhaseLog $setLog 'trial-reminder-tap-closed'; Clear-Reminder -PretendTrial }
