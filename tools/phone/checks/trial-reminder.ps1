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
$GateText = 'Press and hold for 1 second'
$PlusPageId = 'StorePlusBack'
$UiWaitSeconds = 45
$HoldMs = 3600
$HoldAcross = 0.5             # the hold ring: half way across, 74% down
$HoldDown = 0.74

# The first node that $Find picks from the screen, within the time; $null when none came.
function Wait-PhoneNode([scriptblock]$Find, [int]$WaitSeconds) {
    $deadline = (Get-Date).AddSeconds($WaitSeconds)
    $screensRead = 0
    $dumpError = ''
    $slotFreed = $false
    while ((Get-Date) -lt $deadline) {
        Assert-WithinBudget 'looking at the phone screen'
        try { $nodes = @(Read-UiNodes (Get-PhoneDumpXml $Phone -Quick)); $screensRead++ }
        catch {
            if ("$_" -notmatch 'UIDUMP-UNAVAILABLE') { throw }   # a moving screen has no dump: look again
            $nodes = @(); $dumpError = "$_"
            if (-not $slotFreed) { Clear-LeftoverDriver; $slotFreed = $true }   # once: a leftover driver is the other reason for no dump
        }
        $node = $nodes | Where-Object $Find | Select-Object -First 1
        if ($node) { return $node }
        Start-Sleep -Seconds 1
    }
    if ($screensRead -eq 0) { throw "The phone screen could not be read once in $WaitSeconds s, so nothing is known about the app: $dumpError" }
    return $null
}

function Invoke-NoticeTap {
    Invoke-Adb $Phone @('shell', 'cmd', 'statusbar', 'expand-notifications') | Out-Null
    $row = Wait-PhoneNode { $_.Text -eq $script:ReminderTitle } $UiWaitSeconds
    if (-not $row) { throw "The notice is posted but its title '$($script:ReminderTitle)' is not in the notification shade." }
    $at = Get-NodeCentre $row
    Invoke-Adb $Phone @('shell', 'input', 'tap', "$($at.X)", "$($at.Y)") | Out-Null
}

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
    if (-not (Wait-PhoneNode { "$($_.Text)".StartsWith($GateText) -or "$($_.Desc)".StartsWith($GateText) } $UiWaitSeconds)) { throw "The tap on the notice opened no grown-up lock in $UiWaitSeconds s; $(Format-ReminderLog)" }
    $livePid = Get-DevAppPid $Phone $package
    if (-not $livePid) { throw 'The lock shows but the app has no process.' }
    Open-Gate $livePid
    if (-not (Wait-PhoneNode { "$($_.Id)" -like "*$PlusPageId" } $UiWaitSeconds)) { throw "The right answer did not open the Dino Plus page in $UiWaitSeconds s; $(Format-ReminderLog)" }
    return (New-CheckResult $true "the notice came with the app closed, $($seen.LateSeconds) s after its time ($MinutesAhead min ahead); the tap opened the lock, then the Dino Plus page")
} finally { Save-SetPhaseLog $setLog 'trial-reminder'; Clear-Reminder }
