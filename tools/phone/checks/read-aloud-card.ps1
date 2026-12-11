# check: Apps=dino EstimateSeconds=360 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  read-aloud-card: the read-aloud media card of Slice 477 (notification + MediaSession of ReadAloudService) appears, answers Pause and Play, and goes away when the read is left or the app is killed.
.DESCRIPTION
  Dino dev app, English, the test book `three-little-pigs` with silent beats (no audio pack: the beats are what Doze froze; it reads for about 200 s at 1x, so the book is still playing for steps 1-2).
  Nothing is changed on the phone but the power key (screen off, then woken again in a finally) and stay_on_while_plugged_in: while charging it keeps the screen on after the power key, so it is put to 0 for step 2 and
  the value read at the start is written back in the same finally (the S21 run of 2026-12-10 stayed Awake with it at 7). The network and every other setting are never touched. Each step prints a `PASS step ...` line.
  1. `open-book id=three-little-pigs page=1 play=1` -> `[ReadAloud] service foreground` is logged; `dumpsys notification --noredact` holds a record on channel read_aloud whose title is the book's
     ("The Three Little Pigs", -ExpectTitle) and which offers a "Pause" action (-PauseLabel). Loading: the first record seen while the log shows `card Loading` but no `card Playing` yet must NOT offer Pause;
     a read that is already Playing at the first look is reported "Loading not observed" (not a failure). `dumpsys media_session` holds a session of the package in PlaybackState 3 (playing) or 6 (buffering).
  2. The screen is switched off (power key, `mWakefulness` must read Asleep), then the media key PAUSE (`input keyevent 127`) is sent: `[ReadAloud] lock-screen pause` is logged, the session goes to state 2 and the
     notification offers "Play" (-PlayLabel) and no Pause; media key PLAY (126): `[ReadAloud] lock-screen play`, state 3, "Pause" again. The screen is woken (keyevent 224) afterwards.
  3. Leaving the book (BACK): within -OffSeconds the notification of the channel and the media session of the package are both gone, and `[ReadAloud] service off` is logged.
  4. Quick leave: open-book again and BACK as soon as `HOOK open-book opened` is logged; for -QuietSeconds after that no card, no media session (a service started late by the leaving read would show one).
  5. Killed while paused: open-book, wait for the card, media key PAUSE (paused card on screen), then `am force-stop` of the dev app: no notification and no media session remain. A swipe from recents is NOT driven
     here (SystemUI is not scripted); force-stop is the process-kill case, and the swipe stays an owner/device step.
  Passes when every step holds. The dump formats are read by pattern and not yet confirmed on the S21: a failure names the record excerpt or the session block, so the first run settles the patterns.
  To see it fail against the old behaviour: on origin/main nothing writes `[ReadAloud] service foreground` and there is no read_aloud notification or media session, so step 1 fails.
  Estimate 360 s = about 40 s start-up + step 1 (about 20 s) + step 2 (about 40 s) + step 3 (about 25 s) + step 4 (about 35 s) + step 5 (about 60 s), with margin; the run stays under 8 minutes.
  Run it ALONE: `run-checks.ps1 -App dino -Checks read-aloud-card` (add -Serial/-ConnectAddress as for any run).
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [string]$Book = 'three-little-pigs',
    [string]$ExpectTitle = 'The Three Little Pigs',
    [string]$PauseLabel = 'Pause',
    [string]$PlayLabel = 'Play',
    [int]$CardSeconds = 30,
    [int]$OffSeconds = 20,
    [int]$QuietSeconds = 12
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')
. (Join-Path $PSScriptRoot '_readaloud.ps1')

$package = Get-DevPackage $App
$script:KeyBack = '4'
$script:KeyPower = '26'
$script:KeyWakeup = '224'
$script:KeyMediaPlay = '126'
$script:KeyMediaPause = '127'

