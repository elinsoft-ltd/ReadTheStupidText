# after: dino-launch
# Slice 691: on the Windows head every touch of the grown-ups' area restarts the lock's time, and the Store has 2 minutes. Kids' shelf -> the real grown-up gate (30 seconds, no override) -> the Store tab opens with about
# 120 seconds on the countdown -> after a wait a mouse wheel turn, a click on an empty spot of the rail and a key press each put it back near 120 -> the Settings tab leaves at most 30 seconds, and a wheel turn there puts it back
# to 30. The seconds are read from the countdown the app shows (the chip's "Unlocked - NNs" or the rail's "Locks itself in NNs", same number). Needs the window wide enough for the rail (the VM's default 1280 wide is).
# No test bypass of the gate (Slice 188). Runs after dino-launch (shelf with the two test books, kids' mode).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$HoldRingName = 'Press and hold for 3 seconds'   # Gate_HoldDescription on the HoldRing
$HoldMs = 3500
$IdleSec = 12                                     # the quiet time before each touch: the countdown must have dropped by about this much
$StoreMin = 100                                   # a fresh Store time (120) read a second or two late is still above this; 30 seconds never is
$StoreAfterIdleMax = 112                          # after $IdleSec of quiet the Store countdown is at most this
$RestartMin = 114                                 # right after a touch the countdown is back near 120
$SettingsMax = 30
$SettingsRestartMin = 26
$VkShift = 0x10
$WheelDelta = 120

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

function Get-LockSeconds {
    # The seconds of the countdown the app shows, or $null while it shows none (locked, or between two updates).
    foreach ($e in (Get-DinoWindow).FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
        $name = $e.Current.Name
        if ($name -match 'Unlocked\D+(\d+)s' -or $name -match 'Locks itself in (\d+)s') { return [int]$Matches[1] }
    }
    return $null
}

function Wait-LockSeconds {
    param([scriptblock] $Test, [int] $TimeoutSec, [string] $Failure)
    $script:last = $null
    try {
        return Wait-Until { $s = Get-LockSeconds; if ($null -ne $s) { $script:last = $s }; if ($null -ne $s -and (& $Test $s)) { $s } } $TimeoutSec $Failure
    } catch {
        throw "$($_.Exception.Message) (last countdown read: $script:last)"
    }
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

function Get-WindowRect { return (Get-DinoWindow).Current.BoundingRectangle }

function Move-ToContent {
    # The pointer over the middle of the window, where the wheel turns and keys go.
    $r = Get-WindowRect
    Move-MouseTo ([int]($r.X + $r.Width / 2)) ([int]($r.Y + $r.Height / 2))
    Start-Sleep -Milliseconds 400   # fixed-wait: the pointer move settles before the wheel
}

function Send-Wheel {
    Move-ToContent
    [Win32.Mouse]::mouse_event(0x0800, 0, 0, [uint32]$WheelDelta, [UIntPtr]::Zero)
}

function Click-EmptyRail {
    # The rail's bottom-left corner, under the tabs and the lock: nothing there takes a press, so only the touch watcher can see it.
    $r = Get-WindowRect
    Click-Screen ([int]($r.X + 12)) ([int]($r.Y + $r.Height - 40))
}

function Send-Key {
    [NativeKeys]::keybd_event([byte]$VkShift, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 100
    [NativeKeys]::keybd_event([byte]$VkShift, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
}

function Test-TouchRestartsStore {
    param([string] $What, [scriptblock] $Touch)
    Start-Sleep -Seconds $IdleSec   # fixed-wait: the quiet time the touch must undo
    $before = Wait-LockSeconds { param($s) $s -le $StoreAfterIdleMax } 5 "FAIL the Store countdown did not drop after $IdleSec s of quiet before $What"
    & $Touch
    $after = Wait-LockSeconds { param($s) $s -ge $RestartMin } 5 "FAIL $What did not put the Store countdown back near 120 (it read $before before it)"
    return "$What $before -> $after"
}

Invoke-Check -ResultFile $ResultFile -Body {
    $log = @()
    try {
        Open-GateFromShelf
        Pass-Gate
        $log += 'gate passed, shelf unlocked'
        Invoke-Uia (Wait-VisibleId 'GalleryStore' 5 'FAIL no Store tab in the rail')
        $first = Wait-LockSeconds { param($s) $s -ge $StoreMin } 8 'FAIL the Store tab did not give about 120 seconds (30 would be the old time)'
        $log += "Store opened with $first s"
        $log += Test-TouchRestartsStore 'a mouse wheel turn' { Send-Wheel }
        $log += Test-TouchRestartsStore 'a click on an empty spot' { Click-EmptyRail }
        $log += Test-TouchRestartsStore 'a key press' { Move-ToContent; Send-Key }
        Invoke-Uia (Wait-VisibleId 'GallerySettings' 5 'FAIL no Settings tab in the rail')
        $settings = Wait-LockSeconds { param($s) $s -le $SettingsMax } 8 'FAIL Settings kept more than 30 seconds after the Store'
        $log += "Settings left $settings s (at most 30)"
        Start-Sleep -Seconds $IdleSec   # fixed-wait: the quiet time the wheel must undo
        Send-Wheel
        $restart = Wait-LockSeconds { param($s) $s -ge $SettingsRestartMin -and $s -le $SettingsMax } 5 'FAIL a mouse wheel turn in Settings did not put the countdown back to 30'
        $log += "Settings wheel -> $restart s"
    } catch {
        $dump = Get-VisibleNames (Get-DinoWindow)
        throw ('[' + ($log -join ' | ') + '] ' + $_.Exception.Message + ' UI: ' + ($dump -join ' / '))
    }
    $log -join ' | '
}
