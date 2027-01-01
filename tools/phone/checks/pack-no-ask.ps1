# check: Apps=dino EstimateSeconds=420 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  pack-no-ask: does opening a Dino book ask for its missing sound pack, and does the book then read with its voice? (Slice 720 D1)
.DESCRIPTION
  Makes three states one at a time on the dev app, each in a fresh process against the Debug test store (nothing is downloaded from the real store while a cause runs):
    cause 2: the book's recorded version is behind the store and its update cannot install (a pack of another language needs a newer reader); the sv pack is missing.
    cause 4: the English book read in English with no en pack on the phone.
    cause 5: the sv pack's download was started and then cancelled by the app itself (the language left the list), not by a grown-up's Cancel; the language is then chosen again.
  In each state the book is opened and read, another book is opened, and after the 30 s the app leaves between two tries for one book it is opened and read again.
  Printed per cause and per opening: a premade_audio:no_pack fallback or not, a pack asked for or not, installed or not, voice or not; and whether the reopen repaired it.
  PASS = for every cause run, a pack is asked for and the book reads with its voice, at the first opening or at the reopening.
  FAIL = the state was made and that did not happen. NOT REACHED: <why> = the state or an opening could not be made, so nothing is said about the app; it does not pass either, and the next cause still runs.
  One cause only: -Cause 2 (or 4, 5, '2,5'), or through run-checks: $env:PACK_NO_ASK_CAUSE = '2'.
  Puts back at the end: the reading languages, the app language en, and every pack it removed (fetched again from the real store). The book's lowered version heals with the app's own update run.
  Dino only; the dev app only.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [string]$Cause = $env:PACK_NO_ASK_CAUSE,
    [string]$Book = 'gingerbread-man',      # a bundled test book with sv and fa translations
    [string]$OtherBook = 'the-tortoise-and-the-hare',   # a bundled book, by its title: open-book does not know the test store's stem tortoise-and-hare
    [int]$ReadSeconds = 15,
    [int]$RunSeconds = 60,
    [int]$FetchSeconds = 90
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')
. (Join-Path $PSScriptRoot '_packnoask.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'sound packs exist in Dino Reader only.') }
$causes = @(Resolve-PackCauses $Cause)

$mainLanguage = 'en'
$sideLanguage = 'sv'
$blockerLanguage = 'fa'
$blockerSchema = '99'                 # above any reader schema the app will have, so the book's update cannot install
$repairPauseSeconds = 32              # PackRepair leaves 30 s between two openings of one book
$restoreSeconds = 240                 # the restore has its own time: it runs even when the budget is spent
$state = @{ Pid = $null; Packs = $null; Sides = $null }
$launchRunEnd = "\[AudioPack\] shelf audio ${mainLanguage}: (nothing to fetch|finished|run ended|run failed)"

function Invoke-Hook([string]$Command, [hashtable]$HookArgs, [string]$Answer, [int]$Seconds = $script:HookAnswerSeconds) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $match = Wait-LogMatch $Phone $package $state.Pid "HOOK $Command ($Answer|failed|fault)" $Seconds $sent "waiting for the $Command hook"
    if (-not $match) { throw "No 'HOOK $Command' answer within $Seconds s." }
    if ($match.Line -notmatch "HOOK $Command $Answer") { throw "$Command did not work: $(($match.Line -split 'RTST-TEST: ')[-1].Trim())" }
    return @{ Sent = $sent; Line = $match.Line }
}

function Wait-State([string]$Pattern, [double]$After, [string]$What, [int]$Seconds = $RunSeconds) {
    $match = Wait-LogMatch $Phone $package $state.Pid $Pattern $Seconds $After "waiting until $What"
    if (-not $match) { throw "no sign within $Seconds s that $What." }
    return $match.Time
}