function Get-Cards { return @(Get-ReadAloudRecords @(Invoke-Adb $Phone @('shell', 'dumpsys notification --noredact')) $package) }
function Get-Session { return (Get-MediaSessionState @(Invoke-Adb $Phone @('shell', 'dumpsys media_session')) $package) }
function Send-Key([string]$Code) { Invoke-Adb $Phone @('shell', 'input', 'keyevent', $Code) | Out-Null }
function Get-LogText { return ((Get-PidLog $Phone $script:AppPid) -join "`n") }

# Polls until $Test (a scriptblock returning a truthy value) holds or $Seconds pass; returns the last value ($null/false on timeout).
function Wait-Until([string]$What, [int]$Seconds, [scriptblock]$Test) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    do {
        Assert-WithinBudget $What
        $value = & $Test
        if ($value) { return $value }
        Start-Sleep -Milliseconds 700
    } while ((Get-Date) -lt $deadline)
    return $null
}

# One look at the card + session: Labels of the newest card record ($null when none), the session's state ($null when none), the record's excerpt for a failure.
function Get-CardView {
    $cards = Get-Cards
    $card = $cards | Select-Object -Last 1
    $session = Get-Session
    [pscustomobject]@{
        Card = $card
        Labels = $(if ($card) { @(Get-RecordActionLabels $card.Raw) } else { @() })
        Session = $session
        Excerpt = $(if ($card) { Format-NotificationRecordExcerpt $card.Raw 500 } else { 'no read_aloud notification' })
    }
}

function Test-Offers($View, [string]$Label) { return ($View.Card -and ($View.Labels -contains $Label)) }
function Fail([string]$Step, [string]$Why) { return (New-CheckResult $false "step ${Step}: $Why") }

function Open-BookPlaying {
    $sent = Send-DevHook $Phone $App 'open-book' @{ id = $Book; page = '1'; play = '1' }
    $opened = Wait-LogMatch $Phone $package $script:AppPid 'HOOK open-book (opened|failed|fault)' $script:HookAnswerSeconds $sent 'waiting for the app to open the book'
    if (-not $opened -or $opened.Line -notmatch $script:BookOpenedPattern) { throw "the book '$Book' did not open: $(if ($opened) { $opened.Line.Trim() } else { 'no HOOK open-book line in 30 s' })" }
    return $sent
}

# Step 1: the card appears with the title, Pause (not while loading) and a playing/buffering session.
function Test-CardAppears {
    $script:LoadingSeen = $null   # a scriptblock run by Wait-Until has its own scope, so the first-look state is kept in script scope
    $view = Wait-Until 'waiting for the read-aloud card' $CardSeconds {
        $v = Get-CardView
        if ($null -eq $script:LoadingSeen -and $v.Card) {
            $log = Get-LogText
            $loading = $log -match '\[ReadAloud\] card Loading' -and $log -notmatch '\[ReadAloud\] card Playing'
            $script:LoadingSeen = $loading
            if ($loading -and (Test-Offers $v $PauseLabel)) { $script:LoadingProblem = "the first card was seen while Loading (no 'card Playing' logged yet) but it offers $PauseLabel" }
        }
        if ((Test-Offers $v $PauseLabel) -and $v.Session.Found) { $v }
    }
    if (-not $view) { $last = Get-CardView; return @{ Problem = "no card with a '$PauseLabel' action and a media session within $CardSeconds s (card: $($last.Excerpt); session found: $($last.Session.Found))" } }
    $titleProblem = Get-CardTitleProblem $view.Card.Title $ExpectTitle
    if ($titleProblem) { return @{ Problem = "$titleProblem ($($view.Excerpt))" } }
    if ($script:LoadingProblem) { return @{ Problem = $script:LoadingProblem } }
    if ($view.Session.State -notin $script:PlaybackStatePlaying, $script:PlaybackStateBuffering) { return @{ Problem = "the media session state is $($view.Session.State), expected 3 (playing) or 6 (buffering): $($view.Session.Block.Substring(0, [math]::Min(400, $view.Session.Block.Length)))" } }
    if (-not ((Get-LogText) -match '\[ReadAloud\] service foreground')) { return @{ Problem = "the card shows but '[ReadAloud] service foreground' was never logged" } }
    return @{ Problem = $null; Note = "title '$($view.Card.Title)', actions [$($view.Labels -join ', ')], session state $($view.Session.State), loading: $(if ($script:LoadingSeen) { 'no Pause while loading' } else { 'Loading not observed' })" }
}

