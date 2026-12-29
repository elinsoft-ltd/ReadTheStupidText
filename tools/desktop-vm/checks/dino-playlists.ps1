# after: dino-launch
# Slice 598 item 14: the Playlists tab of the grown-ups' corner on the Windows head. Kids' shelf -> the real grown-up gate -> the Playlists tab (the rail's "Playlists") -> the built-in "All books on the shelf" card
# (the two test books picked in dino-launch are its two-book playlist) and NO lock-screen row (decision 22: the Windows head has none) -> its Play button -> the reading page in playlist mode -> its lock row ("Locked" once the gate's
# 30 seconds ran out) -> a click on Back does nothing: the reading page is still there and only the lock answers.
# Slice 765: the lock is found by its two accessible names (UI Automation never lists the id ReadingPlaylistLock), and a clean-up always leaves the app on the kids' shelf, locked, for the next check.
# No test bypass of the gate (Slice 188). Runs after dino-launch (shelf with the two test books, kids' mode).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the HoldRing
$HoldMs = 3500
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

function Submit-GateAnswer {
    # Holds the ring and answers: leaves the gate to its own result (the shelf unlocks, or the reading page's lock does).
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
    return $answer
}

function Pass-Gate {
    $answer = Submit-GateAnswer
    Wait-VisibleId 'LockChip' 15 'FAIL the shelf did not unlock after the gate' | Out-Null
    return $answer
}

function Open-PlaylistsTab {
    Invoke-Uia (Wait-VisibleId 'GalleryPlaylists' 5 'FAIL no Playlists tab in the rail')
    Wait-VisibleId 'PlaylistPlayall-books' 15 'FAIL the built-in "All books on the shelf" card has no Play button' | Out-Null
    if (Find-UiaVisibleById (Get-DinoWindow) 'PlaylistsLockScreenRow') { throw 'FAIL the Windows head shows a lock-screen row (decision 22: it has none)' }
}

function Find-ReadingLock {
    # The reading page's lock row by its accessible name ($script:LockedLockName / $script:UnlockedLockName in _lib.ps1), else nothing. Get-VisibleNames returns 'Type:Name' strings: never compare a bare name with them.
    param([Parameter(Mandatory)] [string] $Name)
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { return $null }
    # The shelf's and corner's own lock (GalleryLock) carries the same two names: it is never the reading page's lock.
    $all = $w.FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($e in $all) {
        try {
            if ($e.Current.Name -cne $Name -or $e.Current.AutomationId -ceq 'GalleryLock' -or $e.Current.BoundingRectangle.IsEmpty) { continue }
            if (-not (Test-InsideToolTip $e)) { return $e }
        } catch { continue }
    }
    return $null
}

function Test-ReadingLock {
    Invoke-Uia (Wait-VisibleId 'PlaylistPlayall-books' 5 'FAIL the Play button vanished')
    Wait-Until { (Find-ReadingLock $script:UnlockedLockName) -or (Find-ReadingLock $script:LockedLockName) } 60 'FAIL the reading page did not open in playlist mode (no lock row, by either accessible name)' | Out-Null
    Wait-Until { Find-ReadingLock $script:LockedLockName } $LockWaitSec "FAIL the lock row never said '$($script:LockedLockName)'" | Out-Null
    $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'
    if ($back) { Invoke-Uia $back }   # ReadingBack has no Invoke pattern: this is a mouse click on the hidden Back. Since Slice 769 the locked page excludes it from the accessibility tree, so the lookup may find nothing: then there is nothing to click and the Back stage below still asserts the page stays
    Start-Sleep -Seconds 2   # fixed-wait: a Back that wrongly worked would need this long to show the shelf
    if (-not (Find-UiaVisibleById (Get-DinoWindow) 'ReadingPlaylistLine')) { throw 'FAIL Back left the locked reading page (no ReadingPlaylistLine)' }
    if (-not (Find-ReadingLock $script:LockedLockName)) { throw 'FAIL the lock row no longer says Locked after the click on Back' }
}

function Restore-KidsShelf {
    # Clean-up, run after a pass and after a failure: leave the app on the kids' shelf, locked, as the next check expects. Does nothing when the app is not running or is on the locked shelf already.
    if (-not (Get-AppWindows 'DinoReader.App')) { return 'app not running, nothing to clean up' }
    if (Test-LockedShelfShown (Get-DinoWindow)) { return 'already on the locked shelf' }
    $steps = @()
    $onReading = [bool](Find-UiaVisibleById (Get-DinoWindow) 'ReadingPlaylistLine')   # the reading page only: the corner's own lock has the same names
    if ($onReading) {
        $locked = Find-ReadingLock $script:LockedLockName
        if ($locked) {
            Invoke-Uia $locked
            Wait-VisibleName $HoldRingName 15 'FAIL clean-up: the gate did not open from the reading page lock' | Out-Null
            Submit-GateAnswer | Out-Null
            Wait-Until { Find-ReadingLock $script:UnlockedLockName } 15 'FAIL clean-up: the reading page did not unlock after the gate' | Out-Null
            $steps += 'gate passed on the reading page'
        }
        Invoke-Uia (Wait-VisibleId 'ReadingBack' 10 'FAIL clean-up: no Back button on the reading page')
        Wait-Until { (Test-UnlockedCornerShown (Get-DinoWindow)) -or (Test-LockedShelfShown (Get-DinoWindow)) } 15 'FAIL clean-up: Back did not return to the corner or the shelf' | Out-Null   # the 30 s auto-lock may have run already
        $steps += 'Back to the corner'
    }
    Enter-KidsShelf   # a tap on the lock locks an unlocked corner; does nothing when it is locked already
    Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 15 'FAIL clean-up: the kids shelf is not locked' | Out-Null
    $steps += 'shelf locked'
    return ($steps -join ', ')
}

Invoke-Check -ResultFile $ResultFile -Body {
    $log = @()
    $failure = $null
    try {
        Open-GateFromShelf;   $log += 'gate opened from the lock'
        $answer = Pass-Gate;  $log += "gate passed (answer $answer), shelf unlocked"
        Open-PlaylistsTab;    $log += 'Playlists tab -> the built-in card with Play, no lock-screen row'
        Test-ReadingLock;     $log += 'Play -> reading page with the lock -> Locked -> Back does nothing'
    } catch {
        $failure = $_.Exception.Message
        try { $failure += ' UI: ' + ((Get-VisibleNames (Get-DinoWindow)) -join ' / ') } catch { $failure += ' (no UI dump: ' + $_.Exception.Message + ')' }
    }
    $cleanupFailure = $null
    try { $log += 'clean-up: ' + (Restore-KidsShelf) } catch { $cleanupFailure = $_.Exception.Message }
    if ($failure) {
        $more = if ($cleanupFailure) { " -- the clean-up failed too: $cleanupFailure" } else { '' }
        throw ('[' + ($log -join ' | ') + '] ' + $failure + $more)
    }
    if ($cleanupFailure) { throw ('[' + ($log -join ' | ') + '] ' + $cleanupFailure) }
    $log -join ' | '
}