function Start-App {
    $state.Pid = Start-DevAppWithHook $Phone $package
    if (-not (Wait-LogMatch $Phone $package $state.Pid 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
}

function Get-InstalledPacks {
    $packs = Read-InstalledPacksAnswer (Invoke-Hook 'installed-packs' @{ id = $Book } 'ok').Line
    if (-not $packs) { throw 'The installed-packs answer could not be read.' }
    return $packs
}

# Remembers what the phone held before the first change, then points the app at the test store.
function Start-Cause {
    Start-App
    if (-not $state.Packs) {
        $state.Packs = Get-InstalledPacks
        Write-Host "   before: packs of $Book on the phone: $(if ($state.Packs.Codes.Count) { $state.Packs.Codes -join ', ' } else { 'none' })"
    }
    # A run of the launch itself would answer for the check's own run; one that is still busy after the wait is only slower.
    Wait-LogMatch $Phone $package $state.Pid $launchRunEnd $RunSeconds 0 'waiting for the sound run of the launch to end' | Out-Null
    Invoke-Hook 'test-store' @{ mode = 'ok' } 'ok' | Out-Null
}

function Set-StorySides([string]$Sides, [string]$Pick) {
    $answer = Invoke-Hook 'story-sides' @{ lang = $Sides; pick = $Pick } 'ok'
    if (-not $state.Sides) { $state.Sides = Read-StorySidesBefore $answer.Line }
    return $answer
}

function Remove-Pack([string]$Language) { Invoke-Hook 'remove-audio-pack' @{ id = $Book; lang = $Language } 'ok' | Out-Null }

function Set-ListedPack([string]$Language) { Invoke-Hook 'list-audio-pack' @{ id = $Book; lang = $Language } 'ok' 60 | Out-Null }

function Set-TextBehind {
    Set-StorySides 'none' $mainLanguage | Out-Null
    Invoke-Hook 'set-language' @{ lang = $sideLanguage } 'ok' | Out-Null
    Set-StorySides 'none' $sideLanguage | Out-Null
    Invoke-Hook 'install-audio-pack' @{ id = $Book; lang = $blockerLanguage; version = '9999' } 'ok' 60 | Out-Null
    Invoke-Hook 'store-pack-schema' @{ id = $Book; lang = $blockerLanguage; schema = $blockerSchema } 'ok' | Out-Null
    Set-ListedPack $sideLanguage
    Remove-Pack $sideLanguage
    $seeded = Invoke-Hook 'seed-old-book' @{ id = $Book } 'ok' 60
    # Either line proves the update did not install; an app that no longer holds the packs back (Slice 720 D3) writes only the first, and may fetch the sv pack in this run, so the pack is removed again.
    $seededId = if ($seeded.Line -match 'HOOK seed-old-book ok (\S+)') { $Matches[1] } else { throw "seed-old-book gave no book id: $($seeded.Line)" }   # the app's log names a book by the first 8 characters of its id (bee62232), not by the test stem
    $behindAt = Wait-State ('book_update skipped_schema|have older text than the store.*' + [regex]::Escape($seededId.Substring(0, [Math]::Min(8, $seededId.Length)))) $seeded.Sent 'the update of the book is refused and its text is behind'
    Wait-State "\[AudioPack\] shelf audio ${sideLanguage}: (nothing to fetch|finished|run ended|run failed)" $behindAt 'the sv run ended' | Out-Null
    Remove-Pack $sideLanguage
    return $sideLanguage
}

function Set-NoEnglishPack {
    Set-StorySides 'none' $mainLanguage | Out-Null
    Set-ListedPack $mainLanguage
    $run = Invoke-Hook 'shelf-audio' @{ lang = $mainLanguage } 'started'   # the app reads the test store's listing, so it knows the en pack exists
    Wait-State $launchRunEnd $run.Sent 'the en run ended' | Out-Null
    Remove-Pack $mainLanguage
    return $mainLanguage
}

function Set-CancelledDownload {
    Set-StorySides $sideLanguage $sideLanguage | Out-Null
    Set-ListedPack $sideLanguage
    Remove-Pack $sideLanguage
    Invoke-Hook 'force-pack-failure' @{ mode = 'stall' } 'ok' | Out-Null
    $run = Invoke-Hook 'shelf-audio' @{ lang = $sideLanguage } 'started'
    Wait-State "\[AudioPack\] pack \S+/${sideLanguage} v\d+: Debug failure forced \(Stall\)" $run.Sent 'the sv download is under way' | Out-Null
    $left = Set-StorySides 'none' $mainLanguage   # the language leaves the list: the app stops its own run
    Wait-State "\[AudioPack\] (pack \S+/${sideLanguage} v\d+: cancelled|shelf audio ${sideLanguage}: run ended by cancel)" $left.Sent 'the app cancelled the sv download' | Out-Null
    Wait-State "shelf audio ${sideLanguage}: language removed, run stopped" $left.Sent 'the app stopped the sv run because the language left the list' | Out-Null
    # A grown-up's Cancel is saved and is meant to hold; this cause is about the app's own cancel only.
    if (@(Get-PidLog $Phone $state.Pid $run.Sent | Where-Object { $_ -match "shelf audio ${sideLanguage}: cancelled by the grown-up" }).Count) { throw 'the sv download was cancelled by the grown-up Cancel, not by the app.' }
    Invoke-Hook 'force-pack-failure' @{ mode = 'off' } 'ok' | Out-Null
    Set-StorySides $sideLanguage $sideLanguage | Out-Null
    return $sideLanguage
}

function Open-Book([string]$Id, [bool]$Play) {
    $hookArgs = @{ id = $Id; page = '1' }
    if ($Play) { $hookArgs.play = '1' }
    return (Invoke-Hook 'open-book' $hookArgs 'opened' 60).Sent
}

# Opens the book, lets it read, prints at once what happened (the next app start clears the log) and returns it. Ends early once a voice is heard.
function Read-OpenFacts([string]$Language, [string]$Opening) {
    $sent = Open-Book $Book $true
    $until = (Get-Date).AddSeconds($ReadSeconds)
    do {
        Assert-WithinBudget 'reading the opened book'
        Start-Sleep -Milliseconds 1000
        $facts = Get-PackOpenFacts (Get-PidLog $Phone $state.Pid $sent) $Language
    } while (-not $facts.Voice -and (Get-Date) -lt $until)
    Write-Host "   $Opening [$(Format-PackOpen $facts)]"
    if (-not $facts.Voice -and -not $facts.Silent) { throw "$Opening`: the book opened but read nothing in $ReadSeconds s: no clip and no silent piece in the log." }
    return $facts
}

function Wait-RepairPause([datetime]$OpenedAt) {
    while ((Get-Date) -lt $OpenedAt.AddSeconds($repairPauseSeconds)) {
        Assert-WithinBudget 'waiting out the pause between two openings of one book'
        Start-Sleep -Seconds 1
    }
}

# Makes the state of one cause, in a fresh process, and returns the language whose pack is missing.
function Set-CauseState([string]$Id) {
    Start-Cause
    $language = switch ($Id) { '2' { Set-TextBehind } '4' { Set-NoEnglishPack } '5' { Set-CancelledDownload } }
    if ((Get-InstalledPacks).Codes -contains $language) { throw "the $language pack is on the phone before the book opens." }
    return $language
}

# The verdict of one cause. Whatever stops it is a NOT REACHED for this cause only, except the end of the time budget, which ends the check.
function Invoke-Cause([string]$Id) {
    Write-Host "   cause ${Id}: $($script:PackCauseNames[$Id])"
    $first = $null
    try {
        $language = Set-CauseState $Id
        $first = Read-OpenFacts $language 'first open'
        $firstEnd = Get-Date
        Open-Book $OtherBook $false | Out-Null
        Wait-RepairPause $firstEnd
        $verdict = Get-PackCauseVerdict $Id $first (Read-OpenFacts $language 'reopen')
    } catch {
        $why = $_.Exception.Message
        if ($why.StartsWith($script:BudgetExceededPrefix)) { throw }
        $verdict = Get-PackCauseNotReached $Id $why $first
    }
    Write-Host "   $($verdict.Detail)"
    return $verdict
}

# Returns the packs that could not be put back. A fresh process reads the real store again (the test store and the forced states live in the process).
function Restore-Phone {
    Start-App
    foreach ($language in $blockerLanguage, $sideLanguage, $mainLanguage) { Remove-Pack $language }
    Invoke-Hook 'set-language' @{ lang = $mainLanguage } 'ok' | Out-Null
    if ($state.Sides) { Set-StorySides $state.Sides.Sides $state.Sides.Pick | Out-Null }
    $missing = @()
    foreach ($language in @($blockerLanguage, $sideLanguage, $mainLanguage | Where-Object { $state.Packs.Codes -contains $_ })) {
        try { Invoke-Hook 'fetch-audio-pack' @{ id = $Book; lang = $language } 'ok' $FetchSeconds | Out-Null } catch { $missing += "$language ($($_.Exception.Message))" }
    }
    return $missing
}

$verdicts = @()
$restoreProblem = ''
try {
    foreach ($id in $causes) { $verdicts += Invoke-Cause $id }
} finally {
    $deadline = Get-ActiveDeadline
    try {
        if ($state.Packs) {
            Set-CheckDeadline (Get-Date).AddSeconds($restoreSeconds)
            $missing = @(Restore-Phone)
            if ($missing.Count) { $restoreProblem = "packs not put back: $($missing -join '; ')" }
        }
        Stop-DevApp $Phone $package
    } catch { $restoreProblem = "the dev app was not fully put back: $($_.Exception.Message)" } finally { Set-CheckDeadline $deadline }
    if ($restoreProblem) { Write-Host "   WARNING: $restoreProblem" }
}
$passed = @($verdicts | Where-Object { -not $_.Passed }).Count -eq 0
$detail = (@($verdicts | ForEach-Object { $_.Detail }) + @($restoreProblem | Where-Object { $_ })) -join ' | '
return (New-CheckResult $passed $detail)