# Step 2: Pause then Play through the media keys, with the screen off.
function Test-LockPausePlay {
    Send-Key $script:KeyPower
    $asleep = Wait-Until 'waiting for the screen to switch off' 10 { (Get-PowerState $Phone).Wakefulness -in @('Asleep', 'Dozing') }
    if (-not $asleep) { return @{ Problem = "the power key did not put the screen to sleep (mWakefulness is '$((Get-PowerState $Phone).Wakefulness)'): the lock-screen step cannot be proven" } }
    Send-Key $script:KeyMediaPause
    $paused = Wait-Until 'waiting for the paused card' 15 { $v = Get-CardView; if ($v.Session.State -eq $script:PlaybackStatePaused -and (Test-Offers $v $PlayLabel)) { $v } }
    if (-not $paused) { $v = Get-CardView; return @{ Problem = "after media key PAUSE the session is $($v.Session.State) (expected 2) and the card offers [$($v.Labels -join ', ')] (expected $PlayLabel): $($v.Excerpt)" } }
    if ($paused.Labels -contains $PauseLabel) { return @{ Problem = "the paused card still offers ${PauseLabel}: $($paused.Excerpt)" } }
    if (-not ((Get-LogText) -match '\[ReadAloud\] lock-screen pause')) { return @{ Problem = "no '[ReadAloud] lock-screen pause' line: the media key did not reach the reading page (another app's media session may hold the key)" } }
    Send-Key $script:KeyMediaPlay
    $playing = Wait-Until 'waiting for the playing card' 15 { $v = Get-CardView; if ($v.Session.State -in $script:PlaybackStatePlaying, $script:PlaybackStateBuffering -and (Test-Offers $v $PauseLabel)) { $v } }
    if (-not $playing) { $v = Get-CardView; return @{ Problem = "after media key PLAY the session is $($v.Session.State) (expected 3) and the card offers [$($v.Labels -join ', ')] (expected $PauseLabel): $($v.Excerpt)" } }
    if (-not ((Get-LogText) -match '\[ReadAloud\] lock-screen play')) { return @{ Problem = "no '[ReadAloud] lock-screen play' line after media key PLAY" } }
    return @{ Problem = $null }
}

# Steps 3-5 helper: card and session are both gone.
function Test-CardGone { $v = Get-CardView; return (-not $v.Card -and -not $v.Session.Found) }

