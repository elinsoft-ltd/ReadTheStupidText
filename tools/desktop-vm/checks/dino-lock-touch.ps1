# after: dino-launch
# Slice 774 part A: on the Windows head one unlock lasts the visit. Kids' shelf -> the real grown-up gate (no override) -> the Store tab opens -> after more than 2 minutes with no touch at all (the old Store time) the Settings tab
# opens with no question and the unlock chip is still there -> minimising the window and bringing it back leaves the shelf locked (only minimising or closing is the background on Windows; switching to another window does not lock).
# Needs the window wide enough for the rail (the VM's default 1280 wide is). No test bypass of the gate (Slice 188). Runs after dino-launch (shelf with the two test books, kids' mode).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 1 second'   # Gate_HoldDescription on the HoldRing
$HoldMs = 3500
$LongWaitSec = 130                                # longer than 2 minutes, the old Store time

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
}

function Set-WindowState {
    param([string] $State)   # Minimized or Normal
    $pattern = (Get-DinoWindow).GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern)
    $pattern.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::$State)
    Start-Sleep -Seconds 2   # fixed-wait: the window finishes minimising or restoring
}

Invoke-Check -ResultFile $ResultFile -Body {
    $log = @()
    try {
        Open-GateFromShelf
        Pass-Gate
        $log += 'gate passed, shelf unlocked'
        Invoke-Uia (Wait-VisibleId 'GalleryStore' 5 'FAIL no Store tab in the rail')
        $log += 'Store opened'
        Start-Sleep -Seconds $LongWaitSec   # fixed-wait: more than 2 minutes with no touch; nothing counts down any more
        # The Windows corner hides the chip on the Store tab while unlocked (GalleryPage.ShowChip), so the proof here is the rail's own lock name, which says the state on every tab.
        Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 5 "FAIL the shelf locked itself during $LongWaitSec s with no touch" | Out-Null
        Invoke-Uia (Wait-VisibleId 'GallerySettings' 5 'FAIL no Settings tab in the rail after the long wait')
        Wait-VisibleId 'SettingsTitle' 10 'FAIL Settings did not open after the long wait' | Out-Null
        Wait-VisibleId 'LockChip' 5 'FAIL the unlock chip is gone after the long wait' | Out-Null
        $log += "still unlocked after $LongWaitSec s, Settings opened with no question"
        Set-WindowState 'Minimized'
        Set-WindowState 'Normal'
        Wait-Until { Test-LockedShelfShown (Get-DinoWindow) } 15 'FAIL minimising and restoring the window left the shelf unlocked' | Out-Null
        $log += 'minimise and restore locked it'
    } catch {
        $dump = Get-VisibleNames (Get-DinoWindow)
        throw ('[' + ($log -join ' | ') + '] ' + $_.Exception.Message + ' UI: ' + ($dump -join ' / '))
    }
    $log -join ' | '
}
