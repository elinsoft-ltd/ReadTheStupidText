# after: dino-launch
# Slice 598 item 14: the Playlists tab of the grown-ups' corner on the Windows head. Kids' shelf -> the real grown-up gate -> the Playlists tab (the rail's "Playlists") -> the built-in "All books on the shelf" card
# (the two test books picked in dino-launch are its two-book playlist) and NO lock-screen row (decision 22: the Windows head has none) -> its Play button -> the reading page in playlist mode -> its lock row ("Locked" once the gate's
# 30 seconds ran out) -> a click on Back does nothing: the reading page is still there and only the lock answers.
# No test bypass of the gate (Slice 188). Runs after dino-launch (shelf with the two test books, kids' mode).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 3 seconds'   # Gate_HoldDescription on the HoldRing
$HoldMs = 3500
$LockedText = 'Locked'
$LockWaitSec = 60                                 # the gate's 30 s plus the page's own second ticks

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Wait-VisibleId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Find-UiaVisibleById (Get-DinoWindow) $Id } $TimeoutSec $Failure
}

function Wait-VisibleName {
    param([string] $Name, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until { Find-UiaExact (Get-DinoWindow) $Name } $TimeoutSec $Failure
}

function Open-GateFromShelf {
    Enter-KidsShelf   # a tap on the lock locks an unlocked shelf (Slice 418)
    $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'
    if ($back) { Invoke-Uia $back }
    Invoke-Uia (Wait-VisibleId 'GalleryLock' 15 'FAIL the lock is not on the shelf')
    Wait-VisibleName $HoldRingName 15 'FAIL the gate did not open from the lock' | Out-Null
}

function Pass-Gate {
    $answer = [string](Invoke-GateHold -FindRing { Wait-VisibleName $HoldRingName 5 'FAIL no hold ring' } -PackageName $PackageName -HoldMs $HoldMs)
    $answerKey = Find-UiaExact (Get-DinoWindow) $answer 'Button'
    if ($answerKey) {
        Invoke-Uia $answerKey
    } else {
        foreach ($ch in $answer.ToCharArray()) {
            Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) ([string]$ch) 'Button' } 5 "FAIL no keypad key $ch")
            Start-Sleep -Milliseconds 300   # fixed-wait: one key press at a time on the digit pad
        }
        Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) 'OK' 'Button' } 5 'FAIL no OK key')
    }
    Wait-VisibleId 'LockChip' 15 'FAIL the shelf did not unlock after the gate' | Out-Null
    return $answer
}

function Open-PlaylistsTab {
    Invoke-Uia (Wait-VisibleId 'GalleryPlaylists' 5 'FAIL no Playlists tab in the rail')
    Wait-VisibleId 'PlaylistPlayall-books' 15 'FAIL the built-in "All books on the shelf" card has no Play button' | Out-Null
    if (Find-UiaVisibleById (Get-DinoWindow) 'PlaylistsLockScreenRow') { throw 'FAIL the Windows head shows a lock-screen row (decision 22: it has none)' }
}

function Test-ReadingLock {
    Invoke-Uia (Wait-VisibleId 'PlaylistPlayall-books' 5 'FAIL the Play button vanished')
    Wait-VisibleId 'ReadingPlaylistLock' 60 'FAIL the reading page did not open in playlist mode (no lock row)' | Out-Null
    Wait-Until { (Get-VisibleNames (Get-DinoWindow)) -contains $LockedText } $LockWaitSec 'FAIL the lock row never said Locked' | Out-Null
    $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'
    if ($back) { Invoke-Uia $back }
    Start-Sleep -Seconds 2   # fixed-wait: a Back that wrongly worked would need this long to show the shelf
    if (-not (Find-UiaVisibleById (Get-DinoWindow) 'ReadingPlaylistLock')) { throw 'FAIL Back left the locked reading page' }
}

Invoke-Check -ResultFile $ResultFile -Body {
    $log = @()
    try {
        Open-GateFromShelf;   $log += 'gate opened from the lock'
        $answer = Pass-Gate;  $log += "gate passed (answer $answer), shelf unlocked"
        Open-PlaylistsTab;    $log += 'Playlists tab -> the built-in card with Play, no lock-screen row'
        Test-ReadingLock;     $log += 'Play -> reading page with the lock -> Locked -> Back does nothing'
    } catch {
        $dump = Get-VisibleNames (Get-DinoWindow)
        throw ('[' + ($log -join ' | ') + '] ' + $_.Exception.Message + ' UI: ' + ($dump -join ' / '))
    }
    $log -join ' | '
}