$script:AppPid = Start-DevAppWithHook $Phone $package 'skip-first-run' 'en'
if (-not (Wait-LogMatch $Phone $package $script:AppPid 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
$notes = @()
function Write-StepPass([string]$Text) { Write-Host "   PASS step $Text" }
$stayOnOriginal = "$(Invoke-Adb $Phone @('shell', 'settings', 'get', 'global', 'stay_on_while_plugged_in'))".Trim()
if ($stayOnOriginal -notmatch '^\d+$') { throw "stay_on_while_plugged_in reads '$stayOnOriginal', not a number: it cannot be put back, so it is not changed" }
try {
    # 1
    Open-BookPlaying | Out-Null
    $one = Test-CardAppears
    if ($one.Problem) { return (Fail '1 (card appears)' $one.Problem) }
    $notes += "1 card ok ($($one.Note))"; Write-StepPass "1 card appears: $($one.Note)"
    # 2: while charging, stay_on_while_plugged_in keeps the screen on after the power key, so it is 0 for this step only (the original is put back in the finally)
    Start-DeviceRestore $Phone $package (Get-PackageUid $Phone $package) $script:DeviceRestoreSeconds
    $script:HealStarted = $true
    Invoke-Adb $Phone @('shell', 'settings', 'put', 'global', 'stay_on_while_plugged_in', '0') | Out-Null
    Write-Host "   stay_on_while_plugged_in $stayOnOriginal -> 0 for the lock step"
    $two = Test-LockPausePlay
    if ($two.Problem) { return (Fail '2 (lock-screen Pause/Play)' $two.Problem) }
    $notes += '2 pause/play ok'; Write-StepPass '2 lock-screen Pause/Play (screen Asleep)'
}
finally {
    Invoke-Adb $Phone @('shell', 'settings', 'put', 'global', 'stay_on_while_plugged_in', $stayOnOriginal) | Out-Null
    Write-Host "   stay_on_while_plugged_in put back to $stayOnOriginal"
    Send-Key $script:KeyWakeup   # the screen is never left off
    if ($script:HealStarted) { $null = Stop-DeviceRestore $Phone $package }
}
# 3
Send-Key $script:KeyBack
if (-not (Wait-Until 'waiting for the card to go after leaving the book' $OffSeconds { Test-CardGone })) { $v = Get-CardView; return (Fail '3 (leave removes the card)' "still there $OffSeconds s after BACK: card [$($v.Excerpt)], session found $($v.Session.Found)") }
if (-not ((Get-LogText) -match '\[ReadAloud\] service off')) { return (Fail '3 (leave removes the card)' "the card is gone but '[ReadAloud] service off' was never logged (the page may not have been left: BACK went elsewhere)") }
$notes += '3 leave ok'; Write-StepPass '3 leave removes the card'
# 4
Open-BookPlaying | Out-Null
Send-Key $script:KeyBack
$quietUntil = (Get-Date).AddSeconds($QuietSeconds)
while ((Get-Date) -lt $quietUntil) {
    Assert-WithinBudget 'watching that a quick leave leaves no card'
    $v = Get-CardView
    if ($v.Card -or $v.Session.Found) { return (Fail '4 (quick leave)' "a card or media session stands after a quick leave: card [$($v.Excerpt)], session found $($v.Session.Found)") }
    Start-Sleep -Seconds 2
}
$notes += '4 quick leave ok'; Write-StepPass '4 quick leave'
# 5
Open-BookPlaying | Out-Null
$five = Wait-Until 'waiting for the card before the kill' $CardSeconds { $v = Get-CardView; if ((Test-Offers $v $PauseLabel) -and $v.Session.Found) { $v } }
if (-not $five) { return (Fail '5 (kill while paused)' "no card to start from within $CardSeconds s") }
# the media key only reaches the session with the screen off (as in step 2): stay_on is 0 for this pause only, then put back
Invoke-Adb $Phone @('shell', 'settings', 'put', 'global', 'stay_on_while_plugged_in', '0') | Out-Null
try {
    Send-Key $script:KeyPower
    if (-not (Wait-Until 'waiting for the screen to switch off' 10 { (Get-PowerState $Phone).Wakefulness -in @('Asleep', 'Dozing') })) { return (Fail '5 (kill while paused)' 'the power key did not put the screen to sleep') }
    Send-Key $script:KeyMediaPause
    $pausedFive = Wait-Until 'waiting for the paused card before the kill' 15 { $v = Get-CardView; if ((Test-Offers $v $PlayLabel) -and $v.Session.State -eq $script:PlaybackStatePaused) { $v } }
}
finally {
    Invoke-Adb $Phone @('shell', 'settings', 'put', 'global', 'stay_on_while_plugged_in', $stayOnOriginal) | Out-Null
    Send-Key $script:KeyWakeup
}
if (-not $pausedFive) {
    $v = Get-CardView
    $lines = ((Get-LogText) -split "`n" | Where-Object { $_ -match '\[ReadAloud\]' } | Select-Object -Last 25) -join ' | '
    return (Fail '5 (kill while paused)' "the card did not reach Paused before the kill: session $($v.Session.State), card [$($v.Excerpt)], log: $lines")
}
Stop-DevApp $Phone $package
if (-not (Wait-Until 'waiting for the card to go after the kill' 15 { Test-CardGone })) { $v = Get-CardView; return (Fail '5 (kill while paused)' "after force-stop a card or session remains: card [$($v.Excerpt)], session found $($v.Session.Found)") }
$notes += '5 force-stop ok (swipe from recents not driven)'; Write-StepPass '5 force-stop while paused'
return (New-CheckResult $true ($notes -join '; '))
