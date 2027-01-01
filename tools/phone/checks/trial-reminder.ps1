# check: Apps=dino EstimateSeconds=420 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  trial-reminder: the day-5 trial notice comes while the app is closed, and a tap on it opens the grown-up lock and then the Dino Plus page (Slice 777 part B).
.DESCRIPTION
  1. A clean dev app, notices allowed, a made-up reminder 2 minutes ahead (Debug hook trial-reminder mode=set-ahead; the alarm, the receiver and the notice are the real ones).
  2. Home, then am kill: the app's process is gone, its alarm is not (am force-stop would remove it).
  3. The notice 7770 on channel trial_reminder appears; the alarm is inexact, so the check waits up to 5 minutes and reports how late it was.
  4. The notice is pressed in the shade: the lock "Press and hold for 1 second" shows, the right answer opens the Dino Plus page.
  Fails when the notice never comes, when the tap opens no lock, or when the page does not follow the right answer. The restart is in trial-reminder-reboot.ps1.
#>
param([Parameter(Mandatory)][string]$Phone, [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

if ($App -ne 'dino') { throw 'trial-reminder runs on the Dino dev app only (RTST has no trial).' }
$package = Get-DevPackage $App
. (Join-Path $PSScriptRoot '_trial-reminder.ps1')

$MinutesAhead = 2
$NoticeWaitSeconds = 300      # the 2 minutes, plus 3 for an inexact alarm
$PlusPageId = 'StorePlusBack'
$HoldMs = 3600
$HoldAcross = 0.5             # the hold ring: half way across, 74% down
$HoldDown = 0.74

# The right answer: the Debug hook gate-solve arms it, a real hold on the ring gives it.
function Open-Gate([string]$AppPid) {
    Invoke-ReminderHook $AppPid 'gate-solve' @{} 'ok armed' | Out-Null
    $size = "$(Invoke-Adb $Phone @('shell', 'wm', 'size'))"
    $all = [regex]::Matches($size, '(\d+)x(\d+)')
    if ($all.Count -eq 0) { throw "Could not read the screen size: $size" }
    $last = $all[$all.Count - 1]   # an override size is printed after the physical one
    $x = [int]([int]$last.Groups[1].Value * $HoldAcross); $y = [int]([int]$last.Groups[2].Value * $HoldDown)
    Invoke-Adb $Phone @('shell', 'input', 'swipe', "$x", "$y", "$x", "$y", "$HoldMs") | Out-Null
    if (-not (Wait-LogMatch $Phone $package $AppPid 'HOOK gate-solve passed' $script:HookAnswerSeconds 0 'waiting for the lock to take the answer')) { throw 'The lock did not take the right answer.' }
}

$setLog = $null
try {
    $appPid = Initialize-ReminderApp
    $setLog = Start-SetPhaseLog
    Wait-NoForegroundService
    $dueMs = Set-ReminderAhead $appPid $MinutesAhead
    Stop-AppLikeTheSystem
    if ((Get-PhoneNowMs) -ge $dueMs) { throw 'The app was closed only after the reminder time; the notice was not tried with the app closed.' }
    Write-Host '   the app process is gone; waiting for the notice'
    $seen = Wait-ReminderNotice $dueMs $NoticeWaitSeconds

    Invoke-NoticeTap
    if (-not (Wait-ReminderLock)) { throw "The tap on the notice opened no grown-up lock in $($script:UiWaitSeconds) s; $(Format-ReminderLog)" }
    $livePid = Get-DevAppPid $Phone $package
    if (-not $livePid) { throw 'The lock shows but the app has no process.' }
    Open-Gate $livePid
    if (-not (Wait-PhoneNode { "$($_.Id)" -like "*$PlusPageId" } $script:UiWaitSeconds)) { throw "The right answer did not open the Dino Plus page in $($script:UiWaitSeconds) s; $(Format-ReminderLog)" }
    return (New-CheckResult $true "the notice came with the app closed, $($seen.LateSeconds) s after its time ($MinutesAhead min ahead); the tap opened the lock, then the Dino Plus page")
} finally { Save-SetPhaseLog $setLog 'trial-reminder'; Clear-Reminder }
